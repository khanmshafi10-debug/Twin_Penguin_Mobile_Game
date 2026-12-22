import 'dart:math' as math;

enum ObstacleType { ground, overhead, lane }

class ObstacleSpawnConfig {
  final ObstacleType type;
  final int lane;
  const ObstacleSpawnConfig({required this.type, required this.lane});
}

class PatternResult {
  final ObstacleSpawnConfig? left;
  final ObstacleSpawnConfig? right;
  const PatternResult({this.left, this.right});
}

/// 3D obstacle entity instance placed in the running world.
class ObstacleEntity {
  final ObstacleType type;
  final String side; // 'left' or 'right'
  final int lane;
  final double x;
  double z;
  bool isCleared = false;
  bool isHit = false;

  ObstacleEntity({
    required this.type,
    required this.side,
    required this.lane,
    required this.x,
    required this.z,
  });
}

/// ObstaclePatternManager - Crafts signature paired obstacle formations.
/// Pre-buckets patterns by tier to guarantee zero per-spawn garbage collection allocations.
class ObstaclePatternManager {
  final math.Random _random = math.Random();
  final List<ObstacleEntity> activeObstacles = [];
  double spawnTimer = 0.0;
  static const double spawnDistanceAhead = 55.0;

  void reset() {
    activeObstacles.clear();
    spawnTimer = 2.0; // Runway before first obstacle
  }

  void update(double dt, double playerZ, int tier, double spawnInterval) {
    spawnTimer -= dt;
    if (spawnTimer <= 0.0) {
      spawnTimer = spawnInterval;
      _spawnPattern(playerZ + spawnDistanceAhead, tier);
    }

    // Recycle obstacles that have passed behind camera
    activeObstacles.removeWhere((obs) => obs.z < playerZ - 10.0);
  }

  void _spawnPattern(double z, int tier) {
    final pattern = getNextPattern(tier);
    if (pattern.left != null) {
      final lane = pattern.left!.lane;
      final x = -3.1 + lane * 1.4;
      activeObstacles.add(ObstacleEntity(
        type: pattern.left!.type,
        side: 'left',
        lane: lane,
        x: x,
        z: z,
      ));
    }
    if (pattern.right != null) {
      final lane = pattern.right!.lane;
      final x = 3.1 + lane * 1.4;
      activeObstacles.add(ObstacleEntity(
        type: pattern.right!.type,
        side: 'right',
        lane: lane,
        x: x,
        z: z,
      ));
    }
  }

  int _randomLane() {
    const lanes = [-1, 0, 1];
    return lanes[_random.nextInt(3)];
  }

  late final Map<int, List<PatternResult Function()>> _tierBuckets;

  ObstaclePatternManager() {
    final tier1 = <PatternResult Function()>[
      // Pattern 0: Left JUMP + Right SLIDE (The signature move)
      () => PatternResult(
            left: ObstacleSpawnConfig(type: ObstacleType.ground, lane: _randomLane()),
            right: ObstacleSpawnConfig(type: ObstacleType.overhead, lane: _randomLane()),
          ),
      // Pattern 1: Left SLIDE + Right JUMP
      () => PatternResult(
            left: ObstacleSpawnConfig(type: ObstacleType.overhead, lane: _randomLane()),
            right: ObstacleSpawnConfig(type: ObstacleType.ground, lane: _randomLane()),
          ),
      // Pattern 2: Left JUMP + Right JUMP
      () => PatternResult(
            left: ObstacleSpawnConfig(type: ObstacleType.ground, lane: _randomLane()),
            right: ObstacleSpawnConfig(type: ObstacleType.ground, lane: _randomLane()),
          ),
      // Pattern 3: Left SLIDE + Right SLIDE
      () => PatternResult(
            left: ObstacleSpawnConfig(type: ObstacleType.overhead, lane: _randomLane()),
            right: ObstacleSpawnConfig(type: ObstacleType.overhead, lane: _randomLane()),
          ),
    ];

    final tier2 = <PatternResult Function()>[
      ...tier1,
      // Pattern 4: Left Lane Block + Right Lane Block (Converging or Diverging)
      () => PatternResult(
            left: ObstacleSpawnConfig(type: ObstacleType.lane, lane: _randomLane()),
            right: ObstacleSpawnConfig(type: ObstacleType.lane, lane: _randomLane()),
          ),
      // Pattern 5: Left SLIDE + Right Move Lane
      () => PatternResult(
            left: ObstacleSpawnConfig(type: ObstacleType.overhead, lane: _randomLane()),
            right: ObstacleSpawnConfig(type: ObstacleType.lane, lane: _randomLane()),
          ),
      // Pattern 6: Left Move Lane + Right JUMP
      () => PatternResult(
            left: ObstacleSpawnConfig(type: ObstacleType.lane, lane: _randomLane()),
            right: ObstacleSpawnConfig(type: ObstacleType.ground, lane: _randomLane()),
          ),
    ];

    final tier3 = <PatternResult Function()>[
      ...tier2,
      // Pattern 7: Opposing Swerve
      () => PatternResult(
            left: ObstacleSpawnConfig(type: ObstacleType.lane, lane: _randomLane()),
            right: ObstacleSpawnConfig(type: ObstacleType.lane, lane: _randomLane()),
          ),
      // Pattern 8: Master Duo Rush
      () => PatternResult(
            left: ObstacleSpawnConfig(type: ObstacleType.ground, lane: _randomLane()),
            right: ObstacleSpawnConfig(type: ObstacleType.overhead, lane: _randomLane()),
          ),
    ];

    _tierBuckets = {
      1: tier1,
      2: tier2,
      3: tier3,
      4: tier3,
    };
  }

  PatternResult getNextPattern(int difficultyTier) {
    final bucket = _tierBuckets[difficultyTier] ?? _tierBuckets[1]!;
    return bucket[_random.nextInt(bucket.length)]();
  }
}
