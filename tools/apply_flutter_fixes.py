"""One-off script that applied the Flutter-side bug fixes (kept for reference).

Each edit is an exact text replacement that must match once, so it fails
loudly instead of silently doing nothing. Already-applied edits are skipped.
Run from the project root:  python tools/apply_flutter_fixes.py
"""
import pathlib
import sys

ROOT = pathlib.Path(__file__).resolve().parent.parent

EDITS = {
    'lib/game/server/local_game_server.dart': [
        ("""  Future<int> start() async {
    if (_server != null) return _port;

    try {
      _server = await HttpServer.bind(InternetAddress.loopbackIPv4, 0);""",
         """  /// Fixed port so the page origin (http://127.0.0.1:PORT) is the same on
  /// every launch. The WebView keeps localStorage per origin, so with a random
  /// port the best score, chosen skins and tutorial progress were lost each
  /// time the app restarted.
  static const int preferredPort = 47821;

  Future<int> start() async {
    if (_server != null) return _port;

    try {
      try {
        _server = await HttpServer.bind(InternetAddress.loopbackIPv4, preferredPort);
      } on SocketException catch (e) {
        // Port taken by something else: still run, saves just won't carry over.
        debugPrint('[LocalGameServer] Port $preferredPort busy ($e), using a random port');
        _server = await HttpServer.bind(InternetAddress.loopbackIPv4, 0);
      }"""),
    ],
    'lib/game/bridge/game_bridge.dart': [
        ("""  void Function(int combo, int bonus)? onPerfectDuo;
""", """  void Function(int combo, int bonus)? onPerfectDuo;
  void Function(String leftSkin, String rightSkin)? onSkinsRestored;
  void Function(double progress)? onLoadProgress;
"""),
        ("""    this.onPerfectDuo,
  }) {""", """    this.onPerfectDuo,
    this.onSkinsRestored,
    this.onLoadProgress,
  }) {"""),
        ("""        case 'engineReady':
        case 'bridgeReady':
          _isReady = true;""", """        case 'bridgeReady':
          // Only the page script has started; the 3D models are still loading.
          // Dismissing the loading screen here showed placeholder penguins and
          // let PLAY start a run that the engine reset once loading finished.
          break;

        case 'loadProgress':
          final progress = (json['progress'] as num?)?.toDouble();
          if (progress != null) onLoadProgress?.call(progress.clamp(0.0, 1.0));
          break;

        case 'engineReady':
          _isReady = true;"""),
        ("""          onEngineReady?.call();
          break;""", """          // The engine restores the last chosen skins from its own storage;
          // mirror them so the Flutter menus show the right penguins.
          final leftSkin = json['leftSkin'] as String?;
          final rightSkin = json['rightSkin'] as String?;
          if (leftSkin != null && rightSkin != null) {
            onSkinsRestored?.call(leftSkin, rightSkin);
          }
          onEngineReady?.call();
          break;"""),
        ("""  void restartGame() {
    controller.runJavaScript("window.restartGame && window.restartGame();");
  }""", """  void restartGame() {
    controller.runJavaScript("window.restartGame && window.restartGame();");
  }

  /// Stop the run and reset the 3D scene to the menu view. (Calling
  /// restartGame() for this started a hidden run behind the home screen.)
  void goToMainMenu() {
    controller.runJavaScript(
        "window.goToMainMenu ? window.goToMainMenu() : (window.pauseGame && window.pauseGame());");
  }"""),
    ],
    'lib/ui/loading_screen.dart': [
        ("""  final bool isReady;
  final VoidCallback onDismissed;

  const LoadingScreen({
    super.key,
    required this.isReady,
    required this.onDismissed,
  });""", """  final bool isReady;
  final VoidCallback onDismissed;

  /// Real model-loading progress (0..1) reported by the 3D engine, if known.
  final double? progress;

  const LoadingScreen({
    super.key,
    required this.isReady,
    required this.onDismissed,
    this.progress,
  });"""),
        ("""                            final progress = widget.isReady ? 1.0 : math.min(0.95, _progressAnimation.value);""",
         """                            final simulated = math.min(0.95, _progressAnimation.value);
                            final real = widget.progress;
                            // Follow the engine's real progress once it reports any, so
                            // the bar no longer parks at 95% while models still load.
                            final progress = widget.isReady
                                ? 1.0
                                : real == null
                                    ? simulated
                                    : math.min(0.98, math.max(real, simulated * 0.12));"""),
    ],
    'lib/main.dart': [
        ("""import 'package:flutter/material.dart';""", """import 'dart:async';

import 'package:flutter/material.dart';"""),
        ("""class _GameScreenState extends State<GameScreen> {""",
         """class _GameScreenState extends State<GameScreen> with WidgetsBindingObserver {"""),
        ("""  bool _isMuted = false;
""", """  bool _isMuted = false;
  bool _appInBackground = false;
  double? _loadProgress;
  Timer? _readyFallback;
"""),
        ("""  String _leftSkinId = 'character_classic';
  String _rightSkinId = 'character_classic';

  @override
  void initState() {
    super.initState();
    _bridge = GameBridge(""", """  // Must match the engine's defaults until it reports the restored skins.
  String _leftSkinId = 'character_classic';
  String _rightSkinId = 'character_scarf';

  @override
  void initState() {
    super.initState();
    WidgetsBinding.instance.addObserver(this);
    // Never leave the player on the loading screen if the engine fails to
    // report ready (its own asset loading gives up after 60 s).
    _readyFallback = Timer(const Duration(seconds: 75), () {
      if (mounted && !_isEngineReady) setState(() => _isEngineReady = true);
    });
    _bridge = GameBridge(
      onSkinsRestored: (left, right) {
        if (mounted) {
          setState(() {
            _leftSkinId = left;
            _rightSkinId = right;
          });
        }
      },
      onLoadProgress: (progress) {
        if (mounted) setState(() => _loadProgress = progress);
      },"""),
        ("""            if (state == EngineState.charSelect) {
              _showCharSelect = true;
            } else if (state == EngineState.playing || state == EngineState.countdown) {
              _showCharSelect = false;
            }
          });
        }
      },""", """            if (state == EngineState.charSelect) {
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
      },"""),
        ("""  void _startGame({bool isTutorial = false}) {
    setState(() {
      _state = EngineState.countdown;
      _showCharSelect = false;
    });""", """  void _startGame({bool isTutorial = false}) {
    setState(() {
      _state = EngineState.countdown;
      _showCharSelect = false;
      _gameOverData = null;
    });"""),
        ("""  void _pauseGame() {
    _bridge.pauseGame();
    setState(() => _state = EngineState.paused);
  }

  void _resumeGame() {
    _bridge.resumeGame();
    setState(() => _state = EngineState.playing);
  }""", """  void _pauseGame() {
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
  }"""),
        ("""  void _toMainMenu() {
    setState(() {
      _state = EngineState.mainMenu;
      _showCharSelect = false;
      _gameOverData = null;
    });
    _bridge.restartGame();
  }""", """  void _toMainMenu() {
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
    // Pause when a call, the notification shade or the home button
    // interrupts a run, instead of letting the penguins crash unseen.
    if (background && _state == EngineState.playing) _pauseGame();
  }"""),
        ("""  @override
  void dispose() {
    _bridge.dispose();
    super.dispose();
  }""", """  @override
  void dispose() {
    WidgetsBinding.instance.removeObserver(this);
    _readyFallback?.cancel();
    _bridge.dispose();
    super.dispose();
  }"""),
        ("""    return Scaffold(
      backgroundColor: const Color(0xFF0B2135),
      body: Stack(""", """    return PopScope(
      canPop: false,
      onPopInvokedWithResult: (didPop, _) {
        if (!didPop) _handleBack();
      },
      child: Scaffold(
        backgroundColor: const Color(0xFF0B2135),
        body: Stack("""),
        ("""              child: LoadingScreen(
                isReady: _isEngineReady,""", """              child: LoadingScreen(
                isReady: _isEngineReady,
                progress: _loadProgress,"""),
        ("""            ),
        ],
      ),
    );
  }

  Widget _buildActiveScreen() {""", """            ),
        ],
      ),
      ),
    );
  }

  Widget _buildActiveScreen() {"""),
    ],
}


def main() -> int:
    for rel, edits in EDITS.items():
        path = ROOT / rel
        text = path.read_text(encoding='utf-8')
        for old, new in edits:
            if new in text:
                continue
            n = text.count(old)
            if n != 1:
                print(f'FAILED {rel}: expected 1 match, found {n}:\n{old[:120]}')
                return 1
            text = text.replace(old, new)
        # Keep the project's LF line endings (Windows would otherwise write CRLF).
        path.write_text(text, encoding='utf-8', newline='\n')
        print(f'ok {rel}')
    return 0


if __name__ == '__main__':
    sys.exit(main())
