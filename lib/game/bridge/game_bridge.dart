import 'dart:convert';
import 'dart:ui' as ui;
import 'package:flutter/material.dart';
import 'package:webview_flutter/webview_flutter.dart';
import 'package:webview_flutter_android/webview_flutter_android.dart';
import '../models/game_models.dart';
import '../server/local_game_server.dart';

/// Low-latency bi-directional bridge between Flutter and the 3D WebGL Engine.
/// Drives the Three.js 3D Alpine environment and GLB Penguin characters.
/// The worlds the engine can show, in the order the map button cycles them.
const gameMaps = ['alpine', 'forest', 'split'];

/// Test builds only (--dart-define=TPR_WEBVIEW_DEBUG=true): lets Chrome
/// DevTools inspect the game page on a USB-connected phone for profiling.
const bool kWebViewDebug = bool.fromEnvironment('TPR_WEBVIEW_DEBUG');

/// The game page URL with the screen's refresh rate, which the engine uses to
/// pick a resolution and frame pacing that stay smooth on this phone.
String engineUrl(String base, double? refreshRate) {
  final hz = refreshRate == null || refreshRate.isNaN || refreshRate < 30 ? null : refreshRate.round();
  return hz == null ? base : '$base?hz=$hz';
}

class GameBridge {
  late final WebViewController controller;
  final LocalGameServer server = LocalGameServer();

  // Event Callbacks
  VoidCallback? onEngineReady;

  /// The phone can't run the 3D engine (no WebGL 2).
  VoidCallback? onUnsupported;
  ValueChanged<EngineState>? onStateChange;
  ValueChanged<ScoreData>? onScoreUpdate;
  ValueChanged<GameOverData>? onGameOver;
  void Function(int combo, int bonus)? onPerfectDuo;
  void Function(String leftSkin, String rightSkin)? onSkinsRestored;
  void Function(double progress)? onLoadProgress;
  ValueChanged<FoodPickup>? onFoodCollected;
  ValueChanged<bool>? onMutedChanged;
  ValueChanged<String>? onMapChanged;

  /// A set piece is coming up: 'river' (swim) or 'rope' (rope swing).
  ValueChanged<String>? onSection;

  /// The run entered a new world: (banner text, emoji).
  void Function(String banner, String emoji)? onWorldChanged;

  /// Online room events from the engine ({ev: connecting / created / joined /
  /// peerJoined / peerLeft / error / closed / started / ping / rematchRequest
  /// / left, ...}).
  ValueChanged<Map<String, dynamic>>? onOnline;

  bool _isReady = false;
  bool get isReady => _isReady;

  GameBridge({
    this.onEngineReady,
    this.onStateChange,
    this.onScoreUpdate,
    this.onGameOver,
    this.onPerfectDuo,
    this.onSkinsRestored,
    this.onLoadProgress,
    this.onFoodCollected,
    this.onMutedChanged,
    this.onMapChanged,
    this.onSection,
    this.onWorldChanged,
    this.onOnline,
    this.onUnsupported,
  }) {
    _initBridge();
  }

  void _initBridge() {
    controller = WebViewController()
      ..setJavaScriptMode(JavaScriptMode.unrestricted)
      ..setBackgroundColor(const Color(0xFF0B2135))
      ..setNavigationDelegate(
        NavigationDelegate(
          onPageStarted: (url) {
            debugPrint('[GameBridge] 3D Engine starting at: $url');
          },
          onPageFinished: (url) {
            debugPrint('[GameBridge] 3D Engine loaded: $url');
          },
          onWebResourceError: (error) {
            debugPrint('[GameBridge] WebGL Resource Error: ${error.description}');
          },
        ),
      )
      ..addJavaScriptChannel(
        'FlutterBridge',
        onMessageReceived: _handleMessageFromEngine,
      );

    // Enable Android-specific hardware acceleration features
    if (controller.platform is AndroidWebViewController) {
      final androidController = controller.platform as AndroidWebViewController;
      androidController.setMediaPlaybackRequiresUserGesture(false);
      if (kWebViewDebug) AndroidWebViewController.enableDebugging(true);
    }

    _startServerAndLoad();
  }

