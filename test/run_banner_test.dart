import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:twin_penguin_rush/ui/widgets/run_banner.dart';

void main() {
  Future<void> pump(WidgetTester tester, RunBannerData? data, Size size) async {
    tester.view.physicalSize = size;
    tester.view.devicePixelRatio = 1;
    addTearDown(tester.view.reset);
    await tester.pumpWidget(MaterialApp(home: Scaffold(body: RunBanner(data: data))));
    await tester.pumpAndSettle();
  }

  testWidgets('swim banner shows on a phone in landscape and portrait', (tester) async {
    for (final size in const [Size(915, 412), Size(360, 740)]) {
      await pump(tester, RunBannerData.section(1, 'river'), size);
      expect(find.text('SWIM!'), findsWidgets);
      expect(tester.takeException(), isNull);
    }
  });

  testWidgets('rope swing and world banners fit', (tester) async {
    await pump(tester, RunBannerData.section(2, 'rope'), const Size(800, 360));
    expect(find.text('ROPE SWING!'), findsWidgets);
    await pump(tester, RunBannerData.world(3, 'Golden Hour Woods!', ''), const Size(800, 360));
    expect(find.text('GOLDEN HOUR WOODS!'), findsWidgets);
    expect(tester.takeException(), isNull);
  });

  testWidgets('no banner when there is nothing to say', (tester) async {
    await pump(tester, null, const Size(800, 360));
    expect(find.byType(Text), findsNothing);
  });
}
