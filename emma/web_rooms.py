"""Single-worker room relay. Only this app and the Web build face players."""
import asyncio
import os
import secrets
import re
from urllib.parse import urlsplit
import time
from collections import deque
from dataclasses import dataclass, field
from typing import Literal

import httpx
from fastapi import FastAPI, HTTPException, Request, Response
from fastapi.middleware.cors import CORSMiddleware
from fastapi.staticfiles import StaticFiles
import mimetypes
from pydantic import BaseModel, Field

app = FastAPI(docs_url=None, redoc_url=None, openapi_url=None)
origins = os.getenv("GAME_ORIGINS", "").split(",")
app.add_middleware(CORSMiddleware, allow_origins=[o.strip() for o in origins if o.strip()],
                   allow_methods=["POST", "GET", "DELETE"], allow_headers=["Authorization", "Content-Type"])


@dataclass
class Room:
    host: str = field(default_factory=lambda: secrets.token_urlsafe(32))
    guest: str = ""
    feed_user: str = ""
    feed_key: str = ""
    aio_key: str = field(default="", repr=False)
    frame: bytes = b""
    guest_frame: bytes = b""
    controls: bytes = b""
    guest_seen: float = 0.0
    lines: deque = field(default_factory=lambda: deque(maxlen=60))
    active: float = field(default_factory=time.monotonic)
    chatting: bool = False
    ending: str = ""


rooms: dict[str, Room] = {}


def room_for(code):
    room = rooms.get(code)
    if not room or time.monotonic() - room.active > 300:
        rooms.pop(code, None)
        raise HTTPException(404, "Room closed")
    if room.guest and time.monotonic() - room.guest_seen > 45:
        room.guest = ""
        room.controls = b""
    return room


def member(code, request, role=None):
    room = room_for(code)
    value = request.headers.get("authorization", "")
    keys = [getattr(room, role)] if role else [room.host, room.guest]
    if not any(k and secrets.compare_digest(value.encode(), ("Bearer " + k).encode()) for k in keys):
        raise HTTPException(403, "Room permission required")
    if value == "Bearer " + room.host:
        room.active = time.monotonic()
    else:
        room.guest_seen = time.monotonic()
    return room


class Destination(BaseModel):
    feed_url: str = Field(min_length=1, max_length=512)
    write_key: str = Field(default="", max_length=128)


@app.post("/rooms")
async def create(config: Destination):
    try:
        url = urlsplit(config.feed_url.strip())
        match = re.fullmatch(r"/([A-Za-z0-9_-]+)/feeds/([a-zA-Z0-9_.-]+)/?", url.path)
        if url.scheme != "https" or url.netloc != "io.adafruit.com" or not match or url.query or url.fragment:
            raise ValueError()
    except ValueError:
        raise HTTPException(422, "Use https://io.adafruit.com/username/feeds/feed-key")
    user, feed = match.groups()
    key = config.write_key.strip()
    if not key and user == os.getenv("ADAFRUIT_IO_USERNAME") and feed == os.getenv("ADAFRUIT_FINISH_FEED", "b17-finish"):
        key = os.getenv("ADAFRUIT_IO_KEY", "")
    if not key:
        raise HTTPException(422, "Enter the Adafruit IO write key for this feed")
    for code in list(rooms):
        if time.monotonic() - rooms[code].active > 300:
            del rooms[code]
    if len(rooms) >= 64:
        raise HTTPException(503, "Room capacity reached")
    code = secrets.token_hex(5).upper()
    room = rooms[code] = Room(feed_user=user, feed_key=feed, aio_key=key)
    return {"code": code, "token": room.host}


@app.post("/rooms/{code}/join")
async def join(code: str):
    room = room_for(code)
    if room.guest:
        raise HTTPException(409, "Room full")
    room.guest = secrets.token_urlsafe(32)
    room.guest_seen = time.monotonic()
    room.guest_frame = b""
    return {"code": code, "token": room.guest}


@app.delete("/rooms/{code}")
async def leave(code: str, request: Request):
    room = member(code, request)
    if request.headers["authorization"] == "Bearer " + room.host:
        del rooms[code]
    else:
        room.guest = ""
        room.controls = b""
    return Response(status_code=204)


async def packet(request, limit):
    payload = bytearray()
    async for part in request.stream():
        if len(payload) + len(part) > limit:
            raise HTTPException(413)
        payload.extend(part)
    return bytes(payload)


