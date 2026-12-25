# Twin Penguin Rush — online room server

There are two versions here:

* **`app.py` (Python)** is the live server. It serves the HD game 2.3 and newer
  (rooms for up to 4 friends, race or Penguin Island, voice) and still the
  older games with rooms for two.
* **`relay.dart`** is the first version. It only knows the old rooms for two.

## Friends rooms (game 2.3 and newer)

One player makes a room and sends the 5-letter code. Up to three friends enter
it. All stay in the room for as many races and island walks as they like. When
the host leaves, the next friend becomes the host. A phone that loses its
connection keeps its seat for 90 seconds and comes back by itself.

The server only hands messages on. It does not simulate the game, write files
or keep voices. Names and outfits are in memory only while the room is open. Every phone has its own queue, so a
slow phone never makes the others wait; old positions are replaced by newer ones.

Text messages are JSON. Client to server: `open {name, skin}`,
`enter {code, name, skin}`, `again {code, id, key}` (come back), `me {name, skin}`,
`state {s}` (host only), `say {...}` (to all friends), `leave`, `ping {c}`.
Server to client: `room`, `new`, `me`, `away`, `back`, `gone`, `host`, `state`,
`say`, `error {why, msg}`, `pong {c, s}`.

Live data is binary. The first byte says what it is (1 = position, 3 = voice).
The friends get it with the seat number in front.

Test it: `python server/test_app.py` starts the server on a free port and checks
it with real connections (30 checks). `python server/test_app.py ws://...` checks
a server that already runs. Needs `fastapi`, `uvicorn` and `websockets`.

**Update the live server before a new game version goes out.** An old server
does not know the new rooms: the game would only show "Connecting".

## Old rooms for two (game 1.2.2 to 2.2)

`relay.dart` is the server for **Play with a friend**. One player taps
**CREATE ROOM** and gets a 5-letter code. The friend taps **JOIN ROOM** and types
the code. The host picks the map and taps **START RACE**. Each phone controls
its own penguin: the host is the cyan (left) penguin, the friend is the orange
(right) one.

The server only creates rooms and passes small messages between the two
phones. Both phones run the same race from a shared random seed and a
synchronised clock, so the server never simulates anything. One small server
can host thousands of rooms. It uses only Dart's built-in libraries.

## Run it on this PC (testing / same Wi-Fi)

```
dart run server/relay.dart          # listens on port 8787
```

* Phones on the **same Wi-Fi** as the PC: on the room screen tap **SERVER** and
  enter `ws://<PC Wi-Fi IP>:8787` (for example `ws://192.168.1.10:8787`).
  Windows may ask to allow Dart through the firewall: allow it for private networks.
* A phone on USB: run `adb reverse tcp:8787 tcp:8787` and keep the default
  `ws://127.0.0.1:8787`.

## Live server

The game uses **wss://khanmshafi-twin-penguin-relay.hf.space/relay**: a free Hugging
Face Space (`khanmshafi/twin-penguin-relay`) running `app.py`, the Python
version of this relay (same protocol). Free Spaces sleep after about 2 days
without players; the game wakes the server when the room screen opens.

To update it: upload a new `app.py` on the Space's **Files** page.

## Put it online (play from anywhere)

Any host that runs a Docker container or a Dart program works. Use **wss://**
(TLS) in the app when the host gives you https.

* **Render.com / Railway / Fly.io:** create a new web service from this
  `server/` folder. The included `Dockerfile` builds a small native binary. The
  service reads `$PORT` automatically.
* **Any VPS:** `dart compile exe server/relay.dart -o relay`, then run `./relay`
  (put it behind a reverse proxy such as Caddy or nginx for TLS).

Then point the app at it, either:

* **at build time:**
  `flutter build apk --release --dart-define=TPR_RELAY_URL=wss://your-server.example.com`
* **or in the app:** room screen → **SERVER** → type the address. It is saved on the phone.

A plain `GET /` on the server answers `Twin Penguin Rush relay OK (N rooms)`,
which you can use as a health check.

## Protocol (for reference)

JSON over WebSocket. Client → server: `create`, `join {code}`, `leave`,
`ping {c}`. Server → client: `created {code}`, `joined {code}`, `peer`,
`peerLeft {host?}`, `error {msg}`, `pong {c, s}`. Game messages are passed to
the other player unchanged: `start {seed, map, at}`, `in {s, a}`,
`crash`, `food {id, v}`, `pause {s}`, `pauseAck {s}`, `resume {at}`, `rematch`.

Limits: 4 KB per message, 400 messages per second per player. Rooms idle for
3 hours are removed.
