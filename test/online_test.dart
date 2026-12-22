import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:twin_penguin_rush/game/models/game_models.dart';
import 'package:twin_penguin_rush/game/models/online_models.dart';
import 'package:twin_penguin_rush/ui/main_menu_overlay.dart';
import 'package:twin_penguin_rush/ui/online_room_sheet.dart';

void main() {
  group('OnlineState follows the engine events', () {
    test('host: create, friend joins, race, friend leaves', () {
      var s = const OnlineState(phase: OnlinePhase.connecting, role: 'host');
      s = s.apply({'ev': 'created', 'code': 'K7Q2M'});
      expect(s.phase, OnlinePhase.waiting);
      expect(s.isHost, isTrue);
      expect(s.side, GameSide.left);
      expect(s.code, 'K7Q2M');

      s = s.apply({'ev': 'peerJoined'});
      expect(s.phase, OnlinePhase.ready);
      expect(s.peer, isTrue);
      expect(s.notice, 'Your friend joined!');

      s = s.apply({'ev': 'ping', 'ms': 48.6});
      expect(s.pingMs, 49);

      s = s.apply({'ev': 'started', 'side': 'left'});
      expect(s.phase, OnlinePhase.racing);
      expect(s.backToRoom().phase, OnlinePhase.ready);

      s = s.apply({'ev': 'peerLeft'});
      expect(s.phase, OnlinePhase.waiting);
      expect(s.peer, isFalse);
      expect(s.inRoom, isTrue);
    });

    test('a sleeping server shows a waking-up message, and wake addresses are right', () {
      var s = const OnlineState(phase: OnlinePhase.connecting, role: 'host');
      s = s.apply({'ev': 'slow'});
      expect(s.waking, isTrue);
      s = s.apply({'ev': 'created', 'code': 'ABCDE'});
      expect(s.waking, isFalse);
      expect(relayWakeUri('wss://relay.example.com/relay')!.toString(), 'https://relay.example.com/');
      expect(relayWakeUri('ws://10.0.0.5:8787')!.toString(), 'http://10.0.0.5:8787/');
      expect(relayWakeUri('ws://127.0.0.1:8787'), isNull);
    });

    test('guest: join, then the host closes the room', () {
      var s = const OnlineState(phase: OnlinePhase.connecting, role: 'guest');
      s = s.apply({'ev': 'joined', 'code': 'K7Q2M'});
      expect(s.phase, OnlinePhase.ready);
      expect(s.side, GameSide.right);
      s = s.apply({'ev': 'peerLeft', 'host': true});
      expect(s.inRoom, isFalse);
      expect(s.notice, contains('closed'));
    });

    test('a bad code or no server leaves the player out of the room with a message', () {
      var s = const OnlineState(phase: OnlinePhase.connecting, role: 'guest');
      s = s.apply({'ev': 'error', 'msg': 'Room not found. Check the code.'});
      expect(s.inRoom, isFalse);
      expect(s.error, contains('not found'));
      s = const OnlineState(phase: OnlinePhase.racing, role: 'host', code: 'AAAAA', peer: true);
      s = s.apply({'ev': 'closed', 'msg': 'Connection to the game server was lost.'});
      expect(s.phase, OnlinePhase.idle);
      expect(s.error, contains('lost'));
    });
  });

  group('Room screen', () {
    late List<String> calls;

    Future<void> pump(WidgetTester tester, OnlineState state) async {
      calls = [];
      tester.view.physicalSize = const Size(915, 412);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
      await tester.pumpWidget(MaterialApp(
        home: Scaffold(
          body: OnlineRoomSheet(
            state: state,
            mapLabel: 'SPLIT',
            serverUrl: 'ws://127.0.0.1:8787',
            onCreate: () => calls.add('create'),
            onJoin: (c) => calls.add('join:$c'),
            onStart: () => calls.add('start'),
            onToggleMap: () => calls.add('map'),
            onLeave: () => calls.add('leave'),
            onClose: () => calls.add('close'),
            onServerChanged: (u) => calls.add('server:$u'),
          ),
        ),
      ));
      await tester.pump(const Duration(milliseconds: 300));
    }

    testWidgets('choose create or join, type a code, join', (tester) async {
      await pump(tester, const OnlineState());
      expect(find.text('CREATE ROOM'), findsOneWidget);
      await tester.tap(find.text('CREATE ROOM'));
      expect(calls, ['create']);

      await tester.tap(find.text('JOIN ROOM'));
      await tester.pump();
      await tester.enterText(find.byKey(const ValueKey('roomCodeField')), 'k7q2m!');
      await tester.pump();
      await tester.tap(find.text('JOIN'));
      expect(calls.last, 'join:K7Q2M');
      expect(tester.takeException(), isNull);
    });

    testWidgets('host waiting shows the code; ready host can start; guest waits', (tester) async {
      await pump(tester, const OnlineState(phase: OnlinePhase.waiting, role: 'host', code: 'K7Q2M'));
      expect(find.text('K7Q2M'), findsOneWidget);
      expect(find.textContaining('CYAN'), findsOneWidget);
      expect(find.text('START RACE'), findsNothing);

      await pump(tester, const OnlineState(phase: OnlinePhase.ready, role: 'host', code: 'K7Q2M', peer: true, pingMs: 40));
      await tester.tap(find.text('START RACE'));
      expect(calls, ['start']);
      expect(find.text('40 ms'), findsOneWidget);

      await pump(tester, const OnlineState(phase: OnlinePhase.ready, role: 'guest', code: 'K7Q2M', peer: true));
      expect(find.text('START RACE'), findsNothing);
      expect(find.textContaining('ORANGE'), findsOneWidget);
      expect(find.textContaining('Waiting for the host'), findsOneWidget);
      await tester.tap(find.byTooltip('Leave room'));
      expect(calls, ['leave']);
      expect(tester.takeException(), isNull);
    });

    testWidgets('errors are shown', (tester) async {
      await pump(tester, const OnlineState(error: "Can't reach the game server."));
      expect(find.textContaining("Can't reach"), findsOneWidget);
    });
  });

  testWidgets('home screen offers PLAY WITH FRIEND', (tester) async {
    tester.view.physicalSize = const Size(915, 412);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    var opened = false;
    await tester.pumpWidget(MaterialApp(
      home: Scaffold(
        body: Stack(children: [
          MainMenuOverlay(
            bestScore: 0,
            onPlay: () {},
            onSkins: () {},
            onTutorial: () {},
            onToggleAudio: () {},
            onPlayOnline: () => opened = true,
          ),
        ]),
      ),
    ));
    await tester.pump(const Duration(seconds: 2));
    await tester.tap(find.text('PLAY WITH FRIEND'));
    expect(opened, isTrue);
    expect(tester.takeException(), isNull);
  });
}