  Future<void> _startServerAndLoad() async {
    try {
      await server.start();
      double? hz;
      try {
        final displays = ui.PlatformDispatcher.instance.displays;
        if (displays.isNotEmpty) hz = displays.first.refreshRate;
      } catch (_) {}
      final url = engineUrl(server.url, hz);
      await controller.loadRequest(Uri.parse(url));
      debugPrint('[GameBridge] Loaded 3D Engine from: $url');
    } catch (e) {
      debugPrint('[GameBridge] Error launching local server: $e');
      // Fallback
      await controller.loadFlutterAsset('assets/game/index.html');
    }
  }

  void _handleMessageFromEngine(JavaScriptMessage message) {
    try {
      final json = jsonDecode(message.message) as Map<String, dynamic>;
      final type = json['type'] as String?;

      if (type != 'scoreUpdate' && type != 'foodCollected' && type != 'loadProgress' && !(type == 'mp' && json['ev'] == 'ping')) {
        debugPrint('[GameBridge] <- $type');
      }

      switch (type) {
        case 'mp':
          onOnline?.call(json);
          break;

        case 'jsError':
          debugPrint('[Engine JS] ${json['message']}');
          break;

        case 'unsupported':
          debugPrint('[GameBridge] 3D not supported: ${json['reason']} ${json['ua']}');
          onUnsupported?.call();
          break;

        case 'perf':
          // Frame rate / resolution report from the engine, every 5 s of play.
          debugPrint('[Perf] fps=${json['fps']} res=${json['pr']} half=${json['half']} low=${json['low']} '
              'vsync=${json['vsync']}ms calls=${json['calls']} tris=${json['tris']} clip=${json['clip']} gpu=${json['gpu']}');
          break;

        case 'bridgeReady':
          // Only the page script has started; the 3D models are still loading.
          // Dismissing the loading screen here showed placeholder penguins and
          // let PLAY start a run that the engine reset once loading finished.
          break;

        case 'mapChanged':
          final map = json['map'];
          if (map is String) onMapChanged?.call(map);
          break;

        case 'section':
          final kind = json['kind'];
          if (kind is String) onSection?.call(kind);
          break;

        case 'biomeChange':
          final biome = json['biome'];
          if (biome is Map) {
            final banner = biome['banner'] ?? biome['name'];
            if (banner is String && banner.isNotEmpty) {
              onWorldChanged?.call(banner, (biome['emoji'] as String?) ?? '');
            }
          }
          break;

        case 'foodCollected':
          onFoodCollected?.call(FoodPickup.fromJson(json));
          break;

        case 'loadProgress':
          final progress = (json['progress'] as num?)?.toDouble();
          if (progress != null) onLoadProgress?.call(progress.clamp(0.0, 1.0));
          break;

        case 'engineReady':
          _isReady = true;
          // Each extra is applied on its own: one bad value must never keep
          // the loading screen up.
          void step(String what, void Function() run) {
            try {
              run();
            } catch (e) {
              debugPrint('[GameBridge] engineReady $what failed: $e');
            }
          }
          step('best', () {
            final initialBest = (json['best'] as num?)?.toInt() ?? (json['bestScore'] as num?)?.toInt();
            if (initialBest != null && initialBest > 0) {
              onScoreUpdate?.call(ScoreData(score: 0, best: initialBest, combo: 0, speedPercent: 0.0));
            }
          });
          // The engine restores the last chosen skins from its own storage;
          // mirror them so the Flutter menus show the right penguins.
          step('skins', () {
            final leftSkin = json['leftSkin'];
            final rightSkin = json['rightSkin'];
            if (leftSkin is String && rightSkin is String) onSkinsRestored?.call(leftSkin, rightSkin);
          });
          // The engine remembers the mute setting and map between launches.
          step('muted', () {
            final muted = json['muted'];
            if (muted is bool) onMutedChanged?.call(muted);
          });
          step('map', () {
            final map = json['map'];
            if (map is String) onMapChanged?.call(map);
          });
          onEngineReady?.call();
          break;

        case 'scoreUpdate':
          final score = (json['score'] as num?)?.toInt() ?? 0;
          final best = (json['best'] as num?)?.toInt() ?? (json['bestScore'] as num?)?.toInt() ?? 0;
          final combo = (json['combo'] as num?)?.toInt() ?? 0;
          final speedPercent = (json['speedPercent'] as num?)?.toDouble() ?? 0.0;
          final food = (json['food'] as num?)?.toInt() ?? 0;
          onScoreUpdate?.call(ScoreData(
            score: score,
            best: best,
            combo: combo,
            speedPercent: speedPercent,
            food: food,
          ));
          break;

        case 'stateChange':
          final stateStr = json['state'] as String? ?? 'MAIN_MENU';
          final state = _mapState(stateStr);
          onStateChange?.call(state);
          break;

        case 'gameOver':
          final score = (json['score'] as num?)?.toInt() ?? 0;
          final best = (json['bestScore'] as num?)?.toInt() ?? 0;
          final isNewBest = json['isNewBest'] as bool? ?? false;
          final maxCombo = (json['maxCombo'] as num?)?.toInt() ?? 0;
          final perfectCount = (json['perfectCount'] as num?)?.toInt() ?? 0;
          final reason = json['reason'] as String? ?? 'Crashed!';
          final side = json['side'] as String? ?? 'left';
          final foodCount = (json['food'] as num?)?.toInt() ?? 0;

          onGameOver?.call(GameOverData(
            score: score,
            bestScore: best,
            isNewBest: isNewBest,
            maxCombo: maxCombo,
            perfectCount: perfectCount,
            reason: reason,
            side: side,
            foodCount: foodCount,
          ));
          break;

        case 'perfectDuo':
          final combo = (json['combo'] as num?)?.toInt() ?? 1;
          final bonus = (json['bonus'] as num?)?.toInt() ?? 50;
          onPerfectDuo?.call(combo, bonus);
          break;
      }
    } catch (e) {
      debugPrint('[GameBridge] Error parsing engine message: $e');
    }
  }

