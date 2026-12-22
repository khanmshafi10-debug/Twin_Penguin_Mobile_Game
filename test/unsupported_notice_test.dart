import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:twin_penguin_rush/ui/unsupported_notice.dart';

void main() {
  for (final size in const [Size(640, 360), Size(800, 360), Size(1024, 768), Size(360, 740)]) {
    testWidgets('no-3D notice explains the fix and fits ${size.width.toInt()}x${size.height.toInt()}', (tester) async {
      await tester.binding.setSurfaceSize(size);
      addTearDown(() => tester.binding.setSurfaceSize(null));
      await tester.pumpWidget(const MaterialApp(home: Scaffold(body: UnsupportedNotice())));
      expect(find.text('UPDATE NEEDED'), findsWidgets);
      expect(find.textContaining('Android System WebView'), findsOneWidget);
      expect(tester.takeException(), isNull);
    });
  }
}
