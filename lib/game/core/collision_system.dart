import 'dart:math' as math;
import '../models/game_models.dart';
import 'obstacle_pattern_manager.dart';
import 'player_controller.dart';

/// 3D Axis-Aligned Bounding Box (AABB)
class AABB3D {
  double minX;
  double minY;
  double minZ;
  double maxX;
  double maxY;
  double maxZ;

  AABB3D({
    this.minX = 0,
    this.minY = 0,
    this.minZ = 0,
    this.maxX = 0,
    this.maxY = 0,
    this.maxZ = 0,
  });

  bool intersects(AABB3D other) {
    return (minX <= other.maxX && maxX >= other.minX) &&
           (minY <= other.maxY && maxY >= other.minY) &&
           (minZ <= other.maxZ && maxZ >= other.minZ);
  }

  void setCenterSize(double cx, double cy, double cz, double w, double h, double d) {
    minX = cx - w * 0.5;
    maxX = cx + w * 0.5;
    minY = cy - h * 0.5;
    maxY = cy + h * 0.5;
    minZ = cz - d * 0.5;
    maxZ = cz + d * 0.5;
  }
}

/// CollisionSystem - Exact math intersection detection matching original colliders.
class CollisionSystem {
  final AABB3D leftPenguinBox = AABB3D();
  final AABB3D rightPenguinBox = AABB3D();
  final AABB3D obstacleBox = AABB3D();

  void updatePenguinBox(AABB3D box, double px, double py, double pz, bool isSliding) {
    if (isSliding) {
      // Slide hitbox: Y from 0.0 to 0.45, depth 1.1
      box.setCenterSize(px, py + 0.22, pz, 0.75, 0.45, 1.10);
    } else {
      // Normal run / jump hitbox: Y from 0.0 to 1.10, depth 0.75
      box.setCenterSize(px, py + 0.55, pz, 0.75, 1.10, 0.75);
    }
  }

  void updateObstacleBox(AABB3D box, ObstacleType type, double ox, double oz) {
    switch (type) {
      case ObstacleType.ground:
        // Low obstacle on ground (requires Jump): Y 0.0 to 0.68
        box.setCenterSize(ox, 0.34, oz, 1.30, 0.68, 0.80);
        break;

      case ObstacleType.overhead:
        // High beam / icicles (requires Slide): Y 0.52 to 2.20
        box.setCenterSize(ox, 1.36, oz, 1.50, 1.68, 0.70);
        break;

      case ObstacleType.lane:
        // Full height block (requires Lane Shift): Y 0.0 to 3.00
        box.setCenterSize(ox, 1.50, oz, 1.20, 3.00, 1.00);
        break;
    }
  }

  static String getCrashTip(String side, ObstacleType type) {
    switch (type) {
      case ObstacleType.ground:
        return 'Your $side penguin tripped on an icy log. Jump to leap over it!';
      case ObstacleType.overhead:
        return 'Your $side penguin bumped a low ice arch. Slide to duck under it!';
      case ObstacleType.lane:
        return 'Your $side penguin ran into a barrier. Steer left or right into an open lane!';
    }
  }

  GameOverData? checkCollisions({
    required PlayerController leftPlayer,
    required PlayerController rightPlayer,
    required List<ObstacleEntity> obstacles,
    required int totalScore,
    required int bestScore,
    required int maxCombo,
    required int perfectCount,
  }) {
    updatePenguinBox(leftPenguinBox, leftPlayer.posX, leftPlayer.posY, leftPlayer.posZ, leftPlayer.isSliding);
    updatePenguinBox(rightPenguinBox, rightPlayer.posX, rightPlayer.posY, rightPlayer.posZ, rightPlayer.isSliding);

    for (final obs in obstacles) {
      if (obs.isHit) continue;
      // Fast Z distance rejection
      if ((obs.z - leftPlayer.posZ).abs() > 3.0) continue;

      updateObstacleBox(obstacleBox, obs.type, obs.x, obs.z);

      if (obs.side == 'left' && leftPenguinBox.intersects(obstacleBox)) {
        obs.isHit = true;
        return GameOverData(
          score: totalScore,
          bestScore: math.max(totalScore, bestScore),
          isNewBest: totalScore > bestScore,
          maxCombo: maxCombo,
          perfectCount: perfectCount,
          reason: getCrashTip('Cyan (Left)', obs.type),
          side: 'left',
        );
      }

      if (obs.side == 'right' && rightPenguinBox.intersects(obstacleBox)) {
        obs.isHit = true;
        return GameOverData(
          score: totalScore,
          bestScore: math.max(totalScore, bestScore),
          isNewBest: totalScore > bestScore,
          maxCombo: maxCombo,
          perfectCount: perfectCount,
          reason: getCrashTip('Orange (Right)', obs.type),
          side: 'right',
        );
      }
    }
    return null;
  }
}
