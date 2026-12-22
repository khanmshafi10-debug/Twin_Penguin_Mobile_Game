import 'dart:async';
import 'dart:convert';
import 'dart:io';

import 'package:flutter/foundation.dart';
import 'package:shared_preferences/shared_preferences.dart';

import 'firebase_config.dart';

/// Saves each player's game data to Firebase (free Spark plan) without the
/// heavy native SDKs: a guest (anonymous) Firebase Auth account per install,
/// and one Firestore document per player at `players/{uid}`.
///
/// Stats are added up locally and sent in batches (at app start, at most
/// about once a minute while playing, and when the app goes to the
/// background), which keeps the app light and well inside the free quota.
/// Nothing here ever blocks or breaks the game: without a network the stats
/// simply wait (saved on the device) and go up next time.
class PlayerCloud {
  PlayerCloud({
    String? apiKey,
    String? projectId,
    CloudTransport? transport,
    CloudStore? store,
    this.flushInterval = const Duration(seconds: 60),
  })  : _apiKey = apiKey ?? FirebaseConfig.apiKey,
        _projectId = projectId ?? FirebaseConfig.projectId,
        _transport = transport ?? HttpCloudTransport(),
        _realNetwork = transport == null,
        _storeOverride = store;

  final String _apiKey;
  final String _projectId;
  final CloudTransport _transport;
  final CloudStore? _storeOverride;
  final bool _realNetwork;
  final Duration flushInterval;

  CloudStore? _store;
  String? _uid;
  String? _idToken;
  DateTime _tokenExpiry = DateTime.fromMillisecondsSinceEpoch(0);
  String? _refreshToken;
  PendingStats _pending = PendingStats();
  Map<String, String> _device = const {};
  bool _started = false;
  bool _flushing = false;
  bool _flushAgain = false;
  Timer? _flushTimer;

  bool get enabled => _apiKey.isNotEmpty && _projectId.isNotEmpty && !(_realNetwork && _underTest);

  // Widget tests build the whole game screen: never talk to Firebase there.
  static final bool _underTest = !kIsWeb && Platform.environment.containsKey('FLUTTER_TEST');

  /// The player's Firebase user id once signed in.
  String? get uid => _uid;

  /// Stats waiting to be sent (exposed for tests).
  PendingStats get pending => _pending;

  static const _kUid = 'cloud.uid';
  static const _kRefresh = 'cloud.refresh';
  static const _kPending = 'cloud.pending';

  /// Sign in (restoring the saved guest account) and record this app open.
  Future<void> start({required String leftSkin, required String rightSkin}) async {
    if (!enabled || _started) return;
    _started = true;
    try {
      _store = _storeOverride ?? await SharedPrefsCloudStore.open();
      _uid = _store!.read(_kUid);
      _refreshToken = _store!.read(_kRefresh);
      final saved = _store!.read(_kPending);
      if (saved != null) _pending = PendingStats.fromJson(jsonDecode(saved) as Map<String, dynamic>);
    } catch (e) {
      debugPrint('[cloud] storage unavailable: $e');
      _store = MemoryCloudStore();
    }
    _pending
      ..sessions += 1
      ..leftSkin = leftSkin
      ..rightSkin = rightSkin;
    _savePending();
    _device = await deviceInfo();
    await flush();
  }

  void setSkins(String leftSkin, String rightSkin) {
    if (!enabled) return;
    _pending
      ..leftSkin = leftSkin
      ..rightSkin = rightSkin;
    _savePending();
    _scheduleFlush();
  }

  /// One finished run (solo or online).
  void recordRun({
    required int score,
    required int bestScore,
    required int food,
    required int maxCombo,
    required String map,
    required bool online,
  }) {
    if (!enabled) return;
    _pending.addRun(score: score, bestScore: bestScore, food: food, maxCombo: maxCombo, map: map, online: online);
    _savePending();
    _scheduleFlush();
  }

