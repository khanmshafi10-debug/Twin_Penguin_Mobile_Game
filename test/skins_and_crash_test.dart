import 'dart:io';

import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:twin_penguin_rush/game/models/game_models.dart';
import 'package:twin_penguin_rush/ui/game_over_modal.dart';
import 'package:twin_penguin_rush/ui/widgets/crashed_penguin.dart';

void main() {
  test('snowman skin is removed and every remaining skin has a render image', () {
    final ids = PenguinSkin.availableSkins.map((s) => s.id).toList();
    expect(ids, isNot(contains('character_olaf')));
    expect(ids.length, 6);
    expect(ids, contains('character_aurora'));
    for (var i = 0; i < 36; i++) {
      final f = 'assets/game/images/skins/character_aurora_${i.toString().padLeft(2, '0')}.png';
      expect(File(f).existsSync(), isTrue, reason: 'missing turntable frame $f');
    }
    for (final id in ids) {
      expect(File(CrashedPenguin.imageFor(id)).existsSync(), isTrue, reason: 'missing render for $id');
    }
  });

  for (final size in [const Size(640, 360), const Size(915, 412), const Size(1280, 800)]) {
    testWidgets('Game Over card shows the crashed penguin without overflow at ${size.width}x${size.height}',
        (tester) async {
      tester.view.physicalSize = size;
      tester.view.devicePixelRatio = 1;
      addTearDown(tester.view.reset);

      await tester.pumpWidget(MaterialApp(
        home: Scaffold(
          body: GameOverModal(
            data: const GameOverData(
              score: 416,
              bestScore: 1897,
              isNewBest: false,
              maxCombo: 6,
              perfectCount: 5,
              reason: 'Your right penguin tripped on an icy log.',
              side: 'right',
              foodCount: 23,
            ),
            crashedSkinId: 'character_scarf',
            onPlayAgain: () {},
            onMainMenu: () {},
            onShop: () {},
          ),
        ),
      ));
      // Run the drop/bounce animation through to the dizzy-stars phase.
      await tester.pump(const Duration(milliseconds: 600));
      await tester.pump(const Duration(milliseconds: 600));

      final penguin = tester.widget<CrashedPenguin>(find.byType(CrashedPenguin));
      expect(penguin.skinId, 'character_scarf');
      expect(find.text('CRASH!'), findsWidgets);
      expect(find.text('FOOD EATEN'), findsOneWidget);
      expect(find.text('23'), findsOneWidget);
      expect(find.byIcon(Icons.star_rounded), findsNWidgets(3));
      expect(tester.takeException(), isNull);
    });
  }

  test('forest asset pack is present for the forest map', () {
    for (final n in ['forest_oak', 'forest_fir', 'forest_birch', 'forest_bush', 'forest_fern', 'forest_grass', 'forest_mushroom', 'forest_glowshroom', 'forest_rock', 'forest_log', 'forest_stump', 'forest_flowers', 'jungle_palm', 'jungle_tree', 'jungle_banana', 'jungle_monstera', 'jungle_bamboo']) {
      final f = File('assets/game/models/forest/$n.glb');
      expect(f.existsSync(), isTrue, reason: 'missing ${f.path}');
      expect(f.lengthSync(), greaterThan(1000));
    }
  });
}
