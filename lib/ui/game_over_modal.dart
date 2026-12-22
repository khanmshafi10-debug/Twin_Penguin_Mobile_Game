import 'dart:math' as math;

import 'package:flutter/material.dart';

import '../game/models/game_models.dart';
import 'theme/premium_ui.dart';
import 'widgets/crashed_penguin.dart';

/// Game Over score card: dark glass with a glowing rim (gold on a new
/// record), the knocked-over penguin on a snow cloud, a gold distance panel
/// that counts up with sparkles, four coloured stat cards, a glossy PLAY
/// AGAIN button and frosted secondary buttons. Scales to any screen.
class GameOverModal extends StatefulWidget {
  final GameOverData data;
  final VoidCallback onPlayAgain;
  final VoidCallback onMainMenu;
  final VoidCallback? onShop;
  final VoidCallback? onRevive;

  /// Skin of the penguin that crashed, shown knocked over on the card.
  final String crashedSkinId;

  const GameOverModal({
    super.key,
    required this.data,
    required this.onPlayAgain,
    required this.onMainMenu,
    this.onShop,
    this.onRevive,
    this.crashedSkinId = 'character_classic',
  });

  @override
  State<GameOverModal> createState() => _GameOverModalState();
}

class _GameOverModalState extends State<GameOverModal> with TickerProviderStateMixin {
  late final AnimationController _enter =
      AnimationController(vsync: this, duration: const Duration(milliseconds: 650))..forward();
  late final AnimationController _pulse =
      AnimationController(vsync: this, duration: const Duration(milliseconds: 1400))..repeat(reverse: true);

  static const _gold = Color(0xFFFFD34D);
  static const _ice = Color(0xFF8FDFFF);

  @override
  void dispose() {
    _enter.dispose();
    _pulse.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final size = MediaQuery.sizeOf(context);
    final s = math.min(size.width / 900, size.height / 410).clamp(0.75, 1.5).toDouble();
    final record = widget.data.isNewBest;
    final rim = record ? _gold : _ice;

    final card = Container(
      width: 470 * s,
      padding: EdgeInsets.fromLTRB(20 * s, 16 * s, 20 * s, 20 * s),
      decoration: glowCard(rim: rim, scale: s, glow: record ? 0.55 : 0.35),
      child: Column(
        mainAxisSize: MainAxisSize.min,
        children: [
          _header(s, record),
          SizedBox(height: 12 * s),
          _distancePanel(s, record),
          SizedBox(height: 12 * s),
          _stats(s),
          SizedBox(height: 16 * s),
          AnimatedBuilder(
            animation: _pulse,
            builder: (context, _) => GlossyButton(
              label: 'PLAY AGAIN',
              icon: Icons.replay_rounded,
              colors: GlossyButton.orange,
              lip: GlossyButton.orangeLip,
              glow: GlossyButton.orangeGlow,
              width: double.infinity,
              height: 58,
              scale: s,
              pulse: _pulse.value,
              onTap: widget.onPlayAgain,
            ),
          ),
          SizedBox(height: 14 * s),
          Row(
            children: [
              if (widget.onShop != null) ...[
                Expanded(
                  child: SteelButton(
                    label: 'SHOP / SKINS',
                    icon: Icons.checkroom_rounded,
                    scale: s,
                    onTap: widget.onShop!,
                  ),
                ),
                SizedBox(width: 12 * s),
              ],
              Expanded(
                child: SteelButton(
                  label: 'HOME',
                  icon: Icons.home_rounded,
                  scale: s,
                  onTap: widget.onMainMenu,
                ),
              ),
            ],
          ),
        ],
      ),
    );

    return SizedBox.expand(
      child: ColoredBox(
        // Light scrim: the snowy world stays visible behind the card.
        color: const Color(0x8C04101C),
        child: SafeArea(
          child: Center(
            child: FittedBox(
              fit: BoxFit.scaleDown,
              child: Padding(
                padding: EdgeInsets.all(10 * s),
                child: FadeTransition(
                  opacity: CurvedAnimation(parent: _enter, curve: Curves.easeOut),
                  child: ScaleTransition(
                    scale: Tween(begin: 0.85, end: 1.0)
                        .animate(CurvedAnimation(parent: _enter, curve: Curves.easeOutBack)),
                    child: card,
                  ),
                ),
              ),
            ),
          ),
        ),
      ),
    );
  }