  /// Send everything now (e.g. the app is going to the background).
  Future<void> flush() async {
    if (!enabled || !_started) return;
    _flushTimer?.cancel();
    _flushTimer = null;
    if (_flushing) {
      _flushAgain = true;
      return;
    }
    _flushing = true;
    try {
      if (!_pending.isEmpty) {
        await _ensureSignedIn();
        final sending = _pending;
        _pending = PendingStats();
        try {
          await _commit(sending);
        } catch (e) {
          _pending = sending.mergedWith(_pending); // keep it for next time
          rethrow;
        } finally {
          _savePending();
        }
      }
    } catch (e) {
      debugPrint('[cloud] sync postponed: $e');
    } finally {
      _flushing = false;
    }
    if (_flushAgain) {
      _flushAgain = false;
      unawaited(flush());
    }
  }

  void dispose() {
    _flushTimer?.cancel();
  }

  void _scheduleFlush() {
    if (!_started) return;
    _flushTimer ??= Timer(flushInterval, () {
      _flushTimer = null;
      unawaited(flush());
    });
  }

  void _savePending() {
    try {
      _store?.write(_kPending, jsonEncode(_pending.toJson()));
    } catch (_) {}
  }

  Future<void> _ensureSignedIn() async {
    if (_idToken != null && DateTime.now().isBefore(_tokenExpiry)) return;
    if (_refreshToken != null && _uid != null) {
      final r = await _transport.send(
        'POST',
        Uri.parse('https://securetoken.googleapis.com/v1/token?key=$_apiKey'),
        body: 'grant_type=refresh_token&refresh_token=${Uri.encodeQueryComponent(_refreshToken!)}',
        contentType: 'application/x-www-form-urlencoded',
      );
      if (r.status == 200) {
        final j = jsonDecode(r.body) as Map<String, dynamic>;
        _setToken(j['id_token'] as String, j['refresh_token'] as String, j['expires_in'], j['user_id'] as String);
        return;
      }
      // Account removed in the console, or the token was revoked: start a new guest.
      if (r.status != 400 && r.status != 401 && r.status != 403) throw CloudException('refresh ${r.status}');
    }
    final r = await _transport.send(
      'POST',
      Uri.parse('https://identitytoolkit.googleapis.com/v1/accounts:signUp?key=$_apiKey'),
      body: jsonEncode({'returnSecureToken': true}),
    );
    if (r.status != 200) throw CloudException('sign-up ${r.status}: ${_short(r.body)}');
    final j = jsonDecode(r.body) as Map<String, dynamic>;
    _setToken(j['idToken'] as String, j['refreshToken'] as String, j['expiresIn'], j['localId'] as String);
    _pending.isNew = true;
  }

  void _setToken(String idToken, String refresh, Object? expiresIn, String uid) {
    final secs = int.tryParse('$expiresIn') ?? 3600;
    _idToken = idToken;
    _refreshToken = refresh;
    _tokenExpiry = DateTime.now().add(Duration(seconds: secs - 120));
    _uid = uid;
    _store?.write(_kUid, uid);
    _store?.write(_kRefresh, refresh);
  }

  Future<void> _commit(PendingStats s) async {
    final body = buildCommit(projectId: _projectId, uid: _uid!, stats: s, device: _device);
    final r = await _transport.send(
      'POST',
      Uri.parse('https://firestore.googleapis.com/v1/projects/$_projectId/databases/(default)/documents:commit'),
      body: jsonEncode(body),
      bearer: _idToken,
    );
    if (r.status == 401) _idToken = null;
    if (r.status != 200) throw CloudException('save ${r.status}: ${_short(r.body)}');
  }