  EngineState _mapState(String state) {
    final s = state.toUpperCase().replaceAll('_', '');
    switch (s) {
      case 'PLAYING':
      case 'TUTORIAL':
        return EngineState.playing;
      case 'PAUSED':
        return EngineState.paused;
      case 'GAMEOVER':
        return EngineState.gameOver;
      case 'CHARSELECT':
      case 'CHARPICKED':
        return EngineState.charSelect;
      case 'COUNTDOWN':
        return EngineState.countdown;
      case 'MAINMENU':
      case 'BOOT':
      default:
        return EngineState.mainMenu;
    }
  }

  // Action Dispatchers to Three.js Engine
  void dispatchAction(GameSide side, GameAction action) {
    final sideStr = side == GameSide.left ? 'left' : 'right';
    final actionStr = action.name;
    controller.runJavaScript("window.dispatchGameAction && window.dispatchGameAction('$sideStr', '$actionStr');");
  }

  void applySkin(String side, String skinId) {
    controller.runJavaScript("window.applyGameSkin && window.applyGameSkin('$side', '$skinId');");
  }

  void previewSkin(String side, String skinId) {
    controller.runJavaScript("window.previewSkin && window.previewSkin('$side', '$skinId');");
  }

  void rotatePreviewPenguin(String side, double deltaAngle) {
    controller.runJavaScript("window.rotatePreviewPenguin && window.rotatePreviewPenguin('$side', $deltaAngle);");
  }

  void resetPreviewPenguin(String side) {
    controller.runJavaScript("window.resetPreviewPenguin && window.resetPreviewPenguin('$side');");
  }

  void startGame({bool isTutorial = false}) {
    controller.runJavaScript("window.startGame && window.startGame($isTutorial);");
  }

  void restartGame() {
    controller.runJavaScript("window.restartGame && window.restartGame();");
  }

  /// Stop the run and reset the 3D scene to the menu view. (Calling
  /// restartGame() for this started a hidden run behind the home screen.)
  void goToMainMenu() {
    controller.runJavaScript(
        "window.goToMainMenu ? window.goToMainMenu() : (window.pauseGame && window.pauseGame());");
  }

  void pauseGame() {
    controller.runJavaScript("window.pauseGame && window.pauseGame();");
  }

  void resumeGame() {
    controller.runJavaScript("window.resumeGame && window.resumeGame();");
  }

  void reviveGame() {
    controller.runJavaScript("window.reviveGame && window.reviveGame();");
  }

  // ---- Online rooms (the engine talks to the room server itself) ----------

