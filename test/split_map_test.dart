import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:twin_penguin_rush/game/bridge/game_bridge.dart';
import 'package:twin_penguin_rush/ui/widgets/split_divider.dart';

void main() {
  test('map button cycles alpine -> forest -> split -> alpine', () {
    String next(String m) => gameMaps[(gameMaps.indexOf(m) + 1) % gameMaps.length];
    expect(next('alpine'), 'forest');
    expect(next('forest'), 'split');
    expect(next('split'), 'alpine');
  });

  testWidgets('split divider draws without taking touches', (tester) async {
    tester.view.physicalSize = const Size(915, 412);
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    var taps = 0;
    await tester.pumpWidget(MaterialApp(
      home: Stack(children: [
        Positioned.fill(child: GestureDetector(onTap: () => taps++, child: const ColoredBox(color: Colors.black))),
        const Positioned.fill(child: SplitDivider()),
      ]),
    ));
    await tester.pump(const Duration(milliseconds: 400));
    expect(find.byIcon(Icons.bolt_rounded), findsOneWidget);
    await tester.tapAt(const Offset(457, 206));
    expect(taps, 1);
    expect(tester.takeException(), isNull);
  });
}
