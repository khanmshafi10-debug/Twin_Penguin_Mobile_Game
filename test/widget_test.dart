import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:twin_penguin_rush/game/models/game_models.dart';
import 'package:twin_penguin_rush/ui/touch_controls.dart';
import 'package:twin_penguin_rush/ui/hud_overlay.dart';
import 'package:twin_penguin_rush/ui/game_over_modal.dart';
import 'package:twin_penguin_rush/ui/main_menu_overlay.dart';
import 'package:twin_penguin_rush/ui/loading_screen.dart';
import 'package:twin_penguin_rush/ui/character_select_modal.dart';

void main() {
  group('Button-free swipe controls', () {
    late List<String> got;

    Future<void> pump(WidgetTester tester) async {
      got = [];
      tester.view.physicalSize = const Size(900, 400);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
      await tester.pumpWidget(MaterialApp(
        home: Scaffold(
          body: Stack(children: [TouchControls(onAction: (side, action) => got.add('${side.name}:${action.name}'))]),
        ),
      ));
    }

    testWidgets('no buttons on screen, only a fading hint', (tester) async {
      await pump(tester);
      expect(find.text('JUMP'), findsNothing);
      expect(find.text('SLIDE'), findsNothing);
      expect(find.textContaining('SWIPE'), findsNWidgets(2));
      await tester.pump(const Duration(seconds: 6));
    });

    testWidgets('online: the whole screen steers only your own penguin', (tester) async {
      got = [];
      tester.view.physicalSize = const Size(900, 400);
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);
      await tester.pumpWidget(MaterialApp(
        home: Scaffold(
          body: Stack(children: [
            TouchControls(localSide: GameSide.right, onAction: (side, action) => got.add('${side.name}:${action.name}')),
          ]),
        ),
      ));
      await tester.dragFrom(const Offset(150, 250), const Offset(0, -80)); // left half
      await tester.dragFrom(const Offset(750, 250), const Offset(-80, 0)); // right half
      await tester.tapAt(const Offset(100, 200)); // left half tap
      expect(got, ['right:jump', 'right:left', 'right:jump']);
      await tester.pump(const Duration(seconds: 6));
    });

    testWidgets('each half steers its own penguin', (tester) async {
      await pump(tester);
      await tester.dragFrom(const Offset(200, 250), const Offset(0, -80)); // left half, up
      await tester.dragFrom(const Offset(700, 150), const Offset(0, 80)); // right half, down
      await tester.dragFrom(const Offset(200, 200), const Offset(-80, 0)); // left half, left
      await tester.dragFrom(const Offset(700, 200), const Offset(80, 0)); // right half, right
      await tester.tapAt(const Offset(650, 200)); // tap = jump
      await tester.tapAt(const Offset(100, 20)); // HUD strip: ignored
      expect(got, ['left:jump', 'right:slide', 'left:left', 'right:right', 'right:jump']);
      await tester.pump(const Duration(seconds: 6));
    });
  });

  testWidgets('HudOverlay renders distance and best record correctly', (WidgetTester tester) async {
    const scoreData = ScoreData(score: 184, best: 420, combo: 3, speedPercent: 0.5, food: 17);

    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: Stack(
            children: [
              HudOverlay(
                scoreData: scoreData,
                onPause: () {},
                onToggleAudio: () {},
                isMuted: false,
              ),
            ],
          ),
        ),
      ),
    );

    expect(find.text('184m'), findsOneWidget);
    expect(find.text('17'), findsOneWidget);
    expect(find.text('BEST: 420m'), findsOneWidget);
    expect(find.text('x3 PERFECT DUO!'), findsOneWidget);
  });

  testWidgets('GameOverModal renders score, stats, and coaching tip', (WidgetTester tester) async {
    const gameOverData = GameOverData(
      score: 250,
      bestScore: 500,
      isNewBest: false,
      maxCombo: 5,
      perfectCount: 4,
      reason: 'low branch',
      side: 'left',
    );

    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: GameOverModal(
            data: gameOverData,
            onPlayAgain: () {},
            onMainMenu: () {},
          ),
        ),
      ),
    );

    expect(find.text('CRASH!'), findsWidgets);
    expect(find.text('PLAY AGAIN'), findsOneWidget);
    expect(find.text(gameOverData.coachingTip), findsOneWidget);
  });

  testWidgets('MainMenuOverlay renders title, best score, and play button', (WidgetTester tester) async {
    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: Stack(
            children: [
              MainMenuOverlay(
                bestScore: 680,
                onPlay: () {},
                onSkins: () {},
                onTutorial: () {},
                onToggleAudio: () {},
              ),
            ],
          ),
        ),
      ),
    );

    expect(find.text('TWIN PENGUIN'), findsWidgets);
    expect(find.text('RUSH'), findsWidgets);
    expect(find.text('BEST: 680m'), findsOneWidget);
    expect(find.text('PLAY NOW'), findsOneWidget);
    expect(find.text('PENGUIN WARDROBE'), findsOneWidget);
    expect(find.text('HOW TO PLAY'), findsOneWidget);
  });

  testWidgets('LoadingScreen shows the logo, a tip and the progress bar', (WidgetTester tester) async {
    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: LoadingScreen(
            isReady: false,
            progress: 0.5,
            onDismissed: () {},
          ),
        ),
      ),
    );
    await tester.pump(const Duration(milliseconds: 1600)); // past the splash

    expect(find.text('TWIN PENGUIN'), findsWidgets);
    expect(find.text('RUSH'), findsWidgets);
    expect(find.text('50%'), findsWidgets);
    expect(find.textContaining('TIP', findRichText: true), findsOneWidget);
    expect(tester.takeException(), isNull);
  });

  testWidgets('CharacterSelectModal renders showcase, skin cards and side tabs', (WidgetTester tester) async {
    await tester.binding.setSurfaceSize(const Size(914, 411));
    addTearDown(() => tester.binding.setSurfaceSize(null));
    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: CharacterSelectModal(
            initialLeftSkin: 'character_classic',
            initialRightSkin: 'character_scarf',
            onSelectSkin: (side, skinId) {},
            onClose: () {},
            onStartRun: () {},
          ),
        ),
      ),
    );
    await tester.pump(const Duration(milliseconds: 400));

    expect(find.text('WARDROBE'), findsWidgets);
    expect(find.text('LEFT PENGUIN'), findsWidgets);
    expect(find.text('RIGHT PENGUIN'), findsWidgets);
    expect(find.text('EQUIPPED'), findsWidgets);
    expect(find.text('PLAY'), findsWidgets);
    for (final skin in PenguinSkin.availableSkins) {
      expect(find.text(skin.name), findsWidgets);
    }
    expect(tester.takeException(), isNull);
  });

  testWidgets('Wardrobe: tap previews, EQUIP equips, tabs switch penguin, PLAY starts', (WidgetTester tester) async {
    await tester.binding.setSurfaceSize(const Size(800, 360));
    addTearDown(() => tester.binding.setSurfaceSize(null));
    final semantics = tester.ensureSemantics();
    final equips = <String>[];
    var closed = 0;
    var started = 0;
    await tester.pumpWidget(
      MaterialApp(
        home: Scaffold(
          body: CharacterSelectModal(
            initialLeftSkin: 'character_classic',
            initialRightSkin: 'character_scarf',
            onSelectSkin: (side, skinId) => equips.add('${side.name}:$skinId'),
            onClose: () => closed++,
            onStartRun: () => started++,
          ),
        ),
      ),
    );
    await tester.pump(const Duration(milliseconds: 400));
    expect(tester.takeException(), isNull);

    // Tapping a card only previews it.
    await tester.tap(find.bySemanticsLabel('Cool Shades'));
    await tester.pump(const Duration(milliseconds: 300));
    expect(equips, isEmpty);
    expect(find.text('EQUIP'), findsWidgets);

    // EQUIP puts it on the left penguin.
    await tester.tap(find.bySemanticsLabel('EQUIP'));
    await tester.pump(const Duration(milliseconds: 300));
    expect(equips, ['left:character_cool']);
    expect(find.text('EQUIPPED'), findsWidgets);

    // Right tab: tapping the previewed card again equips it there.
    await tester.tap(find.bySemanticsLabel('RIGHT PENGUIN'));
    await tester.pump(const Duration(milliseconds: 300));
    await tester.tap(find.bySemanticsLabel('Glacier Monarch'));
    await tester.pump(const Duration(milliseconds: 300));
    // now the hero title shows the name too; the card is the later match
    await tester.tap(find.bySemanticsLabel('Glacier Monarch').last);
    await tester.pump(const Duration(milliseconds: 300));
    expect(equips, ['left:character_cool', 'right:character_king']);

    // PLAY equips the preview first, then starts the run.
    await tester.tap(find.bySemanticsLabel('Aurora Glow'));
    await tester.pump(const Duration(milliseconds: 300));
    await tester.tap(find.bySemanticsLabel('PLAY'));
    await tester.pump(const Duration(milliseconds: 300));
    expect(equips.last, 'right:character_aurora');
    expect(started, 1);

    await tester.tap(find.bySemanticsLabel('Close wardrobe'));
    await tester.pump(const Duration(milliseconds: 100));
    expect(closed, 1);
    semantics.dispose();
  });
}
