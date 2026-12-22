import 'dart:math' as math;

/// DifficultyManager - Dynamically scales forward speed and pattern complexity over time.
class DifficultyManager {
  static const double baseSpeed = 18.0; // Starting running speed (units/sec)
  static const double maxSpeed = 36.0;  // Maximum speed
  double currentSpeed = 18.0;
  double elapsedTime = 0.0;

  static const double spawnIntervalMin = 2.4; // Seconds at max speed
  static const double spawnIntervalMax = 4.0; // Seconds at start

  void reset() {
    currentSpeed = baseSpeed;
    elapsedTime = 0.0;
  }

  void update(double deltaTime) {
    elapsedTime += deltaTime;
    // Smooth progress factor over 120 seconds
    final progress = math.min(elapsedTime / 120.0, 1.0);
    // Smooth ease-out speed curve
    final easedProgress = math.sin(progress * math.pi * 0.5);
    currentSpeed = baseSpeed + (maxSpeed - baseSpeed) * easedProgress;
  }

  double getSpeed() => currentSpeed;

  double getSpeedPercentage() {
    return math.min(100.0, math.max(10.0, ((currentSpeed - baseSpeed) / (maxSpeed - baseSpeed)) * 100.0));
  }

  double getSpawnInterval() {
    final progress = math.min(elapsedTime / 120.0, 1.0);
    return spawnIntervalMax - (spawnIntervalMax - spawnIntervalMin) * progress;
  }

  int getDifficultyTier() {
    if (elapsedTime < 30) return 1; // Easy: simple paired jumps/slides
    if (elapsedTime < 60) return 2; // Moderate: mixed jump+slide, single lane shift
    if (elapsedTime < 90) return 3; // Difficult: diverging lane shifts + jump/slide combos
    return 4;                       // Expert: fast mixed actions
  }
}
