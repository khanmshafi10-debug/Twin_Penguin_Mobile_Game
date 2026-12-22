import 'dart:async';
import 'dart:io';
import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'package:webview_flutter/webview_flutter.dart';

import 'game/bridge/game_bridge.dart';
import 'game/models/game_models.dart';
import 'game/models/online_models.dart';
import 'services/player_cloud.dart';
import 'ui/character_select_modal.dart';
import 'ui/game_over_modal.dart';
import 'ui/hud_overlay.dart';
import 'ui/loading_screen.dart';
import 'ui/main_menu_overlay.dart';
import 'ui/online_room_sheet.dart';
import 'ui/theme/game_theme.dart';
import 'ui/theme/premium_ui.dart';
import 'ui/touch_controls.dart';
import 'ui/unsupported_notice.dart';
import 'ui/widgets/food_fly_layer.dart';
import 'ui/widgets/run_banner.dart';
import 'ui/widgets/split_divider.dart';

void main() async {
  WidgetsFlutterBinding.ensureInitialized();

  // Hardware landscape lock for arcade runner feel
  await SystemChrome.setPreferredOrientations([
    DeviceOrientation.landscapeLeft,
    DeviceOrientation.landscapeRight,
  ]);

  // Fullscreen immersive gaming mode
  await SystemChrome.setEnabledSystemUIMode(SystemUiMode.immersiveSticky);

  runApp(const TwinPenguinRushApp());
}

class TwinPenguinRushApp extends StatelessWidget {
  const TwinPenguinRushApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      title: 'Twin Penguin Rush',
      debugShowCheckedModeBanner: false,
      theme: ThemeData(
        brightness: Brightness.dark,
        scaffoldBackgroundColor: const Color(0xFF0B2135),
        fontFamily: 'Nunito',
      ),
      home: const GameScreen(),
    );
  }
}

class GameScreen extends StatefulWidget {
  const GameScreen({super.key});

  @override
  State<GameScreen> createState() => _GameScreenState();
}

class _GameScreenState extends State<GameScreen> with WidgetsBindingObserver {
  late final GameBridge _bridge;
  // Player data saved to Firebase (guest account + stats), off the game's path.
  final PlayerCloud _cloud = PlayerCloud();
  bool _isEngineReady = false;
  bool _loadingDismissed = false;
  bool _engineUnsupported = false;
  bool _showCharSelect = false;
  bool _isMuted = false;
  bool _appInBackground = false;
  String _mapId = 'alpine';
  bool _mapSwitching = false;

  // Food counter: icons fly from the pickup to the counter, which only ticks
  // up as each one lands (capped at the engine's real count).
  final GlobalKey _foodCounterKey = GlobalKey();
  final GlobalKey<FoodFlyLayerState> _flyKey = GlobalKey<FoodFlyLayerState>();
  int _shownFood = 0;
  double? _loadProgress;
  Timer? _readyFallback;
  Timer? _loadedFallback;

  // "SWIM!" / "ROPE SWING!" / new-world banner shown under the HUD.
  RunBannerData? _banner;
  Timer? _bannerTimer;
  int _bannerSeq = 0;

  // Online room ("play with a friend").
  OnlineState _online = const OnlineState();
  bool _showOnline = false;
  String _relayUrl = defaultRelayUrl;

  EngineState _state = EngineState.mainMenu;
  ScoreData _scoreData = const ScoreData(score: 0, best: 0, combo: 0, speedPercent: 0.0);
  GameOverData? _gameOverData;

