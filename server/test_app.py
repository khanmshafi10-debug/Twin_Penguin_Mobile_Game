"""Checks the room server from the outside, with real connections.

    python server/test_app.py            starts its own server on a free port
    python server/test_app.py ws://...   checks a server that already runs
"""
import asyncio
import json
import os
import socket
import subprocess
import sys
import time

import websockets

results = []


def check(name, ok, extra=""):
    results.append(bool(ok))
    print(("ok   " if ok else "BAD  ") + name + (f"  ({extra})" if extra else ""))


class Phone:
    def __init__(self, url):
        self.url = url

    async def __aenter__(self):
        self.ws = await websockets.connect(self.url, max_size=65536)
        return self

    async def __aexit__(self, *_):
        await self.ws.close()

    async def say(self, **m):
        await self.ws.send(json.dumps(m))

    async def raw(self, data):
        await self.ws.send(data)

    async def get(self, kind=None, wait=4):
        """Next message; with kind, everything else before it is skipped."""
        end = time.time() + wait
        while True:
            got = await asyncio.wait_for(self.ws.recv(), max(0.01, end - time.time()))
            m = got if isinstance(got, bytes) else json.loads(got)
            if kind is None or (kind is bytes and isinstance(m, bytes)) or (isinstance(m, dict) and m.get("t") == kind):
                return m

    async def quiet(self, wait=0.3):
        try:
            return await asyncio.wait_for(self.ws.recv(), wait)
        except asyncio.TimeoutError:
            return None


async def old_game(url):
    async with Phone(url) as a, Phone(url) as b, Phone(url) as c:
        await a.say(t="create", skin="hd2:3")
        code = (await a.get("created"))["code"]
        await b.say(t="join", code=code.lower(), skin="hd2:1")
        j, p = await b.get("joined"), await a.get("peer")
        check("old game: join by code", j["skin"] == "hd2:3" and p["skin"] == "hd2:1")
        await a.say(t="start", seed=5, map=2)
        check("old game: start arrives", (await b.get("start")) == {"t": "start", "seed": 5, "map": 2})
        await b.say(t="in", d=12.5, u=1)
        check("old game: position arrives unchanged", (await a.get("in")) == {"t": "in", "d": 12.5, "u": 1})
        await c.say(t="join", code=code, skin="x")
        check("old game: third player is refused", "full" in (await c.get("error"))["msg"])
        await c.say(t="enter", code=code, name="Neu", skin="hd3:0")
        check("new phone, old room: told why", (await c.get("error"))["why"] == "version")
        await c.say(t="ping", c=77)
        check("ping", (await c.get("pong"))["c"] == 77)
        await b.ws.close()
        check("old game: guest left", (await a.get("peerLeft")) == {"t": "peerLeft"})
        await c.say(t="join", code=code, skin="hd2:0")
        await c.get("joined")
        await a.say(t="leave")
        check("old game: host left", (await c.get("peerLeft")).get("host") is True)


async def party(url):
    ph = [Phone(url) for _ in range(5)]
    for p in ph:
        await p.__aenter__()
    a, b, c, d, e = ph
    await a.say(t="open", name=" Ali<b>", skin="hd3:3")
    ra = await a.get("room")
    code = ra["code"]
    check("room: opened", len(code) == 5 and ra["id"] == 0 and ra["host"] == 0 and ra["all"][0]["name"] == "Alib")
    await b.say(t="enter", code=code.lower(), name="Bina", skin="hd3:1")
    rb = await b.get("room")
    check("room: second friend", rb["id"] == 1 and [s["name"] for s in rb["all"]] == ["Alib", "Bina"])
    check("room: first friend is told", (await a.get("new"))["name"] == "Bina")
    await a.say(t="state", s={"at": "isle", "hour": 2})
    check("state arrives", (await b.get("state"))["s"] == {"at": "isle", "hour": 2})
    await b.say(t="state", s={"at": "bad"})
    await c.say(t="enter", code=code, name="Cem", skin="hd3:0")
    rc = await c.get("room")
    check("late friend knows the state, guests cannot change it", rc["state"] == {"at": "isle", "hour": 2} and rc["id"] == 2)
    await d.say(t="enter", code=code, name="Dua", skin="hd3:0")
    check("fourth friend", (await d.get("room"))["id"] == 3)
    await e.say(t="enter", code=code, name="Eli", skin="hd3:0")
    check("fifth friend is refused", (await e.get("error"))["why"] == "full")
    await e.say(t="join", code=code, skin="hd2:0")
    check("old phone, new room: told to update", "newer version" in (await e.get("error"))["msg"])
    await b.say(t="say", k="wave", id=9)
    got = [await x.get("say") for x in (a, c, d)]
    check("message to all, with the true sender", all(g["id"] == 1 and g["k"] == "wave" for g in got))
    await b.raw(bytes([3, 1, 2, 3]))
    got = [await x.get(bytes) for x in (a, c, d)]
    check("voice to all, seat number in front", all(g == bytes([1, 3, 1, 2, 3]) for g in got))
    heard = []
    while (m := await b.quiet()) is not None:
        heard.append(m)
    check("nobody hears themselves", all(not isinstance(m, bytes) and json.loads(m)["t"] in ("new", "error") for m in heard), f"waiting: {heard}"[:120])
    # lost connection and back
    await b.ws.close()
    check("friends see that the connection was lost", (await a.get("away"))["id"] == 1)
    async with Phone(url) as b2:
        await b2.say(t="again", code=code, id=1, key="wrong")
        check("a wrong key does not get the seat", (await b2.get("error"))["why"] == "lost")
        await b2.say(t="again", code=code, id=1, key=rb["key"], name="Bina", skin="hd3:4")
        r = await b2.get("room")
        check("back on the same seat", r["id"] == 1 and r["state"]["hour"] == 2 and len(r["all"]) == 4)
        check("friends see the return", (await a.get("back"))["skin"] == "hd3:4")
        # the phone changed its network: the old connection is still open for the server
        async with Phone(url) as b3:
            await b3.say(t="again", code=code, id=1, key=rb["key"])
            check("new connection replaces a hanging one", (await b3.get("room"))["id"] == 1)
            await b3.raw(bytes([1, 5]))
            check("live data from the new connection", (await a.get(bytes)) == bytes([1, 1, 5]))
            await a.say(t="leave")
            check("host leaves: friends are told", (await c.get("gone"))["id"] == 0)
            check("host leaves: next friend is the host", (await c.get("host"))["id"] == 1)
            await a.say(t="enter", code=code, name="Ali", skin="hd3:0")
            r = await a.get("room")
            check("comes in again as a guest", r["id"] == 0 and r["host"] == 1)
            await b3.say(t="say", k="x")
    for p in ph:
        try:
            await p.__aexit__()
        except Exception:
            pass


