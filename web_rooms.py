"""Single-worker room relay. Only this app and the Web build face players."""
import asyncio
import json
import logging
import os
import secrets
import re
import time
from collections import deque
from contextlib import asynccontextmanager, suppress
from dataclasses import dataclass, field
from datetime import datetime, timezone
from typing import Literal

import httpx
from fastapi import FastAPI, HTTPException, Request, Response
from fastapi.middleware.cors import CORSMiddleware
from fastapi.responses import JSONResponse
from fastapi.staticfiles import StaticFiles
import mimetypes
from pydantic import BaseModel, Field

logger = logging.getLogger(__name__)

ROOM_EVENT_LABELS = {
    "room_created": "Tạo phòng",
    "player_joined": "Vào phòng",
    "player_left": "Rời phòng",
    "room_closed": "Đóng phòng",
}
ROOM_EXIT_REASONS = {"left": "chủ động", "timeout": "mất kết nối", "room_closed": "phòng đã đóng"}


@asynccontextmanager
async def lifespan(app):
    queue = app.state.telemetry = asyncio.Queue(maxsize=256)
    sender = asyncio.create_task(deliver_events(queue))
    cleanup = asyncio.create_task(sweep_rooms())
    try:
        yield
    finally:
        cleanup.cancel()
        with suppress(asyncio.CancelledError):
            await cleanup
        with suppress(asyncio.TimeoutError):
            await asyncio.wait_for(queue.join(), timeout=3)
        sender.cancel()
        with suppress(asyncio.CancelledError):
            await sender
        del app.state.telemetry


app = FastAPI(docs_url=None, redoc_url=None, openapi_url=None, lifespan=lifespan)
origins = os.getenv("GAME_ORIGINS", "").split(",")
app.add_middleware(CORSMiddleware, allow_origins=[o.strip() for o in origins if o.strip()],
                   allow_methods=["POST", "GET", "DELETE"], allow_headers=["Authorization", "Content-Type"])


@dataclass
class Room:
    host: str = field(default_factory=lambda: secrets.token_urlsafe(32))
    emma_key: str = field(default_factory=lambda: secrets.token_urlsafe(24), repr=False)
    emma_seen: float = -1000
    model_ready: bool | None = None
    model_name: str = ""
    emma_job: dict | None = None
    emma_reply: asyncio.Future | None = None
    emma_ready: asyncio.Event = field(default_factory=asyncio.Event)
    guest: str = ""
    host_name: str = "Host"
    guest_name: str = ""
    frame: bytes = b""
    guest_frame: bytes = b""
    controls: bytes = b""
    guest_seen: float = 0.0
    lines: deque = field(default_factory=lambda: deque(maxlen=60))
    active: float = field(default_factory=time.monotonic)
    chatting: bool = False
    ending: str = ""


rooms: dict[str, Room] = {}


def adafruit_destination():
    user = os.getenv("ADAFRUIT_IO_USERNAME", "").strip()
    feed = os.getenv("ADAFRUIT_FINISH_FEED", "b17-finish").strip()
    key = os.getenv("ADAFRUIT_IO_KEY", "").strip()
    if key and re.fullmatch(r"[A-Za-z0-9_-]+", user) and re.fullmatch(r"[A-Za-z0-9_.-]+", feed):
        return f"https://io.adafruit.com/api/v2/{user}/feeds/{feed}/data", key


async def post_value(client, destination, value):
    url, key = destination
    response = await client.post(url, headers={"X-AIO-Key": key}, json={"value": value})
    response.raise_for_status()


def emit_event(event, code, **fields):
    queue = getattr(app.state, "telemetry", None)
    if queue is not None and adafruit_destination():
        record = {"event": event, "room": code, "at_utc": datetime.now(timezone.utc).isoformat(timespec="milliseconds"), **fields}
        try:
            queue.put_nowait(record)
        except asyncio.QueueFull:
            logger.warning("Adafruit activity queue is full; skipped %s", event)


def dashboard_value(record):
    event = record["event"]
    if event in ROOM_EVENT_LABELS:
        name = record.get("name", "")
        reason = ROOM_EXIT_REASONS.get(record.get("reason"))
        value = f'{ROOM_EVENT_LABELS[event]} · {name} · Phòng {record["room"]}'
        if reason:
            value += f" ({reason})"
        return "bloodwood-room-log", value

    score = record.get("token_likelihood")
    if event == "emma_reply" and type(score) in (int, float) and 0 <= score <= 1:
        return "bloodwood-emma-likelihood", score


