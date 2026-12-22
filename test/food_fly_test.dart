import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:twin_penguin_rush/game/models/game_models.dart';
import 'package:twin_penguin_rush/ui/hud_overlay.dart';
import 'package:twin_penguin_rush/ui/widgets/food_fly_layer.dart';

void main() {
  test('FoodPickup parses and clamps engine data', () {
    final p = FoodPickup.fromJson({'x': 1.7, 'y': -0.2, 'kind': 'crab', 'tint': 0xffffff, 'gold': false, 'value': 10, 'count': 4});
    expect(p.x, 1.0);
    expect(p.y, 0.0);
    expect(p.kind, 'crab');
    expect(p.value, 10);
    expect(p.count, 4);
  });

  testWidgets('food icons fly into the HUD counter and each lands exactly once', (tester) async {
    tester.view.physicalSize = const Size(915, 412);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);

    final counterKey = GlobalKey();
    final flyKey = GlobalKey<FoodFlyLayerState>();
    var landed = 0;
    var shown = 0;

    await tester.pumpWidget(MaterialApp(
      home: Scaffold(
        body: StatefulBuilder(
          builder: (context, setState) => Stack(
            children: [
              HudOverlay(
                scoreData: const ScoreData(score: 10, best: 20, combo: 1, speedPercent: 0.1, food: 3),
                onPause: () {},
                onToggleAudio: () {},
                isMuted: false,
                foodKey: counterKey,
                displayedFood: shown,
              ),
              Positioned.fill(
                child: FoodFlyLayer(
                  key: flyKey,
                  targetKey: counterKey,
                  onArrive: () => setState(() {
                    landed++;
                    shown++;
                  }),
                ),
              ),
            ],
          ),
        ),
      ),
    ));

    for (var i = 0; i < 3; i++) {
      flyKey.currentState!.launch(FoodPickup(
        x: 0.3 + i * 0.1, y: 0.7, kind: i == 2 ? 'squid' : 'fish', tint: 0x9cc6e6, gold: i == 1, value: 5, count: i + 1,
      ));
    }
    await tester.pump();
    expect(flyKey.currentState!.inFlight, 3);
    expect(find.text('+5'), findsNWidgets(3));

    await tester.pump(const Duration(milliseconds: 400));
    expect(landed, 0, reason: 'nothing lands before the flight ends');

    await tester.pumpAndSettle();
    expect(landed, 3);
    expect(flyKey.currentState!.inFlight, 0);
    expect(find.text('3'), findsOneWidget, reason: 'counter shows every landed food');
    expect(tester.takeException(), isNull);
  });
}
