"""Provision the Adafruit IO dashboard and relay events for one Windows game station."""
import getpass
import json
import os
import time
from pathlib import Path

from Adafruit_IO import Block, Client, Dashboard, Feed, Group, Layout

DASH = "b-17-mission-control"
BLOCKS = [
    ("Mission status", "status", "stream"),
    ("Last rescue and personal best", "finish", "stream"),
    ("Rescue times (seconds)", "seconds", "line_chart"),
    ("Guardian encounters", "guardian", "stream"),
    ("Mission log", "log", "stream"),
    ("Request Sitrep", "request", "momentary_button"),
    ("Bale's field report", "sitrep", "stream"),
]


FEED_KEYS = {}

def setup(aio):
    feeds = {f.key: f for f in aio.feeds()}
    group = next((g for g in aio.groups() if g.key == "default"), None)
    if group is None:
        group = aio.create_group(Group(name="Default", key="default"))
    dashboards = {d.key: d for d in aio.dashboards()}
    board = dashboards.get(DASH) or aio.create_dashboard(Dashboard(name="B-17 Mission Control", key=DASH))
    existing = {b.name: b for b in aio.blocks(board.key)}
    layout = []
    # Use a fresh stage feed because legacy b17-status also contains button presses.
    positions = {
        "status": (0, 0, 8, 3), "finish": (8, 0, 8, 3),
        "seconds": (0, 3, 8, 5), "guardian": (8, 3, 8, 5),
        "log": (0, 8, 8, 7), "sitrep": (8, 8, 8, 4), "request": (8, 12, 8, 3),
    }
    colors = {"status":"#71DFCA", "finish":"#FFD384", "log":"#B9CAD5",
              "guardian":"#FFA085", "sitrep":"#99D7FF"}
    for name, suffix, shape in BLOCKS:
        key = "b17-stage" if suffix == "status" else "b17-"+suffix
        feed = feeds.get(key) or feeds.get("default."+key)
        if feed is None:
            feed = aio.create_feed(Feed(name=key), group.key)
        FEED_KEYS[suffix] = feed.key
        if shape == "momentary_button":
            props = {"text":"Request Sitrep", "value":"SITREP", "pressColor":"#216684"}
        elif shape == "line_chart":
            props = {"historyHours":"168", "gridLines":True}
        else:
            props = {"fontSize":"16", "fontColor":colors[suffix], "showGroupName":"no"}
        old = existing.get(name)
        links = old.block_feeds if old else []
        correct = len(links)==1 and links[0]["feed"]["id"]==feed.id
        # The SDK exposes create/delete for blocks. Create its replacement before removing
        # the old view. Feed history is independent of the dashboard block.
        if correct and old.visual_type==shape and all(old.properties.get(k)==v for k,v in props.items() if k!="pressColor"):
            block = old
        else:
            block = aio.create_block(board.key, Block(name=name, visual_type=shape, properties=props,
                block_feeds=[{"group_id":group.id,"feed_id":feed.id}]))
            if old:
                aio.delete_block(board.key, old.id)
        x,y,w,h = positions[suffix]
        layout.append(dict(i=str(block.id), x=x, y=y, w=w, h=h))
    mobile = [dict(i=v["i"], x=0, y=n*4, w=1, h=4) for n,v in enumerate(layout)]
    aio.update_layout(board.key, Layout(lg=layout, xl=layout, xs=mobile))
    return board.key


def clock(seconds):
    return f"{seconds//60:02}:{seconds%60:02}"


def messages(e):
    label = ("[DEMO] " if e["demo"] else "") + e["stage"]
    stamp = f"{e['run']} | {clock(e['seconds'])} | {label}"
    if e["kind"] == "sitrep":
        return [("sitrep", f"{stamp} | Bale {e['hp']} HP | Relays {e['relays']}/2")]
    rows = [("status", label), ("log", stamp)]
    if e["kind"] == "boss":
        rows.append(("guardian", f"{stamp} | Fight {clock(e['fight'])}"))
    if e["kind"] == "rescue" and not e["demo"]:
        rows.extend([("seconds", e["seconds"]), ("finish",
                     f"Last {clock(e['seconds'])} | Best on this station {clock(e['best'])}")])
    return rows


def replace_text(path, value):
    temp = path.with_suffix(".writing")
    temp.write_text(str(value), encoding="utf-8")
    temp.replace(path)


def serve(aio, folder):
    folder.mkdir(parents=True, exist_ok=True)
    last_poll = -10
    initialized = False
    last_id = None
    while True:
        try:
            if time.monotonic() - last_poll >= 8:
                last_poll = time.monotonic()
                records = aio._get("feeds/"+FEED_KEYS["request"]+"/data", params={"limit":8})
                records = [r for r in records if str(r["value"]).upper() in ("1","ON","SITREP","PRESS","PRESSED")]
                # Either edge may be the newest after a quick tap. Coalesce taps per poll.
                if records and initialized and records[0]["id"] != last_id:
                    replace_text(folder/"request.txt", records[0]["id"])
                if records:
                    last_id = records[0]["id"]
                initialized = True
            path = next(iter(sorted(folder.glob("*.json"))), None)
            if path:
                rows = messages(json.loads(path.read_text(encoding="utf-8-sig")))
                cursor = path.with_suffix(".offset")
                index = int(cursor.read_text()) if cursor.exists() else 0
                if index < len(rows):
                    feed, value = rows[index]
                    target = FEED_KEYS[feed]
                    aio.send_data(target, value)
                    replace_text(cursor, index+1)
                    print(feed, value, flush=True)
                    time.sleep(3)
                else:
                    path.unlink()
                    cursor.unlink(missing_ok=True)
            else:
                time.sleep(1)
        except (KeyboardInterrupt, SystemExit):
            raise
        except Exception as exc:
            print(f"Bridge retry in 15 s ({type(exc).__name__}).", flush=True)
            time.sleep(15)


if __name__ == "__main__":
    username = os.getenv("ADAFRUIT_IO_USERNAME") or input("Adafruit IO username: ").strip()
    key = os.getenv("ADAFRUIT_IO_KEY") or getpass.getpass("Active AIO key (hidden): ")
    client = Client(username, key)
    dashboard = setup(client)
    print(f"https://io.adafruit.com/{username}/dashboards/{dashboard}", flush=True)
    default = Path(os.environ["LOCALAPPDATA"])/"Bloodwood"/"MissionControl"
    serve(client, Path(os.getenv("B17_SPOOL_DIR", default)))