  /// Make a room; the code arrives as an `mp` event `created`.
  void mpCreate(String serverUrl) {
    controller.runJavaScript('window.mpCreate && window.mpCreate(${jsonEncode(serverUrl)});');
  }

  /// Join a friend's room by code.
  void mpJoin(String serverUrl, String code) {
    controller.runJavaScript('window.mpJoin && window.mpJoin(${jsonEncode(serverUrl)}, ${jsonEncode(code)});');
  }

  /// Host: start a race for both players on [map].
  void mpStart(String map) {
    controller.runJavaScript('window.mpStart && window.mpStart(${jsonEncode(map)});');
  }

  /// Play again after a race (the host starts it; a guest asks the host).
  void mpRematch() {
    controller.runJavaScript('window.mpRematch && window.mpRematch();');
  }

  /// Leave the room (the friend is told).
  void mpLeave() {
    controller.runJavaScript('window.mpLeave && window.mpLeave();');
  }

  /// Room server address saved on this phone, or null if none was saved.
  Future<String?> savedRelayUrl() async {
    try {
      final result = await controller.runJavaScriptReturningResult(
        "localStorage.getItem('twin_penguin_relay') || ''",
      );
      var text = result.toString().trim();
      if (text.length >= 2 && text.startsWith('"') && text.endsWith('"')) text = jsonDecode(text) as String;
      return text.isEmpty ? null : text;
    } catch (e) {
      debugPrint('[GameBridge] savedRelayUrl failed: $e');
      return null;
    }
  }

  void saveRelayUrl(String url) {
    controller.runJavaScript("localStorage.setItem('twin_penguin_relay', ${jsonEncode(url)});");
  }

  /// Switches the world ('alpine', 'forest' or 'split'); only works on the menu.
  /// Returns the map now active, or null if it could not be read.
  Future<String?> setGameMap(String map) async {
    final safe = gameMaps.contains(map) ? map : 'alpine';
    try {
      final result = await controller.runJavaScriptReturningResult(
        "window.setGameMap ? window.setGameMap('$safe') : null",
      );
      final text = result.toString().replaceAll('"', '').trim();
      if (gameMaps.contains(text)) return text;
    } catch (e) {
      debugPrint('[GameBridge] setGameMap failed: $e');
    }
    return null;
  }

  /// Toggles sound and returns the engine's real new state (true = muted),
  /// or null if it could not be read.
  Future<bool?> toggleAudio() async {
    try {
      final result = await controller.runJavaScriptReturningResult(
        "window.toggleAudio ? window.toggleAudio() : null",
      );
      if (result is bool) return result;
      final text = result.toString().replaceAll('"', '').trim();
      if (text == 'true') return true;
      if (text == 'false') return false;
    } catch (e) {
      debugPrint('[GameBridge] toggleAudio failed: $e');
    }
    return null;
  }

  /// Called when the app comes back to the foreground. A phone call or app
  /// switch can make Android drop the WebView's WebGL context, which left a
  /// blank (navy) screen while the game kept running. Nudge a redraw, and if
  /// the 3D context is really gone, report it so the page can be reloaded.
  Future<void> checkRendering({VoidCallback? onLost}) async {
    // Only once the engine is up: probing the canvas while it is still
    // loading could create the 3D context before the engine does.
    if (!_isReady) return;
    const probe = "(function(){var c=document.getElementById('webgl-canvas');"
        "var gl=c&&(c.getContext('webgl2')||c.getContext('webgl'));"
        "window.dispatchEvent(new Event('resize'));"
        "return (gl&&gl.isContextLost())?'lost':'ok';})()";
    try {
      var result = await controller.runJavaScriptReturningResult(probe);
      if (!result.toString().contains('lost')) return;
      // Give the browser a moment to restore the context by itself.
      await Future<void>.delayed(const Duration(milliseconds: 2500));
      result = await controller.runJavaScriptReturningResult(probe);
      if (result.toString().contains('lost')) onLost?.call();
    } catch (e) {
      debugPrint('[GameBridge] Render check failed: $e');
    }
  }

  void reloadEngine() {
    _isReady = false;
    controller.reload();
  }

  void setWebHUDVisible(bool visible) {
    controller.runJavaScript("window.setWebHUDVisible && window.setWebHUDVisible($visible);");
  }

  void dispose() {
    server.stop();
  }
}
