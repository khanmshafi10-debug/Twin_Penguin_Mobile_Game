"""Twin Penguin Rush - online room server (Python version).

Friends meet in a room with a 5-letter code. The server only passes messages
between their phones: it never simulates the game, never stores anything and
never listens to the voices, it only hands the packets on.

Two kinds of rooms live side by side:

* Party rooms (game 2.3 and newer): up to 4 friends, a race or Penguin Island,
  and voice. Text messages are JSON, live data (positions, voice) is binary.
  A phone that loses the connection keeps its seat for a while and comes back.
* Old rooms (game 1.2.2 to 2.2.0): exactly two players, JSON only.

Run locally:  python server/app.py   (listens on $PORT, default 7860)
Needs: fastapi, uvicorn, websockets (they come with Gradio on Hugging Face).

On a Hugging Face Space (SPACE_ID is set) it starts through Gradio's own
launcher with a small status page, because free "ZeroGPU" Spaces only pass
their start-up check that way. The room connection is at /relay there
(wss://<space>.hf.space/relay); elsewhere it is at both / and /relay.
"""
import asyncio
import json
import os
import random
import secrets
import time
from collections import deque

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
MAX_PLAYERS = 4
MAX_ROOMS = 3000
SEAT_KEPT = 90  # seconds a lost phone keeps its seat while friends are there
EMPTY_KEPT = 600  # seconds a room waits when every phone is away (for example while the code is sent)
_rng = random.SystemRandom()
app = FastAPI(title="Twin Penguin Rush room server")


class Client:
    """One connected phone. Everything to it goes through a queue, so a slow phone never makes the others wait."""

    def __init__(self, ws):
        self.ws = ws
        self.room = None  # old room
        self.party = None
        self.seat = None
        self.queue = deque()
        self.wake = asyncio.Event()
        self.closed = False
        self.dropped = 0

    def text(self, message):
        self._put(None, json.dumps(message, separators=(",", ":")))

    def live(self, key, data):
        """Positions and voice: worthless when late. A newer position replaces one that still waits."""
        if key is not None:
            for item in self.queue:
                if item[0] == key:
                    item[1] = data
                    return
        if len(self.queue) > 80:
            for i, item in enumerate(self.queue):
                if isinstance(item[1], bytes):
                    del self.queue[i]
                    self.dropped += 1
                    break
            else:
                return
        self._put(key, data)

    def _put(self, key, data):
        if self.closed:
            return
        if len(self.queue) > 600:  # this phone does not read any more
            self.stop()
            return
        self.queue.append([key, data])
        self.wake.set()

    def stop(self):
        self.closed = True
        self.wake.set()

    async def writer(self):
        try:
            while True:
                while self.queue:
                    data = self.queue.popleft()[1]
                    if isinstance(data, bytes):
                        await self.ws.send_bytes(data)
                    else:
                        await self.ws.send_text(data)
                if self.closed:
                    break
                self.wake.clear()
                await self.wake.wait()
        except Exception:
            pass
        self.closed = True
        try:
            await self.ws.close()
        except Exception:
            pass


# ---------------------------------------------------------------- party rooms


class Seat:
    def __init__(self, number, name, skin):
        self.id = number
        self.name = name
        self.skin = skin
        self.key = secrets.token_hex(8)
        self.client = None
        self.away_since = 0.0

    def card(self):
        return {"id": self.id, "name": self.name, "skin": self.skin, "on": self.client is not None}


class Party:
    def __init__(self, code):
        self.code = code
        self.seats = {}
        self.host = 0
        self.state = {}
        self.touched = time.time()

    def others(self, seat):
        return [s.client for s in self.seats.values() if s is not seat and s.client is not None]

    def tell(self, seat, message):
        for c in self.others(seat):
            c.text(message)

    def welcome(self, seat):
        seat.client.text(
            {
                "t": "room",
                "code": self.code,
                "id": seat.id,
                "key": seat.key,
                "host": self.host,
                "max": MAX_PLAYERS,
                "all": [s.card() for s in sorted(self.seats.values(), key=lambda s: s.id)],
                "state": self.state,
            }
        )


rooms = {}  # old rooms by code
parties = {}  # party rooms by code


def clean(value, limit):
    text = "".join(ch for ch in str(value or "") if ch.isprintable() and ch not in "<>").strip()
    return text[:limit]


def new_code():
    while True:
        code = "".join(_rng.choice(ROOM_ALPHABET) for _ in range(5))
        if code not in rooms and code not in parties:
            return code


def sit(c, party, seat):
    c.party, c.seat = party, seat
    seat.client = c
    seat.away_since = 0.0
    party.touched = time.time()


def stand_up(c, for_good):
    """The phone left (for good) or lost its connection (its seat is kept for a while)."""
    party, seat = c.party, c.seat
    c.party = c.seat = None
    if party is None or seat.client is not c:
        return
    seat.client = None
    seat.away_since = time.time()
    if for_good:
        remove(party, seat)
    else:
        party.tell(seat, {"t": "away", "id": seat.id})


