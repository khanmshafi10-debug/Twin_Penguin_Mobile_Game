import 'package:flutter/material.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:twin_penguin_rush/ui/loading_screen.dart';

void main() {
  testWidgets('loading screen leaves once the engine becomes ready', (tester) async {
    var dismissed = false;
    Widget app(bool ready) => MaterialApp(
          home: LoadingScreen(isReady: ready, progress: 1, onDismissed: () => dismissed = true),
        );
    await tester.pumpWidget(app(false));
    await tester.pump(const Duration(seconds: 1));
    expect(dismissed, isFalse);
    await tester.pumpWidget(app(true));
    for (var i = 0; i < 25; i++) {
      await tester.pump(const Duration(milliseconds: 100));
    }
    expect(dismissed, isTrue);
  });

  testWidgets('loading screen built when already ready still leaves (the stuck-at-100% bug)', (tester) async {
    var dismissed = false;
    await tester.pumpWidget(MaterialApp(
      home: LoadingScreen(isReady: true, progress: 1, onDismissed: () => dismissed = true),
    ));
    for (var i = 0; i < 25; i++) {
      await tester.pump(const Duration(milliseconds: 100));
    }
    expect(dismissed, isTrue);
  });
}