@app.post("/rooms/{code}/frame")
async def frame(code: str, request: Request):
    room = member(code, request, "host")
    data = await packet(request, 500000)
    if data:
        if len(data) < 12 or int.from_bytes(data[:4], "little") != len(data)-12:
            raise HTTPException(422, "Invalid frame")
        room.frame = data
    controls, room.controls = room.controls, b""
    return Response(content=controls or (b"\x01" if room.guest else b""), media_type="application/octet-stream")


@app.post("/rooms/{code}/input")
async def controls(code: str, request: Request):
    room = member(code, request, "guest")
    data = await packet(request, 11)
    if len(data) != 11 or data[0] != 4:
        raise HTTPException(422, "Invalid controls")
    if room.controls:
        data = data[:6] + bytes([data[6] | room.controls[6], data[7] | room.controls[7]]) + (data[8:] if data[8] else room.controls[8:])
    room.controls = data
    # The browser keeps displaying its last image when the host has no new frame.
    if room.frame == room.guest_frame:
        return Response(status_code=204)
    room.guest_frame = room.frame
    return Response(content=room.frame, media_type="application/octet-stream")


@app.get("/rooms/{code}/radio")
async def radio(code: str, request: Request):
    return {"lines": list(member(code, request).lines)}


@app.post("/rooms/{code}/chat")
async def chat(code: str, request: Request):
    room = member(code, request, "host")
    import json
    try:
        payload = json.loads(await packet(request, 64000))
        question = payload["question"].strip()
        if not isinstance(question, str) or not 1 <= len(question) <= 600:
            raise ValueError()
    except (ValueError, KeyError, AttributeError, TypeError):
        raise HTTPException(422, "Invalid question")
    if room.chatting:
        raise HTTPException(409, "Radio busy")
    room.chatting = True
    room.lines.append(dict(player=True, en=question, vi=question))
    try:
        token = os.getenv("EMMA_SERVICE_TOKEN")
        headers = {"Authorization": "Bearer " + token} if token else {}
        endpoint = os.getenv("EMMA_SERVICE", "http://127.0.0.1:8017").rstrip("/")
        async with httpx.AsyncClient(timeout=155) as client:
            result = await client.post(endpoint + "/chat", json=payload, headers=headers)
            result.raise_for_status()
        reply = result.json()
        room.lines.append(dict(player=False, en=reply["en"], vi=reply["vi"]))
        return reply
    except (httpx.HTTPError, ValueError, KeyError):
        room.lines.append(dict(player=False, en="Radio unavailable.", vi="Bộ đàm mất tín hiệu."))
        raise HTTPException(503, "Emma unavailable")
    finally:
        room.chatting = False


class Ending(BaseModel):
    kind: Literal["end", "rescue"]
    seconds: int = Field(ge=0)
    hp: int = Field(ge=0, le=100)
    demo: bool = False


@app.post("/rooms/{code}/ending")
async def ending(code: str, event: Ending, request: Request):
    room = member(code, request, "host")
    if room.ending == "sent":
        return {"sent": True}
    if room.ending:
        raise HTTPException(409)
    user, key = room.feed_user, room.aio_key
    if not user or not key:
        raise HTTPException(503, "Configure Adafruit IO")
    room.ending = "pending"
    try:
        feed = room.feed_key
        value = f"{code} | {'demo | ' if event.demo else ''}{event.kind} | {event.seconds}s | {event.hp} HP"
        async with httpx.AsyncClient(timeout=10) as client:
            res = await client.post(f"https://io.adafruit.com/api/v2/{user}/feeds/{feed}/data",
                                    headers={"X-AIO-Key": key}, json={"value": value})
            res.raise_for_status()
        room.ending = "sent"
        return {"sent": True}
    except httpx.HTTPError:
        room.ending = ""
        raise HTTPException(502, "Adafruit IO unavailable")


class WebBuildFiles(StaticFiles):
    async def get_response(self, path, scope):
        response = await super().get_response(path, scope)
        if path.endswith(".gz") and response.status_code in (200, 206, 304):
            response.headers["content-encoding"] = "gzip"
            response.headers["content-type"] = mimetypes.guess_type(path[:-3])[0] or "application/octet-stream"
        return response


if os.getenv("GAME_WEB_DIR"):
    app.mount("/", WebBuildFiles(directory=os.environ["GAME_WEB_DIR"], html=True), name="game")