def remove(party, seat):
    party.seats.pop(seat.id, None)
    if not party.seats:
        parties.pop(party.code, None)
        return
    party.tell(seat, {"t": "gone", "id": seat.id})
    if party.host == seat.id:
        here = [s.id for s in party.seats.values() if s.client is not None] or list(party.seats)
        party.host = min(here)
        party.tell(None, {"t": "host", "id": party.host})


def sweep(now=None):
    """Gives up seats of phones that did not come back."""
    now = now or time.time()
    for party in list(parties.values()):
        empty = all(s.client is None for s in party.seats.values())
        for seat in list(party.seats.values()):
            if seat.client is None and now - seat.away_since > (EMPTY_KEPT if empty else SEAT_KEPT):
                remove(party, seat)
        if now - party.touched > 3 * 3600:
            for seat in list(party.seats.values()):
                if seat.client is not None:
                    seat.client.text({"t": "error", "why": "old", "msg": "The room was closed because nobody played."})
                    seat.client.stop()
            parties.pop(party.code, None)


def party_message(c, t, m):
    """Returns True when the message belonged to a party room."""
    if t == "open":
        leave_all(c)
        if len(parties) >= MAX_ROOMS:
            c.text({"t": "error", "why": "full", "msg": "The room server is full. Try again later."})
            return True
        party = Party(new_code())
        parties[party.code] = party
        seat = party.seats[0] = Seat(0, clean(m.get("name"), 12), clean(m.get("skin"), 40))
        sit(c, party, seat)
        party.welcome(seat)
        return True
    if t == "enter":
        code = str(m.get("code") or "").upper().strip()[:8]
        party = parties.get(code)
        if party is None:
            if code in rooms:
                c.text({"t": "error", "why": "version", "msg": "Your friend has an older version of the game. Both need the newest one."})
            else:
                c.text({"t": "error", "why": "code", "msg": "Room not found. Check the code."})
            return True
        if c.party is party:
            return True
        free = [i for i in range(MAX_PLAYERS) if i not in party.seats]
        if not free:
            c.text({"t": "error", "why": "full", "msg": f"This room is full. {MAX_PLAYERS} friends can play together."})
            return True
        leave_all(c)
        seat = party.seats[free[0]] = Seat(free[0], clean(m.get("name"), 12), clean(m.get("skin"), 40))
        sit(c, party, seat)
        party.welcome(seat)
        party.tell(seat, {"t": "new", **seat.card()})
        return True
    if t == "again":  # a phone comes back after its connection was lost
        party = parties.get(str(m.get("code") or ""))
        seat = party.seats.get(m.get("id")) if party and isinstance(m.get("id"), int) else None
        if seat is None or not secrets.compare_digest(seat.key, str(m.get("key") or "")):
            c.text({"t": "error", "why": "lost", "msg": "The room is closed."})
            return True
        old = seat.client
        if old is not None and old is not c:
            old.party = old.seat = None
            old.stop()
        seat.name = clean(m.get("name"), 12) or seat.name
        seat.skin = clean(m.get("skin"), 40) or seat.skin
        sit(c, party, seat)
        party.welcome(seat)
        party.tell(seat, {"t": "back", **seat.card()})
        return True
    party, seat = c.party, c.seat
    if party is None:
        return False
    party.touched = time.time()
    if t == "say":  # anything the game wants to tell the friends
        m["id"] = seat.id
        party.tell(seat, m)
    elif t == "state" and seat.id == party.host and isinstance(m.get("s"), dict):
        party.state = m["s"]
        party.tell(seat, {"t": "state", "s": party.state})
    elif t == "me":
        seat.name = clean(m.get("name"), 12) or seat.name
        seat.skin = clean(m.get("skin"), 40) or seat.skin
        party.tell(seat, {"t": "me", **seat.card()})
    elif t == "leave":
        stand_up(c, True)
    return True


def party_bytes(c, data):
    """Live data: first byte says what it is (1 position, 3 voice). The friends get it with the seat number in front."""
    party, seat = c.party, c.seat
    if party is None or not data:
        return
    party.touched = time.time()
    packet = bytes([seat.id]) + data
    key = (seat.id, data[0]) if data[0] == 1 else None
    for other in party.others(seat):
        other.live(key, packet)


# ---------------------------------------------------------------- old rooms for two (game 1.2.2 to 2.2.0)


class Room:
    def __init__(self, code):
        self.code = code
        self.host = None
        self.guest = None
        self.host_skin = None
        self.touched = time.time()


def send(c, message):
    if c is not None:
        c.text(message)


def leave(c):
    room, c.room = c.room, None
    if room is None:
        return
    if room.host is c:
        # Host gone: the room closes and the guest is told.
        guest = room.guest
        if guest is not None:
            guest.room = None
            send(guest, {"t": "peerLeft", "host": True})
        rooms.pop(room.code, None)
    elif room.guest is c:
        room.guest = None
        send(room.host, {"t": "peerLeft"})


def leave_all(c):
    leave(c)
    stand_up(c, True)