async def load(url, rooms=6, seconds=6):
    """Six full rooms: everybody walks (15 a second) and talks (25 a second)."""
    phones, late, count, sent = [], [], [0], [0]

    async def reader(p):
        try:
            while True:
                m = await p.ws.recv()
                if isinstance(m, bytes) and m[1] == 3:
                    count[0] += 1
                    late.append(time.perf_counter() - int.from_bytes(m[2:10], "little") / 1e9)
        except Exception:
            pass

    async def talk(p):
        end = time.time() + seconds
        k = 0
        while time.time() < end:
            await p.raw(bytes([3]) + int(time.perf_counter() * 1e9).to_bytes(8, "little") + bytes(130))
            sent[0] += 1
            if k % 2 == 0:
                await p.raw(bytes([1]) + bytes(20))
            k += 1
            await asyncio.sleep(0.04)

    for _ in range(rooms):
        four = [Phone(url) for _ in range(4)]
        for p in four:
            await p.__aenter__()
        await four[0].say(t="open", name="a", skin="s")
        code = (await four[0].get("room"))["code"]
        for p in four[1:]:
            await p.say(t="enter", code=code, name="b", skin="s")
            await p.get("room")
        phones += four
    readers = [asyncio.create_task(reader(p)) for p in phones]
    await asyncio.gather(*(talk(p) for p in phones))
    await asyncio.sleep(0.5)
    late.sort()
    check("24 players talk at once: nothing lost", count[0] == sent[0] * 3, f"{count[0]} of {sent[0] * 3}, half under {late[len(late) // 2] * 1000:.1f} ms, 99% under {late[int(len(late) * .99)] * 1000:.1f} ms")
    for p in phones:
        await p.__aexit__()
    for r in readers:
        r.cancel()


async def slow_phone(url):
    """A phone that stops reading must not hold up its friends."""
    async with Phone(url) as a, Phone(url) as b:
        await a.say(t="open", name="a", skin="s")
        code = (await a.get("room"))["code"]
        await b.say(t="enter", code=code, name="b", skin="s")
        await b.get("room")
        raw = socket.socket()
        raw.setsockopt(socket.SOL_SOCKET, socket.SO_RCVBUF, 4096)
        raw.connect((url.split("/")[2].split(":")[0], int(url.split(":")[2].split("/")[0])))
        reader, writer = await asyncio.open_connection(sock=raw, limit=4096)
        key = "dGhlIHNhbXBsZSBub25jZQ=="
        writer.write(f"GET /relay HTTP/1.1\r\nHost: x\r\nUpgrade: websocket\r\nConnection: Upgrade\r\nSec-WebSocket-Key: {key}\r\nSec-WebSocket-Version: 13\r\n\r\n".encode())
        await reader.readuntil(b"\r\n\r\n")
        data = json.dumps({"t": "enter", "code": code, "name": "slow", "skin": "s"}).encode()
        writer.write(bytes([0x81, 0x80 | len(data), 0, 0, 0, 0]) + data)
        await writer.drain()
        await a.get("new")
        await a.get("new")
        worst, n = 0, 0
        for burst in range(5):  # 800 KB to a phone that reads nothing
            for _ in range(80):
                for x, y in ((a, b), (b, a)):
                    n = (n + 1) % 256
                    t = time.perf_counter()
                    await x.raw(bytes([3, n]) + bytes(1000))
                    while (await y.get(bytes))[2] != n:
                        pass
                    worst = max(worst, time.perf_counter() - t)
            await asyncio.sleep(1.05)
        check("a slow phone does not slow the others", worst < 0.25, f"worst {worst * 1000:.0f} ms")
        writer.close()


async def main():
    proc = None
    if len(sys.argv) > 1:
        url = sys.argv[1]
    else:
        with socket.socket() as s:
            s.bind(("127.0.0.1", 0))
            port = s.getsockname()[1]
        env = dict(os.environ, PORT=str(port))
        env.pop("SPACE_ID", None)
        proc = subprocess.Popen([sys.executable, os.path.join(os.path.dirname(os.path.abspath(__file__)), "app.py")], env=env)
        url = f"ws://127.0.0.1:{port}/relay"
        for _ in range(60):
            try:
                async with Phone(url):
                    break
            except OSError:
                await asyncio.sleep(0.25)
    try:
        await old_game(url)
        await party(url)
        if proc:
            await slow_phone(url)
        await load(url, *((6, 6) if proc else (1, 4)))
    finally:
        if proc:
            proc.terminate()
    print(f"{sum(results)} of {len(results)} checks passed")
    sys.exit(0 if all(results) else 1)


asyncio.run(main())