  /// The Firestore `commit` request for one batch of stats: plain fields are
  /// set, counters are increased, records keep the maximum.
  @visibleForTesting
  static Map<String, dynamic> buildCommit({
    required String projectId,
    required String uid,
    required PendingStats stats,
    Map<String, String> device = const {},
  }) {
    final fields = <String, dynamic>{
      'appVersion': {'stringValue': kAppVersion},
      'locale': {'stringValue': _clip(_locale())},
      for (final e in device.entries)
        if ((e.key == 'android' || e.key == 'device') && e.value.isNotEmpty) e.key: {'stringValue': _clip(e.value)},
    };
    if (stats.leftSkin != null) fields['leftSkin'] = {'stringValue': _clip(stats.leftSkin!)};
    if (stats.rightSkin != null) fields['rightSkin'] = {'stringValue': _clip(stats.rightSkin!)};
    if (stats.lastMap != null) fields['lastMap'] = {'stringValue': _clip(stats.lastMap!)};

    Map<String, dynamic> inc(String path, int by) => {
          'fieldPath': path,
          'increment': {'integerValue': '$by'},
        };
    Map<String, dynamic> max(String path, int v) => {
          'fieldPath': path,
          'maximum': {'integerValue': '$v'},
        };
    final transforms = <Map<String, dynamic>>[
      {'fieldPath': 'lastSeen', 'setToServerValue': 'REQUEST_TIME'},
      if (stats.isNew) {'fieldPath': 'createdAt', 'setToServerValue': 'REQUEST_TIME'},
      if (stats.sessions > 0) inc('sessions', stats.sessions),
      if (stats.runs > 0) inc('runs', stats.runs),
      if (stats.meters > 0) inc('totalMeters', stats.meters),
      if (stats.food > 0) inc('totalFood', stats.food),
      if (stats.onlineMatches > 0) inc('onlineMatches', stats.onlineMatches),
      if (stats.bestScore > 0) max('bestScore', stats.bestScore),
      if (stats.bestCombo > 0) max('bestCombo', stats.bestCombo),
      for (final e in stats.mapRuns.entries)
        if (e.value > 0 && _safeKey(e.key)) inc('mapRuns.${e.key}', e.value),
    ];
    return {
      'writes': [
        {
          'update': {
            'name': 'projects/$projectId/databases/(default)/documents/players/$uid',
            'fields': fields,
          },
          'updateMask': {'fieldPaths': fields.keys.toList()},
          'updateTransforms': transforms,
        }
      ],
    };
  }

  static bool _safeKey(String k) => RegExp(r'^[a-z][a-z0-9_]{0,23}$').hasMatch(k);
  static String _clip(String s) => s.length > 60 ? s.substring(0, 60) : s;
  static String _short(String s) => s.length > 200 ? '${s.substring(0, 200)}...' : s;

  /// Phone model and Android version, e.g. {device: "realme RMX3939",
  /// android: "Android 14 (SDK 34)"}. Read once per app start.
  static Future<Map<String, String>> deviceInfo() async {
    try {
      if (!kIsWeb && Platform.isAndroid) {
        Future<String> prop(String name) async {
          final r = await Process.run('getprop', [name]).timeout(const Duration(seconds: 2));
          return '${r.stdout}'.trim();
        }
        final maker = await prop('ro.product.manufacturer');
        final model = await prop('ro.product.model');
        final release = await prop('ro.build.version.release');
        final sdk = await prop('ro.build.version.sdk');
        return {
          'device': [maker, model].where((s) => s.isNotEmpty).join(' '),
          'android': release.isEmpty ? '' : 'Android $release${sdk.isEmpty ? '' : ' (SDK $sdk)'}',
        };
      }
      return {'device': Platform.operatingSystem, 'android': Platform.operatingSystemVersion};
    } catch (_) {
      return const {};
    }
  }

  static String _locale() {
    try {
      return Platform.localeName;
    } catch (_) {
      return 'unknown';
    }
  }
}

/// Stats collected since the last successful save.
class PendingStats {
  int sessions = 0;
  int runs = 0;
  int meters = 0;
  int food = 0;
  int onlineMatches = 0;
  int bestScore = 0;
  int bestCombo = 0;
  Map<String, int> mapRuns = {};
  String? lastMap;
  String? leftSkin;
  String? rightSkin;
  bool isNew = false;

  PendingStats();

  bool get isEmpty =>
      sessions == 0 && runs == 0 && leftSkin == null && rightSkin == null && !isNew && bestScore == 0;

  void addRun({
    required int score,
    required int bestScore,
    required int food,
    required int maxCombo,
    required String map,
    required bool online,
  }) {
    runs += 1;
    meters += score < 0 ? 0 : score;
    this.food += food < 0 ? 0 : food;
    if (online) onlineMatches += 1;
    if (bestScore > this.bestScore) this.bestScore = bestScore;
    if (score > this.bestScore) this.bestScore = score;
    if (maxCombo > bestCombo) bestCombo = maxCombo;
    mapRuns[map] = (mapRuns[map] ?? 0) + 1;
    lastMap = map;
  }