  // Must match the engine's defaults until it reports the restored skins.
  String _leftSkinId = 'character_classic';
  String _rightSkinId = 'character_scarf';

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    WidgetsBinding.instance.addPostFrameCallback((_) {
      unawaited(_cloud.start(leftSkin: _leftSkinId, rightSkin: _rightSkinId));
    });
    // Never leave the player on the loading screen if the engine fails to
    // report ready (its own asset loading gives up after 60 s).
    _readyFallback = Timer(const Duration(seconds: 75), () {
      if (mounted && !_isEngineReady) setState(() => _isEngineReady = true);
    });
    _bridge = GameBridge(
      onSkinsRestored: (left, right) {
        if (!mounted) return;
        bool known(String id) => PenguinSkin.availableSkins.any((s) => s.id == id);
        final l = known(left) ? left : 'character_classic';
        final r = known(right) ? right : 'character_scarf';
        // A removed skin (the snowman) may still be saved: switch it for real.
        if (l != left) _bridge.applySkin('left', l);
        if (r != right) _bridge.applySkin('right', r);
        setState(() {
          _leftSkinId = l;
          _rightSkinId = r;
        });
        _cloud.setSkins(l, r);
      },
      onLoadProgress: (progress) {
        if (!mounted) return;
        setState(() => _loadProgress = progress);
        // Safety net: everything is loaded, so never keep the loading screen
        // up for long even if the engine's "ready" message gets lost.
        if (progress >= 1 && !_isEngineReady && _loadedFallback == null) {
          _loadedFallback = Timer(const Duration(seconds: 12), () {
            if (mounted && !_isEngineReady) setState(() => _isEngineReady = true);
          });
        }
      },
      onMutedChanged: (muted) {
        if (mounted) setState(() => _isMuted = muted);
      },
      onMapChanged: (map) {
        if (mounted) setState(() => _mapId = gameMaps.contains(map) ? map : 'alpine');
      },
      onSection: (kind) => _showBanner(RunBannerData.section(++_bannerSeq, kind)),
      onWorldChanged: (banner, emoji) => _showBanner(RunBannerData.world(++_bannerSeq, banner, emoji)),
      onOnline: _onOnlineEvent,
      onUnsupported: () {
        if (mounted && !_engineUnsupported) setState(() => _engineUnsupported = true);
      },
      onFoodCollected: (pickup) {
        if (!mounted) return;
        final layer = _flyKey.currentState;
        if (layer != null && _state == EngineState.playing) {
          layer.launch(pickup);
        } else {
          setState(() => _shownFood = pickup.count);
        }
      },
      onEngineReady: () {
        if (mounted) {
          setState(() {
            _isEngineReady = true;
          });
        }
      },
      onStateChange: (state) {
        if (mounted) {
          setState(() {
            _state = state;
            if (state == EngineState.charSelect) {
              _showCharSelect = true;
            } else if (state == EngineState.playing || state == EngineState.countdown) {
              _showCharSelect = false;
              _gameOverData = null;
            }
          });
          // A countdown that finished while the app was in the background
          // must not leave the penguins running unattended.
          if (state == EngineState.playing && _appInBackground) _pauseGame();
        }
      },
      onScoreUpdate: (scoreData) {
        if (mounted) {
          setState(() {
            _scoreData = scoreData;
            // Keep the shown count honest: never above the real count, and
            // never further behind it than the icons still in the air.
            final inFlight = _flyKey.currentState?.inFlight ?? 0;
            if (scoreData.food < _shownFood) {
              _shownFood = scoreData.food;
            } else if (scoreData.food - _shownFood > inFlight) {
              _shownFood = scoreData.food - inFlight;
            }
          });
        }
      },
      onGameOver: (gameOverData) {
        _cloud.recordRun(
          score: gameOverData.score,
          bestScore: gameOverData.bestScore,
          food: gameOverData.foodCount,
          maxCombo: gameOverData.maxCombo,
          map: _mapId,
          online: _isOnline,
        );
        if (mounted) {
          setState(() {
            _state = EngineState.gameOver;
            _gameOverData = gameOverData;
            _shownFood = gameOverData.foodCount;
          });
        }
      },
    );
  }

  void _dispatchAction(GameSide side, GameAction action) {
    _bridge.dispatchAction(side, action);
  }

  void _onFoodArrive() {
    if (!mounted) return;
    setState(() => _shownFood = (_shownFood + 1).clamp(0, _scoreData.food).toInt());
  }

  void _startGame({bool isTutorial = false}) {
    setState(() {
      _state = EngineState.countdown;
      _showCharSelect = false;
      _gameOverData = null;
      _shownFood = 0;
    });
    _bridge.startGame(isTutorial: isTutorial);
  }

  void _restartGame() {
    setState(() {
      _state = EngineState.countdown;
      _showCharSelect = false;
      _gameOverData = null;
      _shownFood = 0;
    });
    _bridge.restartGame();
  }

  void _pauseGame() {
    // The engine only pauses a running game; pausing during the 3-2-1
    // countdown used to show the pause menu while the run started underneath.
    if (_state != EngineState.playing) return;
    _bridge.pauseGame();
    setState(() => _state = EngineState.paused);
  }

  void _resumeGame() {
    if (_state != EngineState.paused) return;
    _bridge.resumeGame();
    setState(() => _state = EngineState.playing);
  }

  void _reviveGame() {
    _bridge.reviveGame();
    setState(() => _state = EngineState.playing);
  }

  // ---- Online rooms -------------------------------------------------------

  bool get _isOnline => _online.inRoom;

  void _onOnlineEvent(Map<String, dynamic> e) {
    if (!mounted) return;
    final next = _online.apply(e);
    final ev = e['ev'];
    setState(() {
      _online = next.copyWith(clearNotice: true);
      if (ev == 'started') {
        _showOnline = false;
        _showCharSelect = false;
        _gameOverData = null;
        _shownFood = 0;
      }
      // Dropped back to the menu (friend left mid-race, room closed,
      // connection lost): show the room screen so the player knows why.
      if ((ev == 'peerLeft' || ev == 'closed') && _state != EngineState.gameOver) _showOnline = true;
    });
    if (next.notice != null) _toast(next.notice!);
  }

  void _toast(String text) {
    ScaffoldMessenger.maybeOf(context)
      ?..hideCurrentSnackBar()
      ..showSnackBar(SnackBar(
        content: Text(text, textAlign: TextAlign.center, style: const TextStyle(fontWeight: FontWeight.w800)),
        behavior: SnackBarBehavior.floating,
        backgroundColor: const Color(0xEE102538),
        width: 380,
        duration: const Duration(seconds: 3),
      ));
  }

  Future<void> _openOnline() async {
    setState(() {
      _showOnline = true;
      _online = _online.copyWith(clearError: true);
    });
    final saved = await _bridge.savedRelayUrl();
    if (mounted && saved != null) setState(() => _relayUrl = saved);
    _wakeServer(_relayUrl);
  }

  /// Free hosting puts an idle server to sleep. A plain web request wakes the
  /// room server while the player is still choosing create / join.
  void _wakeServer(String url) {
    final uri = relayWakeUri(url);
    if (uri == null) return;
    final client = HttpClient()..connectionTimeout = const Duration(seconds: 70);
    client
        .getUrl(uri)
        .then((req) => req.close())
        .then((res) => res.drain<void>())
        .catchError((Object _) {})
        .whenComplete(() => client.close());
  }

  void _onlineCreate() {
    setState(() => _online = const OnlineState(phase: OnlinePhase.connecting, role: 'host'));
    _bridge.mpCreate(_relayUrl);
  }

  void _onlineJoin(String code) {
    setState(() => _online = const OnlineState(phase: OnlinePhase.connecting, role: 'guest'));
    _bridge.mpJoin(_relayUrl, code);
  }

  void _onlineStart() {
    if (!_online.isHost || !_online.peer) return;
    _bridge.mpStart(_mapId);
  }

  void _onlineLeave() {
    _bridge.mpLeave();
    setState(() {
      _online = const OnlineState();
      _showOnline = false;
      _state = EngineState.mainMenu;
      _gameOverData = null;
    });
  }

  /// Game over → PLAY AGAIN: the host starts a new race, a guest asks the host.
  void _onlinePlayAgain() {
    if (!_online.peer) {
      _onlineBackToRoom();
      return;
    }
    _bridge.mpRematch();
    if (!_online.isHost) _toast('Asked your friend for a rematch…');
  }

  /// Game over → back to the room screen (still connected).
  void _onlineBackToRoom() {
    setState(() {
      _online = _online.backToRoom();
      _showOnline = true;
      _state = EngineState.mainMenu;
      _gameOverData = null;
    });
    _bridge.goToMainMenu();
  }

  void _onServerChanged(String url) {
    setState(() => _relayUrl = url);
    _bridge.saveRelayUrl(url);
  }

  String get _mapLabel => switch (_mapId) {
        'forest' => 'JUNGLE',
        'split' => 'SPLIT',
        _ => 'ALPINE',
      };

  void _toMainMenu() {
    setState(() {
      _state = EngineState.mainMenu;
      _showCharSelect = false;
      _gameOverData = null;
    });
    // Previously restartGame(): that started a new run behind the menu, and
    // its crash then popped the Game Over screen up over the home screen.
    _bridge.goToMainMenu();
  }

  /// Android back button / back gesture.
  void _handleBack() {
    if (!_loadingDismissed) {
      SystemNavigator.pop();
      return;
    }
    if (_showCharSelect) {
      setState(() => _showCharSelect = false);
      return;
    }
    if (_showOnline && _state == EngineState.mainMenu) {
      _online.inRoom ? _onlineLeave() : setState(() => _showOnline = false);
      return;
    }
    if (_isOnline && _state == EngineState.gameOver) {
      _onlineBackToRoom();
      return;
    }
    switch (_state) {
      case EngineState.playing:
        _pauseGame();
        break;
      case EngineState.paused:
        _resumeGame();
        break;
      case EngineState.gameOver:
        _toMainMenu();
        break;
      case EngineState.countdown:
        break;
      default:
        SystemNavigator.pop();
    }
  }

  @override
  void didChangeAppLifecycleState(AppLifecycleState state) {
    final background = state != AppLifecycleState.resumed;
    _appInBackground = background;
    if (state == AppLifecycleState.resumed) {
      _bridge.checkRendering(onLost: _recoverLostRendering);
    }
    // Pause when a call, the notification shade or the home button
    // interrupts a run, instead of letting the penguins crash unseen.
    if (background && _state == EngineState.playing) _pauseGame();
    // Send waiting player stats while the app can still use the network.
    if (state == AppLifecycleState.paused) unawaited(_cloud.flush());
  }

  void _showBanner(RunBannerData data) {
    if (!mounted || _state != EngineState.playing) return;
    if (data.subtitle != 'NEW WORLD') HapticFeedback.lightImpact();
    _bannerTimer?.cancel();
    setState(() => _banner = data);
    _bannerTimer = Timer(const Duration(milliseconds: 2200), () {
      if (mounted) setState(() => _banner = null);
    });
  }

  Future<void> _toggleMap() async {
    if (_mapSwitching) return;
    _mapSwitching = true;
    final next = gameMaps[(gameMaps.indexOf(_mapId) + 1) % gameMaps.length];
    final map = await _bridge.setGameMap(next);
    _mapSwitching = false;
    if (!mounted) return;
    setState(() => _mapId = map ?? _mapId);
  }

  Future<void> _toggleAudio() async {
    // Show the engine's real state; guessing (!_isMuted) drifted out of sync
    // with the saved setting and inverted the button.
    final muted = await _bridge.toggleAudio();
    if (!mounted) return;
    setState(() => _isMuted = muted ?? !_isMuted);
  }

  void _applySkin(GameSide side, String skinId) {
    if (side == GameSide.left) {
      _leftSkinId = skinId;
    } else {
      _rightSkinId = skinId;
    }
    _bridge.applySkin(side.name, skinId);
    _bridge.previewSkin(side.name, skinId);
    _cloud.setSkins(_leftSkinId, _rightSkinId);
  }

  /// The 3D view could not be restored after an interruption: reload the
  /// engine (progress and skins are kept in its storage) and show the
  /// loading screen again instead of a blank screen.
  void _recoverLostRendering() {
    if (!mounted) return;
    setState(() {
      _isEngineReady = false;
      _loadingDismissed = false;
      _loadProgress = null;
      _state = EngineState.mainMenu;
      _showCharSelect = false;
      _gameOverData = null;
    });
    _readyFallback?.cancel();
    _loadedFallback?.cancel();
    _loadedFallback = null;
    _readyFallback = Timer(const Duration(seconds: 75), () {
      if (mounted && !_isEngineReady) setState(() => _isEngineReady = true);
    });
    _bridge.reloadEngine();
  }

  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    _bannerTimer?.cancel();
    _loadedFallback?.cancel();
    _readyFallback?.cancel();
    _bridge.dispose();
    _cloud.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop) _handleBack();
      },
      child: Scaffold(
        backgroundColor: const Color(0xFF0B2135),
        body: Stack(
        children: [
          // 1. Hardware-Accelerated 3D WebGL Three.js Viewport
          // Renders live 3D penguins, alpine pistes, ski lifts, and dynamic lighting
          Positioned.fill(
            key: const ValueKey('webview'),
            child: WebViewWidget(controller: _bridge.controller),
          ),

          // SPLIT map: glowing seam between the two camera halves. Always in
          // the tree (empty when unused) so the layers above never shift:
          // inserting it on "engine ready" used to rebuild the loading screen
          // and leave it stuck at 100%.
          Positioned.fill(
            key: const ValueKey('splitDivider'),
            child: _mapId == 'split' && _isEngineReady ? const SplitDivider() : const SizedBox.shrink(),
          ),

          // 2. Active Screen Overlays with AnimatedSwitcher for seamless transitions
          Positioned.fill(
            key: const ValueKey('screens'),
            child: AnimatedSwitcher(
              duration: const Duration(milliseconds: 300),
              switchInCurve: Curves.easeOut,
              switchOutCurve: Curves.easeIn,
              child: _buildActiveScreen(),
            ),
          ),

          // Online room screen (above the menu, below the loading screen).
          Positioned.fill(
            key: const ValueKey('online'),
            child: _showOnline && _state == EngineState.mainMenu && !_showCharSelect
                ? OnlineRoomSheet(
                    state: _online,
                    mapLabel: _mapLabel,
                    serverUrl: _relayUrl,
                    onCreate: _onlineCreate,
                    onJoin: _onlineJoin,
                    onStart: _onlineStart,
                    onToggleMap: _toggleMap,
                    onLeave: _onlineLeave,
                    onClose: () => setState(() => _showOnline = false),
                    onServerChanged: _onServerChanged,
                  )
                : const SizedBox.shrink(),
          ),

          // 3. Lively Animated Loading Screen (progress wave, floating mascot, rotating tips)
          if (!_loadingDismissed && !_engineUnsupported)
            Positioned.fill(
              key: const ValueKey('loading'),
              child: LoadingScreen(
                isReady: _isEngineReady,
                progress: _loadProgress,
                onDismissed: () {
                  if (mounted) {
                    setState(() => _loadingDismissed = true);
                  }
                },
              ),
            ),

          // 4. This phone can't run the 3D engine: say how to fix it.
          if (_engineUnsupported)
            const Positioned.fill(key: ValueKey('unsupported'), child: UnsupportedNotice()),
        ],
      ),
      ),
    );
  }

  Widget _buildActiveScreen() {
    if (_showCharSelect) {
      return CharacterSelectModal(
        key: const ValueKey('charSelect'),
        initialLeftSkin: _leftSkinId,
        initialRightSkin: _rightSkinId,
        onSelectSkin: _applySkin,
        onRotatePreview: (side, delta) => _bridge.rotatePreviewPenguin(side.name, delta),
        onClose: () => setState(() => _showCharSelect = false),
        onStartRun: () {
          setState(() => _showCharSelect = false);
          _startGame();
        },
      );
    }

    switch (_state) {
      case EngineState.playing:
      case EngineState.countdown:
        return Stack(
          key: const ValueKey('playing'),
          children: [
            HudOverlay(
              scoreData: _scoreData,
              onPause: _pauseGame,
              onToggleAudio: _toggleAudio,
              isMuted: _isMuted,
              foodKey: _foodCounterKey,
              displayedFood: _shownFood,
            ),
            TouchControls(onAction: _dispatchAction, localSide: _isOnline ? _online.side : null),
            if (_isOnline) _OnlineChip(state: _online),
            Positioned.fill(child: RunBanner(data: _state == EngineState.playing ? _banner : null)),
            Positioned.fill(
              child: FoodFlyLayer(key: _flyKey, targetKey: _foodCounterKey, onArrive: _onFoodArrive),
            ),
            if (_state == EngineState.countdown)
              const _CountdownOverlay(),
          ],
        );

      case EngineState.paused:
        return _PauseOverlay(
          key: const ValueKey('paused'),
          score: _scoreData.score,
          onResume: _resumeGame,
          onRestart: _isOnline ? null : _restartGame,
          onMenu: _isOnline ? _onlineLeave : _toMainMenu,
          menuLabel: _isOnline ? 'LEAVE ROOM' : 'MAIN MENU',
        );

      case EngineState.gameOver:
        final gameOverData = _gameOverData ??
            GameOverData(
              score: _scoreData.score,
              bestScore: _scoreData.best,
              isNewBest: _scoreData.score > 0 && _scoreData.score >= _scoreData.best,
              maxCombo: _scoreData.combo,
              perfectCount: 0,
              reason: 'Crashed into an obstacle!',
              side: 'left',
            );
        return GameOverModal(
          key: const ValueKey('gameOver'),
          data: gameOverData,
          onPlayAgain: _isOnline ? _onlinePlayAgain : _restartGame,
          onMainMenu: _isOnline ? _onlineBackToRoom : _toMainMenu,
          onShop: _isOnline ? null : () => setState(() => _showCharSelect = true),
          onRevive: _reviveGame,
          crashedSkinId: gameOverData.side == 'right' ? _rightSkinId : _leftSkinId,
        );

      case EngineState.mainMenu:
      default:
        return MainMenuOverlay(
          key: const ValueKey('mainMenu'),
          bestScore: _scoreData.best,
          leftSkinId: _leftSkinId,
          rightSkinId: _rightSkinId,
          isMuted: _isMuted,
          onPlay: () => _startGame(isTutorial: false),
          onSkins: () => setState(() => _showCharSelect = true),
          onTutorial: () => _startGame(isTutorial: true),
          onToggleAudio: _toggleAudio,
          mapId: _mapId,
          onToggleMap: _toggleMap,
          onPlayOnline: _openOnline,
        );
    }
  }
}

