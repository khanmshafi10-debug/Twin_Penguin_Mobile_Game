import 'package:flutter/material.dart';
import '../game/models/game_models.dart';
import 'theme/game_theme.dart';

/// In-game Heads-Up Display (HUD) showing distance, combo streak, and speed.
class HudOverlay extends StatelessWidget {
  final ScoreData scoreData;
  final VoidCallback onPause;
  final VoidCallback onToggleAudio;
  final bool isMuted;

  /// Key of the food counter, the landing spot for flying food icons.
  final GlobalKey? foodKey;

  /// Food shown on the counter; trails the real count while icons fly in.
  final int? displayedFood;

  const HudOverlay({
    super.key,
    required this.scoreData,
    required this.onPause,
    required this.onToggleAudio,
    required this.isMuted,
    this.foodKey,
    this.displayedFood,
  });

  @override
  Widget build(BuildContext context) {
    return Positioned(
      top: 0,
      left: 0,
      right: 0,
      child: SafeArea(
        minimum: const EdgeInsets.symmetric(horizontal: 16),
        child: Padding(
          padding: const EdgeInsets.symmetric(horizontal: 22, vertical: 10),
          // Scale the whole bar with the screen (smaller on compact phones,
          // larger on tablets) while keeping its ends pinned to the edges.
          child: LayoutBuilder(builder: (context, constraints) {
          final scale = (MediaQuery.sizeOf(context).shortestSide / 411).clamp(0.8, 1.4).toDouble();
          return FittedBox(
          fit: BoxFit.fitWidth,
          alignment: Alignment.topCenter,
          child: SizedBox(
          width: constraints.maxWidth / scale,
          child: Row(
            mainAxisAlignment: MainAxisAlignment.spaceBetween,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              // Left: Pause, Audio, Food. Left and right groups share the free
              // space equally (keeps the distance centred) and shrink to fit.
              Expanded(
                child: FittedBox(
                fit: BoxFit.scaleDown,
                alignment: Alignment.centerLeft,
                child: Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  _FrostedIconButton(
                    icon: Icons.pause_rounded,
                    onPressed: onPause,
                  ),
                  const SizedBox(width: 8),
                  _FrostedIconButton(
                    icon: isMuted ? Icons.volume_off_rounded : Icons.volume_up_rounded,
                    onPressed: onToggleAudio,
                  ),
                  const SizedBox(width: 10),
                  _FoodCounter(key: foodKey, count: displayedFood ?? scoreData.food),
                ],
              ),
                ),
              ),
              const SizedBox(width: 8),

              // Center: Distance Counter & Combo Badge
              Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Container(
                    padding: const EdgeInsets.symmetric(horizontal: 20, vertical: 6),
                    decoration: BoxDecoration(
                      color: GameTheme.deepNavy.withValues(alpha: 0.85),
                      borderRadius: BorderRadius.circular(20),
                      border: Border.all(color: Colors.white.withValues(alpha: 0.35), width: 1.5),
                      boxShadow: const [
                        BoxShadow(
                          color: Color(0x55000000),
                          blurRadius: 10,
                          offset: Offset(0, 4),
                        ),
                      ],
                    ),
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        const Icon(Icons.snowboarding_rounded, color: GameTheme.iceGlacier, size: 20),
                        const SizedBox(width: 8),
                        Text(
                          '${scoreData.score}m',
                          style: const TextStyle(
                            color: Colors.white,
                            fontSize: 22,
                            fontWeight: FontWeight.w900,
                            letterSpacing: 1.0,
                          ),
                        ),
                      ],
                    ),
                  ),
                  if (scoreData.combo > 1) ...[
                    const SizedBox(height: 6),
                    AnimatedContainer(
                      duration: const Duration(milliseconds: 200),
                      padding: const EdgeInsets.symmetric(horizontal: 12, vertical: 4),
                      decoration: BoxDecoration(
                        gradient: const LinearGradient(
                          colors: [GameTheme.gold, GameTheme.goldDark],
                        ),
                        borderRadius: BorderRadius.circular(12),
                        boxShadow: const [
                          BoxShadow(
                            color: Color(0x66FFB703),
                            blurRadius: 8,
                            offset: Offset(0, 2),
                          ),
                        ],
                      ),
                      child: Text(
                        'x${scoreData.combo} PERFECT DUO!',
                        style: const TextStyle(
                          color: Color(0xFF14242F),
                          fontSize: 12,
                          fontWeight: FontWeight.w900,
                          letterSpacing: 0.5,
                        ),
                      ),
                    ),
                  ],
                ],
              ),

              const SizedBox(width: 8),
              // Right: Best Distance Pill
              Expanded(
                child: FittedBox(
                fit: BoxFit.scaleDown,
                alignment: Alignment.centerRight,
                child: Container(
                padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 6),
                decoration: BoxDecoration(
                  color: GameTheme.surfaceNavy.withValues(alpha: 0.8),
                  borderRadius: BorderRadius.circular(16),
                  border: Border.all(color: GameTheme.gold.withValues(alpha: 0.4), width: 1.2),
                ),
                child: Row(
                  mainAxisSize: MainAxisSize.min,
                  children: [
                    const Icon(Icons.emoji_events_rounded, color: GameTheme.gold, size: 16),
                    const SizedBox(width: 6),
                    Text(
                      'BEST: ${scoreData.best}m',
                      style: const TextStyle(
                        color: Colors.white,
                        fontSize: 12,
                        fontWeight: FontWeight.w800,
                      ),
                    ),
                  ],
                ),
              ),
                ),
              ),
            ],
          ),
          ),
          );
          }),
        ),
      ),
    );
  }
}

