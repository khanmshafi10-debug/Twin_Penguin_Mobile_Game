import 'dart:convert';

import 'package:flutter_test/flutter_test.dart';
import 'package:twin_penguin_rush/services/player_cloud.dart';

/// Stands in for Firebase Auth + Firestore.
class FakeFirebase implements CloudTransport {
  final List<String> calls = [];
  final List<Map<String, dynamic>> commits = [];
  bool offline = false;
  int signUps = 0;
  int refreshStatus = 200;

  @override
  Future<CloudResponse> send(String method, Uri url, {String? body, String? bearer, String contentType = 'application/json'}) async {
    if (offline) throw Exception('no network');
    final path = url.path;
    calls.add(path);
    if (path.endsWith('accounts:signUp')) {
      signUps++;
      return CloudResponse(200, jsonEncode({'idToken': 'id$signUps', 'refreshToken': 'rt$signUps', 'expiresIn': '3600', 'localId': 'user$signUps'}));
    }
    if (path.endsWith('/v1/token')) {
      if (refreshStatus != 200) return CloudResponse(refreshStatus, '{"error":{"message":"USER_NOT_FOUND"}}');
      return CloudResponse(200, jsonEncode({'id_token': 'idR', 'refresh_token': 'rtR', 'expires_in': '3600', 'user_id': 'user1'}));
    }
    if (path.endsWith('documents:commit')) {
      expect(bearer, isNotNull);
      commits.add(jsonDecode(body!) as Map<String, dynamic>);
      return const CloudResponse(200, '{}');
    }
    return const CloudResponse(404, 'not found');
  }
}

Map<String, dynamic> _write(Map<String, dynamic> commit) => (commit['writes'] as List).single as Map<String, dynamic>;
List<String> _transformPaths(Map<String, dynamic> commit) =>
    [for (final t in _write(commit)['updateTransforms'] as List) (t as Map)['fieldPath'] as String];

Map<String, dynamic> _transforms(Map<String, dynamic> commit) => {
      for (final t in _write(commit)['updateTransforms'] as List) (t as Map)['fieldPath'] as String: t as dynamic,
    };

void main() {
  test('first start creates a guest account and its player record', () async {
    final fb = FakeFirebase();
    final store = MemoryCloudStore();
    final cloud = PlayerCloud(apiKey: 'k', projectId: 'p', transport: fb, store: store);
    await cloud.start(leftSkin: 'character_classic', rightSkin: 'character_scarf');

    expect(cloud.uid, 'user1');
    expect(store.read('cloud.uid'), 'user1');
    expect(fb.commits, hasLength(1));
    final w = _write(fb.commits.single);
    expect((w['update'] as Map)['name'], 'projects/p/databases/(default)/documents/players/user1');
    final fields = (w['update'] as Map)['fields'] as Map;
    expect(fields['leftSkin'], {'stringValue': 'character_classic'});
    expect(fields['rightSkin'], {'stringValue': 'character_scarf'});
    expect(_transformPaths(fb.commits.single), containsAll(['lastSeen', 'createdAt', 'sessions']));
    expect(cloud.pending.isEmpty, isTrue);
  });

  test('runs are batched: counters add up, records keep the maximum', () async {
    final fb = FakeFirebase();
    final cloud = PlayerCloud(apiKey: 'k', projectId: 'p', transport: fb, store: MemoryCloudStore(), flushInterval: const Duration(hours: 1));
    await cloud.start(leftSkin: 'a', rightSkin: 'b');
    cloud.recordRun(score: 500, bestScore: 900, food: 7, maxCombo: 3, map: 'alpine', online: false);
    cloud.recordRun(score: 1200, bestScore: 1200, food: 4, maxCombo: 5, map: 'forest', online: true);
    expect(fb.commits, hasLength(1), reason: 'waits for the batch');
    await cloud.flush();

    expect(fb.commits, hasLength(2));
    final transforms = _transforms(fb.commits.last);
    expect(transforms['runs']['increment'], {'integerValue': '2'});
    expect(transforms['totalMeters']['increment'], {'integerValue': '1700'});
    expect(transforms['totalFood']['increment'], {'integerValue': '11'});
    expect(transforms['onlineMatches']['increment'], {'integerValue': '1'});
    expect(transforms['bestScore']['maximum'], {'integerValue': '1200'});
    expect(transforms['bestCombo']['maximum'], {'integerValue': '5'});
    expect(transforms['mapRuns.alpine']['increment'], {'integerValue': '1'});
    expect(transforms['mapRuns.forest']['increment'], {'integerValue': '1'});
    expect(transforms.containsKey('createdAt'), isFalse, reason: 'only on the first save');
    expect(fb.signUps, 1, reason: 'same guest account');
  });

  test('offline: stats wait on the device and go up later', () async {
    final fb = FakeFirebase()..offline = true;
    final store = MemoryCloudStore();
    final cloud = PlayerCloud(apiKey: 'k', projectId: 'p', transport: fb, store: store, flushInterval: const Duration(hours: 1));
    await cloud.start(leftSkin: 'a', rightSkin: 'b');
    cloud.recordRun(score: 300, bestScore: 300, food: 2, maxCombo: 1, map: 'split', online: false);
    await cloud.flush();
    expect(fb.commits, isEmpty);
    expect(store.read('cloud.pending'), contains('"runs":1'));

    // App restarted later with a network.
    fb.offline = false;
    final again = PlayerCloud(apiKey: 'k', projectId: 'p', transport: fb, store: store);
    await again.start(leftSkin: 'a', rightSkin: 'b');
    expect(fb.commits, hasLength(1));
    final transforms = _transforms(fb.commits.single);
    expect(transforms['sessions']['increment'], {'integerValue': '2'});
    expect(transforms['runs']['increment'], {'integerValue': '1'});
    expect(transforms['mapRuns.split']['increment'], {'integerValue': '1'});
  });

  test('a returning player keeps their account via the saved refresh token', () async {
    final fb = FakeFirebase();
    final store = MemoryCloudStore()
      ..write('cloud.uid', 'user1')
      ..write('cloud.refresh', 'rt1');
    final cloud = PlayerCloud(apiKey: 'k', projectId: 'p', transport: fb, store: store);
    await cloud.start(leftSkin: 'a', rightSkin: 'b');
    expect(fb.signUps, 0);
    expect(fb.calls.first, endsWith('/v1/token'));
    expect(cloud.uid, 'user1');
  });

  test('a deleted account is replaced by a new guest account', () async {
    final fb = FakeFirebase()..refreshStatus = 400;
    final store = MemoryCloudStore()
      ..write('cloud.uid', 'gone')
      ..write('cloud.refresh', 'old');
    final cloud = PlayerCloud(apiKey: 'k', projectId: 'p', transport: fb, store: store);
    await cloud.start(leftSkin: 'a', rightSkin: 'b');
    expect(fb.signUps, 1);
    expect(cloud.uid, 'user1');
    expect(_transformPaths(fb.commits.single), contains('createdAt'));
  });

  test('disabled when Firebase is not configured', () async {
    final fb = FakeFirebase();
    final cloud = PlayerCloud(apiKey: '', projectId: '', transport: fb, store: MemoryCloudStore());
    await cloud.start(leftSkin: 'a', rightSkin: 'b');
    cloud.recordRun(score: 1, bestScore: 1, food: 0, maxCombo: 0, map: 'alpine', online: false);
    await cloud.flush();
    expect(fb.calls, isEmpty);
  });
}