async def send_event_value(client, destination, value):
    try:
        await post_value(client, destination, value)
    except httpx.HTTPStatusError as exc:
        if exc.response.status_code != 429:
            raise
        retry_after = exc.response.headers.get("Retry-After", "")
        delay = 30
        if re.fullmatch(r"[0-9]{1,3}", retry_after):
            delay = max(1, min(60, int(retry_after)))
        await asyncio.sleep(delay)
        await post_value(client, destination, value)


async def deliver_events(queue):
    async with httpx.AsyncClient(timeout=10) as client:
        while True:
            record = await queue.get()
            try:
                destination = adafruit_destination()
                if not destination:
                    continue
                value = json.dumps(record, ensure_ascii=False, separators=(",", ":"))
                await send_event_value(client, destination, value)
                url, key = destination
                feed_url, _, source_feed = url.removesuffix("/data").rpartition("/")
                mirror = dashboard_value(record) if source_feed == "forestsuvirval" else None
                if mirror:
                    feed, value = mirror
                    await send_event_value(client, (f"{feed_url}/{feed}/data", key), value)
            except httpx.HTTPError as exc:
                logger.warning("Adafruit activity write failed (%s)", type(exc).__name__)
            finally:
                queue.task_done()


def remove_guest(code, room, reason):
    if room.guest:
        emit_event("player_left", code, role="guest", name=room.guest_name, host=room.host_name, reason=reason)
        room.guest = room.guest_name = ""
        room.controls = b""


def close_room(code, room, reason):
    remove_guest(code, room, "room_closed")
    emit_event("room_closed", code, role="host", name=room.host_name, reason=reason)
    if room.emma_reply is not None and not room.emma_reply.done():
        room.emma_reply.set_result(None)
    room.emma_ready.set()
    del rooms[code]


def expire_members(code, room, now):
    if now - room.active > 300:
        close_room(code, room, "timeout")
        return True
    if room.guest and now - room.guest_seen > 45:
        remove_guest(code, room, "timeout")
    return False


async def sweep_rooms():
    while True:
        await asyncio.sleep(5)
        now = time.monotonic()
        for code, room in list(rooms.items()):
            expire_members(code, room, now)


def room_for(code):
    room = rooms.get(code)
    if not room or expire_members(code, room, time.monotonic()):
        raise HTTPException(404, "Room closed")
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


class PlayerName(BaseModel):
    nickname: str = Field(default="", max_length=24)


def display_name(profile, default):
    name = " ".join(profile.nickname.split()) if profile else ""
    return name or default


@app.post("/rooms")
async def create(profile: PlayerName | None = None):
    now = time.monotonic()
    for code, room in list(rooms.items()):
        expire_members(code, room, now)
    if len(rooms) >= 64:
        raise HTTPException(503, "Room capacity reached")
    code = secrets.token_hex(5).upper()
    room = rooms[code] = Room(host_name=display_name(profile, "Host"))
    emit_event("room_created", code, role="host", name=room.host_name)
    return {"code": code, "token": room.host, "emma_code": code + "." + room.emma_key}


@app.post("/rooms/{code}/join")
async def join(code: str, profile: PlayerName | None = None):
    room = room_for(code)
    if room.guest:
        raise HTTPException(409, "Room full")
    room.guest = secrets.token_urlsafe(32)
    room.guest_name = display_name(profile, "Đồng đội")
    room.guest_seen = time.monotonic()
    room.guest_frame = b""
    emit_event("player_joined", code, role="guest", name=room.guest_name, host=room.host_name)
    return {"code": code, "token": room.guest}


@app.delete("/rooms/{code}")
async def leave(code: str, request: Request):
    room = member(code, request)
    if request.headers["authorization"] == "Bearer " + room.host:
        close_room(code, room, "left")
    else:
        remove_guest(code, room, "left")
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


def model_name(value):
    return value[:64] if isinstance(value, str) and value.isprintable() else ""


def agent_online(room):
    return time.monotonic() - room.emma_seen < 25


def emma_service():
    token = os.getenv("EMMA_SERVICE_TOKEN")
    headers = {"Authorization": "Bearer " + token} if token else {}
    return os.getenv("EMMA_SERVICE", "http://127.0.0.1:8017").rstrip("/"), headers


@app.get("/rooms/{code}/chat/health")
async def room_chat_health(code: str, request: Request):
    room = member(code, request)
    name = ""
    state = "offline"
    if agent_online(room) or room.emma_job is not None:
        name = room.model_name
        state = "paired" if room.model_ready is None else "ready" if room.model_ready else "offline"
    elif os.getenv("EMMA_ROOM_AGENT_REQUIRED") == "1":
        state = "unpaired"
    else:
        endpoint, headers = emma_service()
        try:
            async with httpx.AsyncClient(timeout=5) as client:
                response = await client.get(endpoint + "/chat/health", headers=headers)
                response.raise_for_status()
                info = response.json()
                if isinstance(info, dict):
                    name = model_name(info.get("model"))
                    if info.get("ready") is True:
                        state = "ready"
        except (httpx.HTTPError, ValueError):
            pass
    return JSONResponse({"state": state, "model": name, "ready": state == "ready"},
                        headers={"Cache-Control": "no-store"})