def handle(c, m):
    t = m.get("t")
    if t == "ping":
        # Clock sync: echo the client's time with the server's.
        send(c, {"t": "pong", "c": m.get("c"), "s": int(time.time() * 1000)})
        return
    if party_message(c, t, m):
        return
    if t == "create":
        leave_all(c)
        room = Room(new_code())
        room.host = c
        room.host_skin = m.get("skin")
        rooms[room.code] = room
        c.room = room
        send(c, {"t": "created", "code": room.code})
        return
    if t == "join":
        code = str(m.get("code") or "").upper().strip()
        room = rooms.get(code)
        if room is None and code in parties:
            send(c, {"t": "error", "msg": "Your friend has a newer version of the game. Please update yours."})
            return
        if room is None or room.host is None:
            send(c, {"t": "error", "msg": "Room not found. Check the code."})
            return
        if room.host is c:
            send(c, {"t": "error", "msg": "You are the host of this room."})
            return
        if room.guest is not None and room.guest is not c:
            send(c, {"t": "error", "msg": "This room is already full."})
            return
        if c.room is not room:
            leave_all(c)
        room.guest = c
        room.touched = time.time()
        c.room = room
        send(c, {"t": "joined", "code": code, "skin": room.host_skin})
        send(room.host, {"t": "peer", "skin": m.get("skin")})
        return
    if t == "leave":
        leave(c)
        return
    if isinstance(t, str) and t in FORWARDED:
        room = c.room
        if room is None:
            return
        room.touched = time.time()
        send(room.guest if c is room.host else room.host, m)


# ---------------------------------------------------------------- connections


@app.get("/", response_class=PlainTextResponse)
async def health():
    return f"Twin Penguin Rush relay OK ({len(rooms) + len(parties)} rooms)"


async def relay(ws: WebSocket):
    await ws.accept()
    start_sweeper()
    c = Client(ws)
    writer = asyncio.create_task(c.writer())
    count, size, window = 0, 0, time.time()
    try:
        while not c.closed:
            got = await ws.receive()
            if got.get("type") != "websocket.receive":
                break
            data, text = got.get("bytes"), got.get("text")
            length = len(data if data is not None else text or "")
            now = time.time()
            if now - window >= 1:
                window, count, size = now, 0, 0
            count += 1
            size += length
            if count > 400 or size > 120000 or length > 4096:  # flood guard
                continue
            if data is not None:
                if length <= 1200:
                    party_bytes(c, data)
                continue
            try:
                message = json.loads(text)
            except (ValueError, TypeError):
                continue
            if isinstance(message, dict):
                handle(c, message)
    except Exception:
        pass  # disconnect or bad frame
    finally:
        leave(c)
        stand_up(c, False)
        c.stop()
        try:
            await asyncio.wait_for(writer, 5)
        except Exception:
            writer.cancel()


_sweeper = None


def start_sweeper():
    global _sweeper
    if _sweeper is None or _sweeper.done():
        _sweeper = asyncio.create_task(sweep_forever())


async def sweep_forever():
    """Drops rooms nobody uses any more."""
    while True:
        await asyncio.sleep(10)
        try:
            sweep()
            cutoff = time.time() - 3 * 3600
            for code, room in list(rooms.items()):
                if room.touched < cutoff:
                    for c in (room.host, room.guest):
                        if c is not None:
                            c.room = None
                            c.stop()
                    rooms.pop(code, None)
        except Exception:
            pass


def run_on_huggingface():
    """Gradio status page + the relay on Gradio's own server (ZeroGPU Spaces)."""
    import gradio as gr

    def count():
        return f"{len(rooms) + len(parties)} open rooms"

    with gr.Blocks(title="Twin Penguin Relay") as demo:
        gr.Markdown("# Twin Penguin Rush — online room server\nThe game connects to `/relay` on this Space.")
        rooms_box = gr.Textbox(label="Open rooms", interactive=False)
        refresh = gr.Button("Refresh")
        refresh.click(count, None, rooms_box)
        demo.load(count, None, rooms_box)
        try:
            # Registers the unused GPU-marked function with the page.
            gr.Button("GPU check", visible=False).click(_gpu_startup_check, None, None)
        except NameError:
            pass

    # ssr_mode=False: no Node page server in front, so /relay reaches this Python server.
    result = demo.launch(server_name="0.0.0.0", server_port=int(os.environ.get("PORT", "7860")), prevent_thread_lock=True, ssr_mode=False)
    server_app = getattr(demo, "server_app", None) or (result[0] if result else None)
    server_app.add_api_websocket_route("/relay", relay)
    demo.block_thread()


app.add_api_websocket_route("/", relay)
app.add_api_websocket_route("/relay", relay)

if __name__ == "__main__":
    if os.environ.get("SPACE_ID"):
        run_on_huggingface()
    else:
        uvicorn.run(app, host="0.0.0.0", port=int(os.environ.get("PORT", "7860")), ws_ping_interval=15, ws_ping_timeout=30, ws_max_size=65536, log_level="warning")