  Widget _header(double s, bool record) {
    return Row(
      children: [
        CrashedPenguin(skinId: widget.crashedSkinId, size: 92 * s, celebrate: record),
        SizedBox(width: 6 * s),
        Expanded(
          child: Column(
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              Row(
                children: [
                  Flexible(
                    child: FittedBox(
                      fit: BoxFit.scaleDown,
                      alignment: Alignment.centerLeft,
                      child: OutlinedGradientText(
                        record ? 'BRAND NEW RECORD!' : 'CRASH!',
                        fontSize: 27 * s,
                        colors: record
                            ? const [Color(0xFFFFF4BF), Color(0xFFFFD34D), Color(0xFFF59E0B)]
                            : const [Colors.white, Color(0xFFCDEFFF), Color(0xFF8FD3F5)],
                        outline: record ? const Color(0xFF6B3A00) : const Color(0xFF0B3A66),
                        outlineWidth: 4 * s,
                      ),
                    ),
                  ),
                  SizedBox(width: 8 * s),
                  Icon(
                    record ? Icons.emoji_events_rounded : Icons.ac_unit_rounded,
                    color: record ? const Color(0xFFE6E9EF) : _ice,
                    size: 28 * s,
                    shadows: const [Shadow(color: Color(0x88000000), blurRadius: 4, offset: Offset(0, 2))],
                  ),
                ],
              ),
              SizedBox(height: 6 * s),
              Text(
                widget.data.coachingTip,
                style: TextStyle(
                  color: const Color(0xFFE3EEF8),
                  fontSize: 13 * s,
                  fontWeight: FontWeight.w700,
                  height: 1.3,
                ),
              ),
            ],
          ),
        ),
      ],
    );
  }

  Widget _distancePanel(double s, bool record) {
    final border = record ? _gold : Colors.white.withValues(alpha: 0.28);
    return Container(
      width: double.infinity,
      height: 104 * s,
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(18 * s),
        gradient: const LinearGradient(
          begin: Alignment.topCenter,
          end: Alignment.bottomCenter,
          colors: [Color(0xCC3A4656), Color(0xCC1E2833)],
        ),
        border: Border.all(color: border, width: 2 * s),
        boxShadow: [
          if (record) BoxShadow(color: _gold.withValues(alpha: 0.35), blurRadius: 18 * s),
          BoxShadow(color: const Color(0x66000000), blurRadius: 8 * s, offset: Offset(0, 3 * s), spreadRadius: -2),
        ],
      ),
      child: Stack(
        children: [
          Positioned.fill(child: Sparkles(count: record ? 14 : 6, maxSize: 3.6 * s, seed: widget.data.score)),
          Center(
            child: Column(
              mainAxisSize: MainAxisSize.min,
              children: [
                Text(
                  'DISTANCE DASHED',
                  style: TextStyle(
                    color: const Color(0xFFDCE8F4),
                    fontSize: 13 * s,
                    fontWeight: FontWeight.w800,
                    letterSpacing: 1.6,
                  ),
                ),
                SizedBox(height: 4 * s),
                TweenAnimationBuilder<double>(
                  tween: Tween(begin: 0, end: widget.data.score.toDouble()),
                  duration: const Duration(milliseconds: 900),
                  curve: Curves.easeOutCubic,
                  builder: (context, v, _) => OutlinedGradientText(
                    '${v.round()}m',
                    fontSize: 48 * s,
                    colors: const [Color(0xFFFFF4BF), Color(0xFFFFD34D), Color(0xFFF59E0B)],
                    outline: const Color(0xFF6B3A00),
                    outlineWidth: 4 * s,
                  ),
                ),
              ],
            ),
          ),
        ],
      ),
    );
  }

  Widget _stats(double s) {
    final d = widget.data;
    final items = <(String, String, IconData, Color)>[
      ('BEST RECORD', '${d.bestScore}m', Icons.emoji_events_rounded, const Color(0xFFFFC93C)),
      ('MAX COMBO', 'x${d.maxCombo}', Icons.flash_on_rounded, const Color(0xFF4FA3FF)),
      ('PERFECT DUOS', '${d.perfectCount}', Icons.sync_rounded, const Color(0xFF2EC4B6)),
      ('FOOD EATEN', '${d.foodCount}', Icons.set_meal_rounded, const Color(0xFFB8C6D6)),
    ];
    return Row(
      children: [
        for (var i = 0; i < items.length; i++) ...[
          if (i > 0) SizedBox(width: 8 * s),
          Expanded(
            child: _StatCard(label: items[i].$1, value: items[i].$2, icon: items[i].$3, color: items[i].$4, scale: s),
          ),
        ],
      ],
    );
  }
}

class _StatCard extends StatelessWidget {
  final String label;
  final String value;
  final IconData icon;
  final Color color;
  final double scale;

  const _StatCard({required this.label, required this.value, required this.icon, required this.color, required this.scale});

  @override
  Widget build(BuildContext context) {
    final s = scale;
    return Container(
      height: 66 * s,
      padding: EdgeInsets.symmetric(horizontal: 6 * s, vertical: 6 * s),
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(14 * s),
        gradient: LinearGradient(
          begin: Alignment.topCenter,
          end: Alignment.bottomCenter,
          colors: [Color.lerp(const Color(0xFF2A3646), color, 0.16)!, const Color(0xFF1B2532)],
        ),
        border: Border.all(color: color.withValues(alpha: 0.85), width: 1.6 * s),
        boxShadow: [BoxShadow(color: color.withValues(alpha: 0.18), blurRadius: 8 * s)],
      ),
      child: FittedBox(
        fit: BoxFit.scaleDown,
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            Row(
              mainAxisSize: MainAxisSize.min,
              children: [
                Icon(icon, color: color, size: 14 * s),
                SizedBox(width: 4 * s),
                Text(label, style: TextStyle(color: const Color(0xFFDCE6F0), fontSize: 11 * s, fontWeight: FontWeight.w800)),
              ],
            ),
            SizedBox(height: 4 * s),
            Text(value, style: TextStyle(color: Colors.white, fontSize: 21 * s, fontWeight: FontWeight.w900)),
          ],
        ),
      ),
    );
  }
}
