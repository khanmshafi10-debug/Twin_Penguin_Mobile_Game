import 'package:flutter_test/flutter_test.dart';
import 'package:twin_penguin_rush/game/bridge/game_bridge.dart';

void main() {
  test('engine URL carries the screen refresh rate', () {
    expect(engineUrl('http://127.0.0.1:47821/index.html', 90.0), 'http://127.0.0.1:47821/index.html?hz=90');
    expect(engineUrl('http://127.0.0.1:47821/index.html', 119.88), 'http://127.0.0.1:47821/index.html?hz=120');
  });

  test('no or bogus refresh rate leaves the URL alone', () {
    expect(engineUrl('http://x/index.html', null), 'http://x/index.html');
    expect(engineUrl('http://x/index.html', double.nan), 'http://x/index.html');
    expect(engineUrl('http://x/index.html', 0), 'http://x/index.html');
  });

  test('profiling switch is off unless a test build turns it on', () {
    expect(kWebViewDebug, isFalse);
  });
}
