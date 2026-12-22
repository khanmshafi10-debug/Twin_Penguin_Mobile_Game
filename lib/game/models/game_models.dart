/// Strongly typed enums and data models for Twin Penguin Rush.
library;

enum GameSide {
  left,
  right;

  String get key => name;
}

enum GameAction {
  jump,
  slide,
  left,
  right;

  String get key => name;
}

enum EngineState {
  boot,
  mainMenu,
  charSelect,
  tutorial,
  countdown,
  playing,
  paused,
  gameOver;

  static EngineState fromString(String? val) {
    switch (val?.toUpperCase()) {
      case 'MAIN_MENU':
        return EngineState.mainMenu;
      case 'CHAR_SELECT':
        return EngineState.charSelect;
      case 'TUTORIAL':
        return EngineState.tutorial;
      case 'COUNTDOWN':
        return EngineState.countdown;
      case 'PLAYING':
        return EngineState.playing;
      case 'PAUSED':
        return EngineState.paused;
      case 'GAME_OVER':
        return EngineState.gameOver;
      default:
        return EngineState.boot;
    }
  }
}

class ScoreData {
  final int score;
  final int best;
  final int combo;
  final double speedPercent;

  /// Penguin food collected this run (fish, krill, crab, squid, jellyfish).
  final int food;

  const ScoreData({
    required this.score,
    required this.best,
    required this.combo,
    required this.speedPercent,
    this.food = 0,
  });

  factory ScoreData.fromJson(Map<String, dynamic> json) {
    return ScoreData(
      score: (json['score'] as num?)?.toInt() ?? 0,
      best: (json['best'] as num?)?.toInt() ?? 0,
      combo: (json['combo'] as num?)?.toInt() ?? 0,
      speedPercent: (json['speedPercent'] as num?)?.toDouble() ?? 0.0,
      food: (json['food'] as num?)?.toInt() ?? 0,
    );
  }
}

/// One food pickup reported by the engine, with its screen position (0..1).
class FoodPickup {
  final double x;
  final double y;
  final String kind;
  final int tint;
  final bool gold;
  final int value;
  final int count;

  const FoodPickup({
    required this.x,
    required this.y,
    required this.kind,
    required this.tint,
    required this.gold,
    required this.value,
    required this.count,
  });

  factory FoodPickup.fromJson(Map<String, dynamic> json) {
    double unit(Object? v) => ((v as num?)?.toDouble() ?? 0.5).clamp(0.0, 1.0);
    return FoodPickup(
      x: unit(json['x']),
      y: unit(json['y']),
      kind: json['kind'] as String? ?? 'fish',
      tint: (json['tint'] as num?)?.toInt() ?? 0x9CC6E6,
      gold: json['gold'] as bool? ?? false,
      value: (json['value'] as num?)?.toInt() ?? 0,
      count: (json['count'] as num?)?.toInt() ?? 0,
    );
  }
}

class GameOverData {
  final int score;
  final int bestScore;
  final bool isNewBest;
  final int maxCombo;
  final int perfectCount;
  final String reason;
  final String side;
  final int foodCount;

  const GameOverData({
    required this.score,
    required this.bestScore,
    required this.isNewBest,
    required this.maxCombo,
    required this.perfectCount,
    required this.reason,
    required this.side,
    this.foodCount = 0,
  });

  factory GameOverData.fromJson(Map<String, dynamic> json) {
    return GameOverData(
      score: (json['score'] as num?)?.toInt() ?? 0,
      bestScore: (json['bestScore'] as num?)?.toInt() ?? 0,
      isNewBest: json['isNewBest'] as bool? ?? false,
      maxCombo: (json['maxCombo'] as num?)?.toInt() ?? 0,
      perfectCount: (json['perfectCount'] as num?)?.toInt() ?? 0,
      reason: json['reason'] as String? ?? 'collision',
      side: json['side'] as String? ?? 'left',
      foodCount: (json['food'] as num?)?.toInt() ?? 0,
    );
  }

  String get coachingTip {
    final lower = reason.toLowerCase();
    if (lower.contains('overhead') || lower.contains('branch') || lower.contains('gate')) {
      return 'Low overhead obstacle! Slide to duck underneath.';
    }
    if (lower.contains('ground') || lower.contains('rock') || lower.contains('log') || lower.contains('stump')) {
      return 'Ground hurdle ahead! Jump to leap over cleanly.';
    }
    if (lower.contains('lane') || lower.contains('fence') || lower.contains('barrier')) {
      return 'Impassable barrier! Steer left or right into an open lane.';
    }
    return 'Keep both penguins focused and react together to build combos!';
  }
}

class PenguinSkin {
  final String id;
  final String name;
  final String tag;
  final String description;
  final String glbAsset;

  /// Short character title shown under the name in the wardrobe.
  final String title;

  const PenguinSkin({
    required this.id,
    required this.name,
    required this.tag,
    required this.description,
    required this.glbAsset,
    this.title = '',
  });

  static const List<PenguinSkin> availableSkins = [
    PenguinSkin(
      id: 'character_classic',
      name: 'Classic Tuxedo',
      tag: 'DEFAULT',
      description: 'The iconic Arctic duo. Streamlined and ready to dash.',
      glbAsset: 'Classic_Penguin_Master.glb',
      title: 'Arctic Original',
    ),
    PenguinSkin(
      id: 'character_scarf',
      name: 'Cozy Wool Scarf',
      tag: 'WARM',
      description: 'Hand-knitted winter scarf with fringed tassels.',
      glbAsset: 'Scarf_Penguin.glb',
      title: 'Cozy Snow Glider',
    ),
    PenguinSkin(
      id: 'character_cool',
      name: 'Cool Shades',
      tag: 'STYLISH',
      description: 'Polarized mirror sunglasses for bright glacier slopes.',
      glbAsset: 'Cool_Penguin.glb',
      title: 'Glacier Trendsetter',
    ),
    PenguinSkin(
      id: 'character_explorer',
      name: 'Arctic Explorer',
      tag: 'ADVENTURE',
      description: 'Pith helmet and satchel for pioneering uncharted pistes.',
      glbAsset: 'Explorer_Penguin.glb',
      title: 'Peak Pioneer',
    ),
    PenguinSkin(
      id: 'character_king',
      name: 'Glacier Monarch',
      tag: 'ROYALTY',
      description: 'Golden icy crown fit for the supreme ruler of the snow.',
      glbAsset: 'King_Penguin.glb',
      title: 'Ruler of the Slopes',
    ),
    PenguinSkin(
      id: 'character_aurora',
      name: 'Aurora Glow',
      tag: 'MYSTIC',
      description: 'Violet feathers and a glowing mint beak, dyed by the northern lights.',
      glbAsset: 'Aurora_Penguin.glb',
      title: 'Northern Lights Mystic',
    ),
  ];
}
