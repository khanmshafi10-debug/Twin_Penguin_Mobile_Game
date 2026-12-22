import 'package:flutter/material.dart';
import '../core/player_controller.dart';
import '../core/obstacle_pattern_manager.dart';
import '../render/track_3d_renderer.dart';
import '../render/alpine_scenery_renderer.dart';
import '../render/obstacle_3d_renderer.dart';
import '../render/penguin_3d_renderer.dart';
import 'camera3d.dart';

/// 100% Native Flutter 3D Game Viewport.
/// Renders 60-120 FPS directly on Flutter's Skia/Impeller GPU canvas with zero WebView.
class GameViewport extends StatelessWidget {
  final Camera3D camera;
  final PlayerController leftPlayer;
  final PlayerController rightPlayer;
  final ObstaclePatternManager obstacleManager;
  final String leftSkinId;
  final String rightSkinId;
  final double gameTime;

  const GameViewport({
    super.key,
    required this.camera,
    required this.leftPlayer,
    required this.rightPlayer,
    required this.obstacleManager,
    required this.leftSkinId,
    required this.rightSkinId,
    required this.gameTime,
  });

  @override
  Widget build(BuildContext context) {
    return RepaintBoundary(
      child: CustomPaint(
        size: Size.infinite,
        painter: _GameWorldPainter(
          camera: camera,
          leftPlayer: leftPlayer,
          rightPlayer: rightPlayer,
          obstacleManager: obstacleManager,
          leftSkinId: leftSkinId,
          rightSkinId: rightSkinId,
          gameTime: gameTime,
        ),
      ),
    );
  }
}

class _GameWorldPainter extends CustomPainter {
  final Camera3D camera;
  final PlayerController leftPlayer;
  final PlayerController rightPlayer;
  final ObstaclePatternManager obstacleManager;
  final String leftSkinId;
  final String rightSkinId;
  final double gameTime;

  static final Track3DRenderer _trackRenderer = Track3DRenderer();
  static final AlpineSceneryRenderer _sceneryRenderer = AlpineSceneryRenderer();
  static final Obstacle3DRenderer _obstacleRenderer = Obstacle3DRenderer();
  static final Penguin3DRenderer _penguinRenderer = Penguin3DRenderer();

  _GameWorldPainter({
    required this.camera,
    required this.leftPlayer,
    required this.rightPlayer,
    required this.obstacleManager,
    required this.leftSkinId,
    required this.rightSkinId,
    required this.gameTime,
  });

  @override
  void paint(Canvas canvas, Size size) {
    final playerZ = leftPlayer.posZ;

    // 1. Draw Sky, Mountains, and 3D Track
    _trackRenderer.render(canvas, size, camera, playerZ);

    // 2. Draw Alpine Scenery (Chalets, ski lifts, trees, snow cannons, snowfall)
    _sceneryRenderer.render(canvas, size, camera, playerZ, gameTime);

    // 3. Render 3D Obstacles and Penguins with Depth Sorting (Far to Near)
    // Collect active entities with their Z distance
    final activeObstacles = obstacleManager.activeObstacles
        .where((obs) => obs.z > camera.z && obs.z < camera.z + 75.0)
        .toList();

    // Sort entities descending by Z (furthest drawn first, nearest drawn last)
    activeObstacles.sort((a, b) => b.z.compareTo(a.z));

    bool penguinsRendered = false;

    for (final obs in activeObstacles) {
      // If obstacle is nearer than players and players haven't been drawn yet, draw players first
      if (!penguinsRendered && obs.z < playerZ) {
        _renderPenguins(canvas, size);
        penguinsRendered = true;
      }
      _obstacleRenderer.render(canvas, size, camera, obs);
    }

    // Ensure penguins are rendered if all obstacles were further ahead
    if (!penguinsRendered) {
      _renderPenguins(canvas, size);
    }
  }

  void _renderPenguins(Canvas canvas, Size size) {
    // Left Penguin (Cyan)
    _penguinRenderer.render(
      canvas,
      size,
      camera,
      leftPlayer,
      const Color(0xFF00B4D8),
      leftSkinId,
      gameTime,
    );

    // Right Penguin (Orange)
    _penguinRenderer.render(
      canvas,
      size,
      camera,
      rightPlayer,
      const Color(0xFFFF7B00),
      rightSkinId,
      gameTime,
    );
  }

  @override
  bool shouldRepaint(covariant _GameWorldPainter oldDelegate) => true;
}