/// Pause card: dark glass with a cyan glow, icy carved title, a distance
/// pill, a glossy RESUME button and frosted RESTART / MAIN MENU buttons.
class _PauseOverlay extends StatelessWidget {
  final int score;
  final VoidCallback onResume;
  final VoidCallback? onRestart;
  final VoidCallback onMenu;
  final String menuLabel;

  const _PauseOverlay({
    super.key,
    required this.score,
    required this.onResume,
    this.onRestart,
    required this.onMenu,
    this.menuLabel = 'MAIN MENU',
  });

  @override
  Widget build(BuildContext context) {
    final size = MediaQuery.sizeOf(context);
    final s = math.min(size.width / 900, size.height / 410).clamp(0.75, 1.5).toDouble();
    const cyan = Color(0xFF5FD8FF);
    return Container(
      // Light scrim so the paused world stays visible, as in a console pause.
      color: const Color(0x7304101C),
      child: SafeArea(
        child: Center(
          child: FittedBox(
            fit: BoxFit.scaleDown,
            child: Container(
              width: 400 * s,
              margin: EdgeInsets.all(10 * s),
              decoration: glowCard(rim: cyan, scale: s, glow: 0.5),
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  // Lighter header band behind the title.
                  Container(
                    width: double.infinity,
                    padding: EdgeInsets.fromLTRB(16 * s, 20 * s, 16 * s, 16 * s),
                    decoration: BoxDecoration(
                      borderRadius: BorderRadius.vertical(top: Radius.circular(24 * s)),
                      gradient: LinearGradient(
                        begin: Alignment.topCenter,
                        end: Alignment.bottomCenter,
                        colors: [Colors.white.withValues(alpha: 0.14), Colors.white.withValues(alpha: 0.03)],
                      ),
                      border: Border(bottom: BorderSide(color: Colors.white.withValues(alpha: 0.1))),
                    ),
                    child: Column(
                      children: [
                        FittedBox(
                          fit: BoxFit.scaleDown,
                          child: OutlinedGradientText(
                            'GAME PAUSED',
                            fontSize: 38 * s,
                            colors: const [Colors.white, Color(0xFFDFF4FF), Color(0xFF8FD3F5)],
                            outline: const Color(0xFF0B3A66),
                            outlineWidth: 5 * s,
                            letterSpacing: 1.5,
                          ),
                        ),
                        SizedBox(height: 12 * s),
                        Container(
                          padding: EdgeInsets.symmetric(horizontal: 16 * s, vertical: 7 * s),
                          decoration: BoxDecoration(
                            color: const Color(0xB3101B27),
                            borderRadius: BorderRadius.circular(999),
                            border: Border.all(color: cyan.withValues(alpha: 0.75), width: 1.4 * s),
                          ),
                          child: Row(
                            mainAxisSize: MainAxisSize.min,
                            children: [
                              Icon(Icons.flag_rounded, color: const Color(0xFFDFF4FF), size: 18 * s),
                              SizedBox(width: 8 * s),
                              Text(
                                'Current Distance: ${score}m',
                                style: TextStyle(
                                  color: Colors.white,
                                  fontSize: 15 * s,
                                  fontWeight: FontWeight.w800,
                                ),
                              ),
                            ],
                          ),
                        ),
                      ],
                    ),
                  ),
                  Padding(
                    padding: EdgeInsets.fromLTRB(28 * s, 18 * s, 28 * s, 24 * s),
                    child: Column(
                      children: [
                        GlossyButton(
                          label: 'RESUME',
                          icon: Icons.play_arrow_rounded,
                          colors: GlossyButton.cyan,
                          lip: GlossyButton.cyanLip,
                          glow: GlossyButton.cyanGlow,
                          width: double.infinity,
                          height: 58,
                          scale: s,
                          onTap: onResume,
                        ),
                        if (onRestart != null) ...[
                          SizedBox(height: 14 * s),
                          SizedBox(
                            width: double.infinity,
                            child: SteelButton(label: 'RESTART', icon: Icons.replay_rounded, height: 54, scale: s, onTap: onRestart!),
                          ),
                        ],
                        SizedBox(height: 12 * s),
                        SizedBox(
                          width: double.infinity,
                          child: SteelButton(
                            label: menuLabel,
                            icon: onRestart == null ? Icons.logout_rounded : Icons.home_rounded,
                            height: 54,
                            scale: s,
                            onTap: onMenu,
                          ),
                        ),
                      ],
                    ),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

/// Dynamic, arcade-style 3-2-1 Countdown Overlay
class _CountdownOverlay extends StatefulWidget {
  const _CountdownOverlay();

  @override
  State<_CountdownOverlay> createState() => _CountdownOverlayState();
}

class _CountdownOverlayState extends State<_CountdownOverlay> with SingleTickerProviderStateMixin {
  late final AnimationController _controller;
  late final Animation<double> _scaleAnimation;
  int _currentStep = 3;

  @override
  void initState() {
    super.initState();
    _controller = AnimationController(
      vsync: this,
      duration: const Duration(milliseconds: 650),
    );
    _scaleAnimation = Tween<double>(begin: 0.6, end: 1.15).animate(
      CurvedAnimation(parent: _controller, curve: Curves.easeOutBack),
    );
    _runCountdown();
  }

  void _runCountdown() async {
    for (int i = 3; i >= 1; i--) {
      if (!mounted) return;
      setState(() => _currentStep = i);
      _controller.forward(from: 0.0);
      await Future.delayed(const Duration(milliseconds: 750));
    }
    if (!mounted) return;
    setState(() => _currentStep = 0); // "DASH!"
    _controller.forward(from: 0.0);
  }

  @override
  void dispose() {
    _controller.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final text = _currentStep > 0 ? '$_currentStep' : 'DASH!';
    final color = _currentStep > 0 ? GameTheme.gold : GameTheme.orangeRight;

    return Center(
      child: IgnorePointer(
        child: AnimatedBuilder(
          animation: _scaleAnimation,
          builder: (context, child) {
            return Transform.scale(
              scale: _scaleAnimation.value,
              child: child,
            );
          },
          child: Container(
            padding: const EdgeInsets.symmetric(horizontal: 36, vertical: 16),
            decoration: BoxDecoration(
              color: GameTheme.deepNavy.withValues(alpha: 0.88),
              borderRadius: BorderRadius.circular(32),
              border: Border.all(color: color, width: 3),
              boxShadow: [
                BoxShadow(
                  color: color.withValues(alpha: 0.45),
                  blurRadius: 26,
                  spreadRadius: 2,
                ),
              ],
            ),
            child: Text(
              text,
              style: TextStyle(
                color: color,
                fontSize: _currentStep > 0 ? 56 : 42,
                fontWeight: FontWeight.w900,
                letterSpacing: 2,
                shadows: [
                  Shadow(
                    color: Colors.black.withValues(alpha: 0.8),
                    offset: const Offset(0, 4),
                    blurRadius: 8,
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

/// Small "ONLINE" badge during a race: your colour and the connection speed.
class _OnlineChip extends StatelessWidget {
  final OnlineState state;

  const _OnlineChip({required this.state});

  @override
  Widget build(BuildContext context) {
    final s = (MediaQuery.sizeOf(context).shortestSide / 411.0).clamp(0.75, 1.25).toDouble();
    final mine = state.side == GameSide.left ? const Color(0xFF3FC7E8) : const Color(0xFFFF9F4D);
    final ping = state.pingMs;
    return Positioned(
      left: 0,
      right: 0,
      bottom: 10 * s,
      child: IgnorePointer(
        child: Center(
          child: Container(
            padding: EdgeInsets.symmetric(horizontal: 12 * s, vertical: 5 * s),
            decoration: BoxDecoration(
              color: const Color(0xB3102538),
              borderRadius: BorderRadius.circular(20 * s),
              border: Border.all(color: mine.withValues(alpha: .8), width: 1.4 * s),
            ),
            child: Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                Container(width: 9 * s, height: 9 * s, decoration: BoxDecoration(color: mine, shape: BoxShape.circle)),
                SizedBox(width: 6 * s),
                Text(
                  state.peer ? 'ONLINE · YOU' : 'FRIEND DISCONNECTED',
                  style: TextStyle(color: Colors.white, fontSize: 11.5 * s, fontWeight: FontWeight.w900, letterSpacing: .6),
                ),
                if (ping != null) ...[
                  SizedBox(width: 8 * s),
                  Text(
                    '$ping ms',
                    style: TextStyle(
                      color: ping < 120 ? const Color(0xFF7BD389) : const Color(0xFFFFB347),
                      fontSize: 11.5 * s,
                      fontWeight: FontWeight.w800,
                    ),
                  ),
                ],
              ],
            ),
          ),
        ),
      ),
    );
  }
}
