/// ScoreManager - Tracks distance, Perfect Duo combos, streak bonuses, and high score.
class ScoreManager {
  double distance = 0.0;
  int bonusPoints = 0;
  int combo = 1;
  int maxCombo = 1;
  int perfectDuoCount = 0;
  int bestScore = 0;

  void reset() {
    distance = 0.0;
    bonusPoints = 0;
    combo = 1;
    maxCombo = 1;
    perfectDuoCount = 0;
  }

  void addDistance(double meters) {
    distance += meters * 0.35;
  }

  void addSingleAvoidance() {
    bonusPoints += 3 * combo;
  }

  void addPerfectDuo() {
    combo++;
    if (combo > maxCombo) {
      maxCombo = combo;
    }
    perfectDuoCount++;
    bonusPoints += 12 * combo;
  }

  void resetCombo() {
    combo = 1;
  }

  int get totalScore => (distance + bonusPoints).floor();
}
