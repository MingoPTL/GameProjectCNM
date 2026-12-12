"""Connect the local Emma container to a Render room owned by this player."""
import getpass
import json
import os
import re
import time
from urllib.parse import urlsplit

import httpx


def model_status(emma):
    try:
        response = emma.get("/chat/health", timeout=5)
        response.raise_for_status()
        info = response.json()
        if isinstance(info, dict):
            name = info.get("model")
            return {"ready": info.get("ready") is True,
                    "model": name[:64] if isinstance(name, str) else ""}
    except (httpx.HTTPError, ValueError):
        pass
    return {"ready": False}


def main():
    server = input("Render game URL: ").strip().rstrip("/")
    url = urlsplit(server)
    if url.scheme != "https" or not url.hostname or url.username or url.path or url.query or url.fragment:
        raise SystemExit("Enter the HTTPS origin of your Render game.")
    code = getpass.getpass("Private Emma pairing code: ").strip()
    if not re.fullmatch(r"[A-F0-9]{10}\.[A-Za-z0-9_-]{32}", code):
        raise SystemExit("Enter the private Emma code shown to the host.")
    room, key = code.split(".", 1)
    queue = server + "/rooms/" + room + "/emma/job"
    local_token = os.getenv("EMMA_SERVICE_TOKEN")
    local_headers = {"Authorization": "Bearer " + local_token} if local_token else {}
    print(f"Connecting Emma to room {room}. Keep this window open.", flush=True)
    connected = False
    previous_job = None
    with httpx.Client(headers={"Authorization": "Bearer " + key}, timeout=22, trust_env=False) as remote, \
            httpx.Client(base_url="http://127.0.0.1:8017", headers=local_headers, timeout=145, trust_env=False) as emma:
        while True:
            try:
                health = model_status(emma)
                work = remote.get(queue, params=health)
                if work.status_code in (403, 404):
                    raise SystemExit("Room closed or pairing code invalid.")
                work.raise_for_status()
                if not connected:
                    print("Emma paired. Model ready." if health["ready"] else
                          "Emma paired. Waiting for the local model.", flush=True)
                    connected = True
                if work.status_code == 204:
                    continue
                job = work.json()
                if job["id"] != previous_job:
                    previous_job = job["id"]
                    try:
                        response = emma.post("/chat", json=job["payload"])
                        response.raise_for_status()
                        result = response.json()
                    except (httpx.HTTPError, ValueError):
                        result = None
                        print("Local Emma could not answer. Check the model and container.", flush=True)
                remote.post(queue + "/" + job["id"], content=json.dumps(result),
                            headers={"Content-Type": "application/json"}).raise_for_status()
            except httpx.HTTPError:
                connected = False
                time.sleep(2)


if __name__ == "__main__":
    try:
        main()
    except KeyboardInterrupt:
        pass
