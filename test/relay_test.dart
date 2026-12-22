import 'dart:async';
import 'dart:convert';
import 'dart:io';

import 'package:flutter_test/flutter_test.dart';

import '../server/relay.dart';

/// A test player: a WebSocket plus a queue of decoded messages.
class _Client {
  final WebSocket ws;
  final _inbox = StreamController<Map<String, dynamic>>.broadcast();
  final List<Map<String, dynamic>> got = [];

  _Client(this.ws) {
    ws.listen((d) {
      final m = jsonDecode(d as String) as Map<String, dynamic>;
      got.add(m);
      _inbox.add(m);
    });
  }

  static Future<_Client> connect(int port) async => _Client(await WebSocket.connect('ws://127.0.0.1:$port'));

  void send(Map<String, Object?> m) => ws.add(jsonEncode(m));

  Future<Map<String, dynamic>> next(String type) {
    final already = got.where((m) => m['t'] == type);
    if (already.isNotEmpty) {
      final m = already.first;
      got.remove(m);
      return Future.value(m);
    }
    return _inbox.stream.firstWhere((m) => m['t'] == type).then((m) {
      got.remove(m);
      return m;
    }).timeout(const Duration(seconds: 3));
  }

  Future<void> close() => ws.close();
}

void main() {
  late RelayServer server;

  setUp(() async {
    HttpOverrides.global = null;
    server = RelayServer();
    await server.start(port: 0, address: InternetAddress.loopbackIPv4);
  });

  tearDown(() => server.stop());

  test('host creates a room, friend joins with the code, messages pass both ways', () async {
    final host = await _Client.connect(server.port);
    final guest = await _Client.connect(server.port);

    host.send({'t': 'create', 'skin': 'character_classic'});
    final created = await host.next('created');
    final code = created['code'] as String;
    expect(code, hasLength(5));
    expect(code.split('').every(roomAlphabet.contains), isTrue);

    guest.send({'t': 'join', 'code': code.toLowerCase(), 'skin': 'character_scarf'});
    expect((await guest.next('joined'))['skin'], 'character_classic');
    expect((await host.next('peer'))['skin'], 'character_scarf');

    host.send({'t': 'start', 'seed': 42, 'map': 'split', 'at': 1});
    expect((await guest.next('start'))['seed'], 42);
    guest.send({'t': 'in', 's': 120, 'a': 'jump'});
    expect((await host.next('in'))['a'], 'jump');

    // Unknown message types are not relayed.
    guest.send({'t': 'hack', 'x': 1});
    host.send({'t': 'ping', 'c': 5});
    final pong = await host.next('pong');
    expect(pong['c'], 5);
    expect(host.got.where((m) => m['t'] == 'hack'), isEmpty);

    await host.close();
    await guest.close();
  });

  test('wrong code and full room are refused', () async {
    final host = await _Client.connect(server.port);
    final a = await _Client.connect(server.port);
    final b = await _Client.connect(server.port);
    a.send({'t': 'join', 'code': 'ZZZZZ'});
    expect((await a.next('error'))['msg'], contains('not found'));

    host.send({'t': 'create'});
    final code = (await host.next('created'))['code'];
    a.send({'t': 'join', 'code': code});
    await a.next('joined');
    b.send({'t': 'join', 'code': code});
    expect((await b.next('error'))['msg'], contains('full'));

    for (final c in [host, a, b]) {
      await c.close();
    }
  });

  test('when the host leaves the friend is told and the room closes', () async {
    final host = await _Client.connect(server.port);
    final guest = await _Client.connect(server.port);
    host.send({'t': 'create'});
    final code = (await host.next('created'))['code'];
    guest.send({'t': 'join', 'code': code});
    await guest.next('joined');

    await host.close();
    expect((await guest.next('peerLeft'))['host'], isTrue);
    await Future<void>.delayed(const Duration(milliseconds: 50));
    expect(server.rooms, isEmpty);
    await guest.close();
  });

  test('when the friend leaves the host can be joined again', () async {
    final host = await _Client.connect(server.port);
    final guest = await _Client.connect(server.port);
    host.send({'t': 'create'});
    final code = (await host.next('created'))['code'];
    guest.send({'t': 'join', 'code': code});
    await guest.next('joined');
    await guest.close();
    await host.next('peerLeft');

    final again = await _Client.connect(server.port);
    again.send({'t': 'join', 'code': code});
    await again.next('joined');
    await host.next('peer');
    await host.close();
    await again.close();
  });
}
