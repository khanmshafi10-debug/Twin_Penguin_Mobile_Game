import 'dart:math' as math;
import 'package:flutter/scheduler.dart';
import '../engine/camera3d.dart';
import '../models/game_models.dart';
import 'collision_system.dart';
import 'difficulty_manager.dart';
import 'obstacle_pattern_manager.dart';
import 'player_controller.dart';
import 'score_manager.dart';

/// Central game engine coordinator written 100% in pure Dart.
/// Drives the deterministic 60-120 FPS game loop without any WebView or JavaScript.
class PureGameController {
  final PlayerController leftPlayer = PlayerController(side: 'left');
  final PlayerController rightPlayer = PlayerController(side: 'right');
  final DifficultyManager difficultyManager = DifficultyManager();
  final ScoreManager scoreManager = ScoreManager();
  final ObstaclePatternManager obstacleManager = ObstaclePatternManager();
  final CollisionSystem collisionSystem = CollisionSystem();
  final Camera3D camera = Camera3D();

  EngineState state = EngineState.mainMenu;
  ScoreData scoreData = const ScoreData(score: 0, best: 0, combo: 0, speedPercent: 0.0);
  GameOverData? gameOverData;

  String leftSkinId = 'character_classic';
  String rightSkinId = 'character_classic';
  double gameTime = 0.0;
  bool isMuted = false;

  Ticker? _ticker;
  Duration _lastElapsed = Duration.zero;

  void Function()? onFrameUpdate;
  void Function(EngineState newState)? onStateChange;

  PureGameController({this.onFrameUpdate, this.onStateChange});

  void attachTicker(TickerProvider vsync) {
    _ticker?.dispose();
    _ticker = vsync.createTicker(_onTick)..start();
  }

  void _onTick(Duration elapsed) {
    if (_lastElapsed == Duration.zero) {
      _lastElapsed = elapsed;
      return;
    }

    final double dt = math.min((elapsed - _lastElapsed).inMicroseconds / 1000000.0, 0.05);
    _lastElapsed = elapsed;

    update(dt);
    onFrameUpdate?.call();
  }

  void update(double dt) {
    gameTime += dt;

    if (state == EngineState.playing) {
      // 1. Difficulty & Speed
      difficultyManager.update(dt);
      final speed = difficultyManager.getSpeed();

      // 2. Players
      leftPlayer.update(dt, speed);
      rightPlayer.update(dt, speed);

      // 3. Distance & Score
      scoreManager.addDistance(speed * dt);
      scoreData = ScoreData(
        score: scoreManager.totalScore,
        best: scoreManager.bestScore,
        combo: scoreManager.combo,
        speedPercent: difficultyManager.getSpeedPercentage(),
      );

      // 4. Obstacles
      obstacleManager.update(
        dt,
        leftPlayer.posZ,
        difficultyManager.getDifficultyTier(),
        difficultyManager.getSpawnInterval(),
      );

      // 5. Check Obstacle Avoidances / Combos
      for (final obs in obstacleManager.activeObstacles) {
        if (!obs.isCleared && obs.z < leftPlayer.posZ - 0.8) {
          obs.isCleared = true;
          // Check if pair passed together -> Perfect Duo!
          final pair = obstacleManager.activeObstacles.where((o) => (o.z - obs.z).abs() < 1.0 && o != obs);
          if (pair.isNotEmpty && pair.first.isCleared) {
            scoreManager.addPerfectDuo();
          } else {
            scoreManager.addSingleAvoidance();
          }
        }
      }

      // 6. 3D Collision Detection
      final crash = collisionSystem.checkCollisions(
        leftPlayer: leftPlayer,
        rightPlayer: rightPlayer,
        obstacles: obstacleManager.activeObstacles,
        totalScore: scoreManager.totalScore,
        bestScore: scoreManager.bestScore,
        maxCombo: scoreManager.maxCombo,
        perfectCount: scoreManager.perfectDuoCount,
      );

      if (crash != null) {
        camera.triggerShake(0.5);
        gameOverData = crash;
        if (crash.isNewBest) {
          scoreManager.bestScore = crash.score;
        }
        setState(EngineState.gameOver);
        return;
      }

      // 7. 3D Camera Follow
      camera.update(dt, leftPlayer.posX, rightPlayer.posX, leftPlayer.posZ);
    } else {
      // Menu / Idle state: camera and gentle waddle
      camera.update(dt, leftPlayer.posX, rightPlayer.posX, leftPlayer.posZ);
    }
  }

  void dispatchAction(GameSide side, GameAction action) {
    if (state != EngineState.playing) return;

    final player = side == GameSide.left ? leftPlayer : rightPlayer;
    switch (action) {
      case GameAction.jump:
        player.jump();
        break;
      case GameAction.slide:
        player.slide();
        break;
      case GameAction.left:
        player.moveLeft();
        break;
      case GameAction.right:
        player.moveRight();
        break;
    }
  }

  void startGame({bool isTutorial = false}) {
    reset();
    setState(EngineState.playing);
  }

  void restartGame() {
    reset();
    setState(EngineState.playing);
  }

  void pauseGame() {
    if (state == EngineState.playing) {
      setState(EngineState.paused);
    }
  }

  void resumeGame() {
    if (state == EngineState.paused) {
      setState(EngineState.playing);
    }
  }

  void reviveGame() {
    leftPlayer.revive();
    rightPlayer.revive();
    obstacleManager.activeObstacles.clear();
    obstacleManager.spawnTimer = 3.5;
    setState(EngineState.playing);
  }

  void toggleAudio() {
    isMuted = !isMuted;
  }

  void applySkin(GameSide side, String skinId) {
    if (side == GameSide.left) {
      leftSkinId = skinId;
    } else {
      rightSkinId = skinId;
    }
  }

  void reset() {
    difficultyManager.reset();
    scoreManager.reset();
    leftPlayer.reset(0);
    rightPlayer.reset(0);
    obstacleManager.reset();
    camera.x = 0;
    camera.z = -5.8;
    camera.shake = 0;
    gameOverData = null;
    scoreData = ScoreData(score: 0, best: scoreManager.bestScore, combo: 1, speedPercent: 0.0);
  }

  void setState(EngineState newState) {
    state = newState;
    onStateChange?.call(newState);
  }

  void dispose() {
    _ticker?.dispose();
    _ticker = null;
  }
}
