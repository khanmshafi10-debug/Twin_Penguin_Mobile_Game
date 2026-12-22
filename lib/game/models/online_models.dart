import 'game_models.dart';

/// Where the player is in an online room.
enum OnlinePhase {
  /// Not in a room.
  idle,

  /// Talking to the room server.
  connecting,

  /// Host: room made, waiting for the friend to join.
  waiting,

  /// Both players are in the room (host can start).
  ready,

  /// A race is running (or just ended) for both players.
  racing,
}

/// Snapshot of the online room, rebuilt from the engine's `mp` events.
class OnlineState {
  final OnlinePhase phase;

  /// 'host' (makes the room, cyan / left penguin), 'guest' (joins, orange /
  /// right penguin) or '' when not in a room.
  final String role;
  final String code;
  final bool peer;
  final int? pingMs;

  /// Problem to show in the room screen (bad code, server unreachable…).
  final String? error;

  /// One-off message for a toast ("Your friend joined!").
  final String? notice;

  /// Connecting is taking a while: a sleeping free server is waking up.
  final bool waking;

  const OnlineState({
    this.phase = OnlinePhase.idle,
    this.role = '',
    this.code = '',
    this.peer = false,
    this.pingMs,
    this.error,
    this.notice,
    this.waking = false,
  });

  bool get isHost => role == 'host';

  /// In a room with a code (waiting, ready or racing).
  bool get inRoom => phase == OnlinePhase.waiting || phase == OnlinePhase.ready || phase == OnlinePhase.racing;

  /// The penguin this phone controls.
  GameSide get side => role == 'guest' ? GameSide.right : GameSide.left;

  OnlineState copyWith({
    OnlinePhase? phase,
    String? role,
    String? code,
    bool? peer,
    int? pingMs,
    String? error,
    String? notice,
    bool? waking,
    bool clearError = false,
    bool clearNotice = false,
  }) {
    return OnlineState(
      phase: phase ?? this.phase,
      role: role ?? this.role,
      code: code ?? this.code,
      peer: peer ?? this.peer,
      pingMs: pingMs ?? this.pingMs,
      error: clearError ? null : (error ?? this.error),
      notice: clearNotice ? null : (notice ?? this.notice),
      waking: waking ?? this.waking,
    );
  }

  /// The state after one engine event ({ev: ..., ...}).
  OnlineState apply(Map<String, dynamic> e) {
    final msg = e['msg'] is String ? e['msg'] as String : null;
    switch (e['ev']) {
      case 'connecting':
        return copyWith(phase: OnlinePhase.connecting, waking: false, clearError: true, clearNotice: true);
      case 'slow':
        return phase == OnlinePhase.connecting ? copyWith(waking: true) : this;
      case 'created':
        return OnlineState(phase: OnlinePhase.waiting, role: 'host', code: '${e['code'] ?? ''}', pingMs: pingMs);
      case 'joined':
        return OnlineState(phase: OnlinePhase.ready, role: 'guest', code: '${e['code'] ?? ''}', peer: true, pingMs: pingMs);
      case 'peerJoined':
        return copyWith(phase: OnlinePhase.ready, peer: true, notice: 'Your friend joined!', clearError: true);
      case 'peerLeft':
        if (e['host'] == true) return const OnlineState(notice: 'The host closed the room.');
        return copyWith(phase: OnlinePhase.waiting, peer: false, notice: 'Your friend left the room.');
      case 'error':
        return inRoom ? copyWith(error: msg ?? 'Something went wrong.') : OnlineState(error: msg ?? 'Something went wrong.');
      case 'closed':
        return OnlineState(error: msg ?? 'Connection to the game server was lost.');
      case 'started':
        return copyWith(phase: OnlinePhase.racing, clearError: true);
      case 'ping':
        final ms = e['ms'];
        return ms is num ? copyWith(pingMs: ms.round()) : this;
      case 'rematchRequest':
        return copyWith(notice: 'Your friend wants a rematch!');
      case 'left':
        return const OnlineState();
    }
    return this;
  }

  /// Back in the room after a race (game over → room screen).
  OnlineState backToRoom() => phase == OnlinePhase.racing
      ? copyWith(phase: peer ? OnlinePhase.ready : OnlinePhase.waiting)
      : this;
}

/// Room server address. Override at build time with
/// `--dart-define=TPR_RELAY_URL=wss://your-server` (see server/README.md);
/// players can also change it on the room screen.
const defaultRelayUrl = String.fromEnvironment('TPR_RELAY_URL', defaultValue: 'wss://khanmshafi-twin-penguin-relay.hf.space/relay');

/// The plain web address of a room server (wss://x → https://x), used to wake
/// a sleeping free server. Null for local test addresses.
Uri? relayWakeUri(String relayUrl) {
  final uri = Uri.tryParse(relayUrl.replaceFirst(RegExp('^ws'), 'http'));
  if (uri == null || uri.host.isEmpty || uri.host == '127.0.0.1' || uri.host == 'localhost') return null;
  return Uri(scheme: uri.scheme, host: uri.host, port: uri.hasPort ? uri.port : null, path: '/');
}