class _FrostedIconButton extends StatelessWidget {
  final IconData icon;
  final VoidCallback onPressed;

  const _FrostedIconButton({
    required this.icon,
    required this.onPressed,
  });

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: onPressed,
      child: Container(
        width: 40,
        height: 40,
        decoration: BoxDecoration(
          color: GameTheme.deepNavy.withValues(alpha: 0.85),
          borderRadius: BorderRadius.circular(12),
          border: Border.all(color: Colors.white.withValues(alpha: 0.35), width: 1.5),
        ),
        child: Icon(icon, color: Colors.white, size: 22),
      ),
    );
  }
}

/// Food collected this run: the game's "coin" counter. Pops when it grows.
class _FoodCounter extends StatelessWidget {
  final int count;
  const _FoodCounter({super.key, required this.count});

  @override
  Widget build(BuildContext context) {
    return Semantics(
      label: 'Food collected: $count',
      child: TweenAnimationBuilder<double>(
        key: ValueKey(count),
        tween: Tween(begin: count > 0 ? 1.18 : 1.0, end: 1.0),
        duration: const Duration(milliseconds: 260),
        curve: Curves.easeOutBack,
        builder: (context, scale, child) => Transform.scale(scale: scale, child: child),
        child: Container(
        height: 40,
        padding: const EdgeInsets.fromLTRB(8, 0, 14, 0),
        decoration: BoxDecoration(
          color: GameTheme.deepNavy.withValues(alpha: 0.82),
          borderRadius: BorderRadius.circular(20),
          border: Border.all(color: const Color(0xFF7FD3F7).withValues(alpha: 0.6), width: 1.5),
          boxShadow: const [BoxShadow(color: Color(0x337FD3F7), blurRadius: 10)],
        ),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Container(
              width: 26,
              height: 26,
              decoration: const BoxDecoration(
                shape: BoxShape.circle,
                gradient: LinearGradient(colors: [Color(0xFF9CC6E6), Color(0xFF4F8FBF)]),
              ),
              child: const Icon(Icons.set_meal_rounded, color: Colors.white, size: 16),
            ),
            const SizedBox(width: 8),
            // The new number rolls up from below as each food lands.
            AnimatedSwitcher(
              duration: const Duration(milliseconds: 220),
              transitionBuilder: (child, anim) => ClipRect(
                child: SlideTransition(
                  position: Tween(begin: const Offset(0, 0.9), end: Offset.zero)
                      .animate(CurvedAnimation(parent: anim, curve: Curves.easeOutBack)),
                  child: FadeTransition(opacity: anim, child: child),
                ),
              ),
              layoutBuilder: (current, previous) => Stack(
                alignment: Alignment.centerLeft,
                children: [...previous, ?current],
              ),
              child: Text(
                '$count',
                key: ValueKey(count),
                style: const TextStyle(color: Colors.white, fontSize: 17, fontWeight: FontWeight.w900),
              ),
            ),
          ],
        ),
      ),
      ),
    );
  }
}