  /// Older unsent stats ([this]) combined with newer ones ([newer]).
  PendingStats mergedWith(PendingStats newer) {
    final m = PendingStats()
      ..sessions = sessions + newer.sessions
      ..runs = runs + newer.runs
      ..meters = meters + newer.meters
      ..food = food + newer.food
      ..onlineMatches = onlineMatches + newer.onlineMatches
      ..bestScore = bestScore > newer.bestScore ? bestScore : newer.bestScore
      ..bestCombo = bestCombo > newer.bestCombo ? bestCombo : newer.bestCombo
      ..mapRuns = {...mapRuns}
      ..lastMap = newer.lastMap ?? lastMap
      ..leftSkin = newer.leftSkin ?? leftSkin
      ..rightSkin = newer.rightSkin ?? rightSkin
      ..isNew = isNew || newer.isNew;
    newer.mapRuns.forEach((k, v) => m.mapRuns[k] = (m.mapRuns[k] ?? 0) + v);
    return m;
  }

  Map<String, dynamic> toJson() => {
        'sessions': sessions,
        'runs': runs,
        'meters': meters,
        'food': food,
        'online': onlineMatches,
        'best': bestScore,
        'combo': bestCombo,
        'maps': mapRuns,
        'lastMap': lastMap,
        'left': leftSkin,
        'right': rightSkin,
        'isNew': isNew,
      };

  factory PendingStats.fromJson(Map<String, dynamic> j) {
    int n(String k) => (j[k] as num?)?.toInt() ?? 0;
    return PendingStats()
      ..sessions = n('sessions')
      ..runs = n('runs')
      ..meters = n('meters')
      ..food = n('food')
      ..onlineMatches = n('online')
      ..bestScore = n('best')
      ..bestCombo = n('combo')
      ..mapRuns = {
        for (final e in ((j['maps'] as Map?) ?? const {}).entries) '${e.key}': (e.value as num?)?.toInt() ?? 0,
      }
      ..lastMap = j['lastMap'] as String?
      ..leftSkin = j['left'] as String?
      ..rightSkin = j['right'] as String?
      ..isNew = j['isNew'] as bool? ?? false;
  }
}

class CloudException implements Exception {
  final String message;
  CloudException(this.message);
  @override
  String toString() => 'CloudException: $message';
}

class CloudResponse {
  final int status;
  final String body;
  const CloudResponse(this.status, this.body);
}

abstract class CloudTransport {
  Future<CloudResponse> send(String method, Uri url, {String? body, String? bearer, String contentType});
}

class HttpCloudTransport implements CloudTransport {
  final HttpClient _client = HttpClient()..connectionTimeout = const Duration(seconds: 10);

  @override
  Future<CloudResponse> send(
    String method,
    Uri url, {
    String? body,
    String? bearer,
    String contentType = 'application/json',
  }) async {
    final req = await _client.openUrl(method, url).timeout(const Duration(seconds: 12));
    req.headers.set(HttpHeaders.contentTypeHeader, contentType);
    if (bearer != null) req.headers.set(HttpHeaders.authorizationHeader, 'Bearer $bearer');
    req.headers.set('X-Android-Package', FirebaseConfig.androidPackage);
    if (FirebaseConfig.androidCertSha1.isNotEmpty) req.headers.set('X-Android-Cert', FirebaseConfig.androidCertSha1);
    if (body != null) req.add(utf8.encode(body));
    final res = await req.close().timeout(const Duration(seconds: 15));
    final text = await res.transform(utf8.decoder).join().timeout(const Duration(seconds: 15));
    return CloudResponse(res.statusCode, text);
  }
}

abstract class CloudStore {
  String? read(String key);
  void write(String key, String value);
}

class MemoryCloudStore implements CloudStore {
  final Map<String, String> data = {};
  @override
  String? read(String key) => data[key];
  @override
  void write(String key, String value) => data[key] = value;
}

class SharedPrefsCloudStore implements CloudStore {
  final SharedPreferences _prefs;
  SharedPrefsCloudStore._(this._prefs);
  static Future<SharedPrefsCloudStore> open() async => SharedPrefsCloudStore._(await SharedPreferences.getInstance());
  @override
  String? read(String key) => _prefs.getString(key);
  @override
  void write(String key, String value) => unawaited(_prefs.setString(key, value));
}
