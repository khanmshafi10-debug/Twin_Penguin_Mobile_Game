// Manual end-to-end check against the real Firebase project (not part of the
// test suite): flutter test tool_checks/live_firebase_check.dart
import 'dart:convert';
import 'dart:io';

import 'package:flutter_test/flutter_test.dart';
import 'package:twin_penguin_rush/services/player_cloud.dart';

void main() {
  test('live: guest sign-in and player record save', () async {
    // Reuse one test guest account between runs (kept outside the project).
    final file = File('${Platform.environment['TEMP']}/tpr_live_check_store.json');
    final store = MemoryCloudStore();
    if (file.existsSync()) {
      (jsonDecode(file.readAsStringSync()) as Map).forEach((k, v) => store.write('$k', '$v'));
    }
    addTearDown(() => file.writeAsStringSync(jsonEncode(store.data)));
    final cloud = PlayerCloud(transport: HttpCloudTransport(), store: store);
    await cloud.start(leftSkin: 'character_cool', rightSkin: 'character_king');
    expect(cloud.uid, isNotNull, reason: 'signed in');
    expect(cloud.pending.isEmpty, isTrue, reason: 'first save went through');
    cloud.recordRun(score: 1234, bestScore: 1234, food: 9, maxCombo: 4, map: 'forest', online: false);
    await cloud.flush();
    expect(cloud.pending.isEmpty, isTrue, reason: 'run saved');
    // ignore: avoid_print
    print('LIVE OK uid=${cloud.uid}');
  }, timeout: const Timeout(Duration(seconds: 60)));
}
