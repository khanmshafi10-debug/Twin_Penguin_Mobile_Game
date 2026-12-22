"""Twin Penguin Rush - online room relay (Python version).

Same protocol as server/relay.dart, for hosts that run Python apps (for example
a free Hugging Face Space). One friend creates a room and gets a 5-letter code;
the other joins with it; from then on the server just passes game messages
between the two phones. The race itself runs on both phones from a shared seed,
so the server never simulates anything.

Run locally:  python server/app.py   (listens on $PORT, default 7860)
Needs: fastapi, uvicorn (both come with Gradio on Hugging Face).

On a Hugging Face Space (SPACE_ID is set) it starts through Gradio's own
launcher with a small status page, because free "ZeroGPU" Spaces only pass
their start-up check that way. The room connection is at /relay there
(wss://<space>.hf.space/relay); elsewhere it is at both / and /relay.
"""
import asyncio
import json
import os
import random
import time

import uvicorn
from fastapi import FastAPI, WebSocket
from fastapi.responses import PlainTextResponse

try:
    # Hugging Face's free "ZeroGPU" hardware refuses to start a Space without
    # at least one GPU-marked function. The relay never uses a GPU; this hook
    # only satisfies that start-up check and is never called.
    import spaces

    @spaces.GPU
    def _gpu_startup_check():
        return None
except ImportError:
    pass

ROOM_ALPHABET = "ABCDEFGHJKMNPQRSTUVWXYZ23456789"  # no I, L, O, 0, 1
FORWARDED = {"in", "crash", "food", "pause", "pauseAck", "resume", "start", "rematch", "skin", "bye"}
_rng = random.SystemRandom()


class Room:
    def __init__(self, code):
        self.code = code
        self.host = None
        self.guest = None
        self.host_skin = None
        self.touched = time.time()


rooms = {}
room_of = {}
app = FastAPI(title="Twin Penguin Rush relay")


@app.get("/", response_class=PlainTextResponse)
async def health():
    return f"Twin Penguin Rush relay OK ({len(rooms)} rooms)"


async def send(ws, message):
    if ws is None:
        return
    try:
        await ws.send_text(json.dumps(message))
    except Exception:
        pass  # the other side's own loop cleans up a dead socket


def new_code():
    while True:
        code = "".join(_rng.choice(ROOM_ALPHABET) for _ in range(5))
        if code not in rooms:
            return code


async def leave(ws):
    room = room_of.pop(ws, None)
    if room is None:
        return
    if room.host is ws:
        # Host gone: the room closes and the guest is told.
        guest = room.guest
        if guest is not None:
            room_of.pop(guest, None)
            await send(guest, {"t": "peerLeft", "host": True})
        rooms.pop(room.code, None)
    elif room.guest is ws:
        room.guest = None
        await send(room.host, {"t": "peerLeft"})


async def handle(ws, m):
    t = m.get("t")
    if t == "ping":
        # Clock sync: echo the client's time with the server's.
        await send(ws, {"t": "pong", "c": m.get("c"), "s": int(time.time() * 1000)})
        return
    if t == "create":
        await leave(ws)
        room = Room(new_code())
        room.host = ws
        room.host_skin = m.get("skin")
        rooms[room.code] = room
        room_of[ws] = room
        await send(ws, {"t": "created", "code": room.code})
        return
    if t == "join":
        code = str(m.get("code") or "").upper().strip()
        room = rooms.get(code)
        if room is None or room.host is None:
            await send(ws, {"t": "error", "msg": "Room not found. Check the code."})
            return
        if room.host is ws:
            await send(ws, {"t": "error", "msg": "You are the host of this room."})
            return
        if room.guest is not None and room.guest is not ws:
            await send(ws, {"t": "error", "msg": "This room is already full."})
            return
        if room_of.get(ws) is not room:
            await leave(ws)
        room.guest = ws
        room.touched = time.time()
        room_of[ws] = room
        await send(ws, {"t": "joined", "code": code, "skin": room.host_skin})
        await send(room.host, {"t": "peer", "skin": m.get("skin")})
        return
    if t == "leave":
        await leave(ws)
        return
    if isinstance(t, str) and t in FORWARDED:
        room = room_of.get(ws)
        if room is None:
            return
        room.touched = time.time()
        await send(room.guest if ws is room.host else room.host, m)


async def relay(ws: WebSocket):
    await ws.accept()
    count, window = 0, time.time()
    try:
        while True:
            data = await ws.receive_text()
            if len(data) > 4096:
                continue
            now = time.time()
            if now - window >= 1:
                window, count = now, 0
            count += 1
            if count > 400:  # flood guard: 400 messages a second per player
                continue
            try:
                message = json.loads(data)
            except ValueError:
                continue
            if isinstance(message, dict):
                await handle(ws, message)
    except Exception:
        pass  # disconnect or bad frame
    finally:
        await leave(ws)


async def sweep_forever():
    """Drop rooms nobody has used for three hours."""
    while True:
        await asyncio.sleep(300)
        cutoff = time.time() - 3 * 3600
        for code, room in list(rooms.items()):
            if room.touched < cutoff:
                for ws in (room.host, room.guest):
                    if ws is not None:
                        room_of.pop(ws, None)
                        try:
                            await ws.close()
                        except Exception:
                            pass
                rooms.pop(code, None)


@app.on_event("startup")
async def _start_sweeper():
    asyncio.create_task(sweep_forever())


def run_on_huggingface():
    """Gradio status page + the relay on Gradio's own server (ZeroGPU Spaces)."""
    import gradio as gr

    with gr.Blocks(title="Twin Penguin Relay") as demo:
        gr.Markdown("# Twin Penguin Rush — online room server\nThe game connects to `/relay` on this Space.")
        rooms_box = gr.Textbox(label="Open rooms", interactive=False)
        refresh = gr.Button("Refresh")
        refresh.click(lambda: f"{len(rooms)} open rooms", None, rooms_box)
        demo.load(lambda: f"{len(rooms)} open rooms", None, rooms_box)
        try:
            # Registers the unused GPU-marked function with the page.
            gr.Button("GPU check", visible=False).click(_gpu_startup_check, None, None)
        except NameError:
            pass

    # ssr_mode=False: no Node page server in front, so /relay reaches this Python server.
    result = demo.launch(server_name="0.0.0.0", server_port=int(os.environ.get("PORT", "7860")), prevent_thread_lock=True, ssr_mode=False)
    server_app = getattr(demo, "server_app", None) or (result[0] if result else None)
    # Rooms close when a player disconnects; no idle sweeper needed here.
    server_app.add_api_websocket_route("/relay", relay)
    demo.block_thread()


app.add_api_websocket_route("/", relay)
app.add_api_websocket_route("/relay", relay)

if __name__ == "__main__":
    if os.environ.get("SPACE_ID"):
        run_on_huggingface()
    else:
        uvicorn.run(app, host="0.0.0.0", port=int(os.environ.get("PORT", "7860")), ws_ping_interval=15, ws_ping_timeout=30, log_level="warning")
