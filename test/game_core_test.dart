import 'package:flutter_test/flutter_test.dart';
import 'package:twin_penguin_rush/game/core/player_controller.dart';
import 'package:twin_penguin_rush/game/core/difficulty_manager.dart';
import 'package:twin_penguin_rush/game/core/score_manager.dart';
import 'package:twin_penguin_rush/game/core/collision_system.dart';

void main() {
  group('PlayerController Tests', () {
    test('Left and right penguin center lanes match specifications', () {
      final leftPenguin = PlayerController(side: 'left');
      final rightPenguin = PlayerController(side: 'right');

      expect(leftPenguin.centerOffset, equals(-3.1));
      expect(rightPenguin.centerOffset, equals(3.1));
      expect(PlayerController.laneSpacing, equals(1.4));
    });

    test('Lane switching clamps properly between -1 and +1', () {
      final leftPenguin = PlayerController(side: 'left');

      // Start at center (0)
      expect(leftPenguin.currentLane, equals(0));

      // Move left to -1
      leftPenguin.moveLeft();
      expect(leftPenguin.currentLane, equals(-1));
      expect(leftPenguin.targetX, closeTo(-3.1 - 1.4, 0.001));

      // Try moving left again - should stay clamped at -1
      leftPenguin.moveLeft();
      expect(leftPenguin.currentLane, equals(-1));

      // Move right twice to reach +1
      leftPenguin.moveRight();
      expect(leftPenguin.currentLane, equals(0));
      leftPenguin.moveRight();
      expect(leftPenguin.currentLane, equals(1));
      expect(leftPenguin.targetX, closeTo(-3.1 + 1.4, 0.001));

      // Try moving right again - clamped at 1
      leftPenguin.moveRight();
      expect(leftPenguin.currentLane, equals(1));
    });

    test('Jump and Gravity physics update correctly', () {
      final player = PlayerController(side: 'left');

      expect(player.isJumping, isFalse);
      expect(player.posY, equals(0.0));

      player.jump();
      expect(player.isJumping, isTrue);
      expect(player.jumpVelocity, equals(9.8));

      // Update 0.1 seconds of physics
      player.update(0.1, 20.0);
      expect(player.posY, greaterThan(0.0));
      expect(player.jumpVelocity, closeTo(9.8 + (-30.0 * 0.1), 0.001));
    });

    test('Slide activates and counts down duration', () {
      final player = PlayerController(side: 'right');

      expect(player.isSliding, isFalse);
      player.slide();
      expect(player.isSliding, isTrue);
      expect(player.slideTimer, equals(0.75));

      // Advance by 0.5s
      player.update(0.5, 20.0);
      expect(player.isSliding, isTrue);
      expect(player.slideTimer, closeTo(0.25, 0.001));

      // Advance by another 0.3s -> slide finishes
      player.update(0.3, 20.0);
      expect(player.isSliding, isFalse);
    });
  });

  group('DifficultyManager Tests', () {
    test('Speed curve scales from 18m/s to 36m/s over 120s', () {
      final diff = DifficultyManager();

      expect(diff.getSpeed(), equals(18.0));
      expect(diff.getDifficultyTier(), equals(1));

      // Advance by 60 seconds (halfway with sine ease-out)
      diff.update(60.0);
      expect(diff.getSpeed(), closeTo(30.73, 0.1));
      expect(diff.getDifficultyTier(), equals(3));

      // Advance to 120s
      diff.update(60.0);
      expect(diff.getSpeed(), equals(36.0));
      expect(diff.getDifficultyTier(), equals(4));

      // Further time does not exceed max speed 36.0
      diff.update(30.0);
      expect(diff.getSpeed(), equals(36.0));
    });
  });

  group('ScoreManager Tests', () {
    test('Distance and combo accumulation award multipliers correctly', () {
      final scoreMgr = ScoreManager();

      expect(scoreMgr.totalScore, equals(0));
      expect(scoreMgr.combo, equals(1));

      // Add 100 meters of distance
      scoreMgr.addDistance(100.0);
      expect(scoreMgr.totalScore, equals(35)); // 100 * 0.35 = 35

      // Trigger perfect duo streak
      scoreMgr.addPerfectDuo();
      expect(scoreMgr.combo, equals(2));
      expect(scoreMgr.perfectDuoCount, equals(1));
      expect(scoreMgr.totalScore, equals(35 + (12 * 2))); // 35 + 24 = 59
    });
  });

  group('CollisionSystem Tests', () {
    test('Bounding boxes AABB intersection detects hit and miss correctly', () {
      final boxA = AABB3D(minX: -1, maxX: 1, minY: 0, maxY: 1, minZ: 0, maxZ: 2);
      final boxB = AABB3D(minX: 0, maxX: 2, minY: 0.5, maxY: 1.5, minZ: 1, maxZ: 3);
      final boxMiss = AABB3D(minX: 5, maxX: 6, minY: 0, maxY: 1, minZ: 0, maxZ: 2);

      expect(boxA.intersects(boxB), isTrue);
      expect(boxA.intersects(boxMiss), isFalse);
    });
  });
}