def emma_agent(code, request):
    room = room_for(code)
    expected = "Bearer " + room.emma_key
    if not secrets.compare_digest(request.headers.get("authorization", "").encode(), expected.encode()):
        raise HTTPException(403, "Invalid Emma code")
    return room


@app.get("/rooms/{code}/emma/job")
async def emma_job(code: str, request: Request, ready: bool | None = None, model: str = ""):
    room = emma_agent(code, request)
    # Older agents can only confirm the model with a successful reply.
    if ready is not None or not agent_online(room):
        room.model_ready = ready
        room.model_name = model_name(model)
    room.emma_seen = time.monotonic()
    try:
        await asyncio.wait_for(room.emma_ready.wait(), timeout=15)
    except asyncio.TimeoutError:
        return Response(status_code=204)
    return room.emma_job if room.emma_job else Response(status_code=204)


@app.post("/rooms/{code}/emma/job/{job_id}")
async def emma_result(code: str, job_id: str, request: Request):
    room = emma_agent(code, request)
    reply = room.emma_reply
    if not room.emma_job or room.emma_job["id"] != job_id or reply is None or reply.done():
        return Response(status_code=204)
    try:
        result = json.loads(await packet(request, 12000))
        if result is not None and (not isinstance(result, dict) or
                any(not isinstance(result.get(key), str) or not 1 <= len(result[key]) <= 1200 for key in ("en", "vi"))):
            raise ValueError()
    except ValueError:
        raise HTTPException(422, "Invalid Emma reply")
    if not reply.done():
        room.emma_seen = time.monotonic()
        room.model_ready = result is not None and result.get("mode") == "generated"
        if room.model_ready:
            room.model_name = model_name(result.get("model"))
        reply.set_result(result)
    return Response(status_code=204)


async def ask_room_emma(room, payload):
    room.emma_job = {"id": secrets.token_hex(10), "payload": payload}
    room.emma_reply = asyncio.get_running_loop().create_future()
    room.emma_ready.set()
    try:
        reply = await asyncio.wait_for(room.emma_reply, timeout=150)
        if reply is None:
            raise ValueError("Local Emma unavailable")
        return reply
    finally:
        room.emma_ready.clear()
        room.emma_job = room.emma_reply = None


@app.post("/rooms/{code}/chat")
async def chat(code: str, request: Request):
    room = member(code, request, "host")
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
        if agent_online(room):
            reply = await ask_room_emma(room, payload)
        elif os.getenv("EMMA_ROOM_AGENT_REQUIRED") == "1":
            raise ValueError("Pair the host's Emma first")
        else:
            endpoint, headers = emma_service()
            async with httpx.AsyncClient(timeout=155) as client:
                result = await client.post(endpoint + "/chat", json=payload, headers=headers)
                result.raise_for_status()
            reply = result.json()
        room.lines.append(dict(player=False, en=reply["en"], vi=reply["vi"]))
        if reply.get("mode") == "generated":
            emit_event("emma_reply", code, model=reply.get("model"), mode="generated",
                       token_likelihood=reply.get("token_likelihood"), tokens=reply.get("tokens"),
                       duration_ms=reply.get("duration_ms"))
        return reply
    except (httpx.HTTPError, ValueError, KeyError, asyncio.TimeoutError):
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
    destination = adafruit_destination()
    if destination is None:
        raise HTTPException(503, "Configure Adafruit IO")
    room.ending = "pending"
    try:
        value = f"{code} | {'demo | ' if event.demo else ''}{event.kind} | {event.seconds}s | {event.hp} HP"
        async with httpx.AsyncClient(timeout=10) as client:
            await post_value(client, destination, value)
        room.ending = "sent"
        return {"sent": True}
    except httpx.HTTPError:
        raise HTTPException(502, "Adafruit IO unavailable")
    finally:
        if room.ending == "pending":
            room.ending = ""


class WebBuildFiles(StaticFiles):
    async def get_response(self, path, scope):
        response = await super().get_response(path, scope)
        if path.endswith(".gz") and response.status_code in (200, 206, 304):
            response.headers["content-encoding"] = "gzip"
            response.headers["content-type"] = mimetypes.guess_type(path[:-3])[0] or "application/octet-stream"
        return response


if os.getenv("GAME_WEB_DIR"):
    app.mount("/", WebBuildFiles(directory=os.environ["GAME_WEB_DIR"], html=True), name="game")
