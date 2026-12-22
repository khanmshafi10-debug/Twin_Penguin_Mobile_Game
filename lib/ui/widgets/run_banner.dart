import 'package:flutter/material.dart';

import '../theme/premium_ui.dart';

/// What a run banner says: a set piece coming up (swim / rope swing) or a
/// new world reached.
class RunBannerData {
  final int id;
  final String title;
  final String subtitle;
  final String? emoji;
  final IconData? icon;
  final List<Color> colors;
  final Color accent;

  const RunBannerData({
    required this.id,
    required this.title,
    required this.subtitle,
    required this.colors,
    required this.accent,
    this.emoji,
    this.icon,
  });

  factory RunBannerData.section(int id, String kind) {
    if (kind == 'rope') {
      return RunBannerData(
        id: id,
        title: 'ROPE SWING!',
        subtitle: 'HOLD ON & GRAB THE FISH',
        icon: Icons.terrain_rounded,
        colors: const [Color(0xFFFFF6D8), Color(0xFFFFC44B), Color(0xFFFF8A2B)],
        accent: const Color(0xFFFFA63D),
      );
    }
    return RunBannerData(
      id: id,
      title: 'SWIM!',
      subtitle: 'JUMP LOGS  ·  DIVE UNDER  ·  DODGE ROCKS',
      icon: Icons.pool_rounded,
      colors: const [Color(0xFFE8FBFF), Color(0xFF5FD8FF), Color(0xFF1E8FD6)],
      accent: const Color(0xFF3FC7E8),
    );
  }

  factory RunBannerData.world(int id, String banner, String emoji) => RunBannerData(
        id: id,
        title: banner.toUpperCase(),
        subtitle: 'NEW WORLD',
        emoji: emoji.isEmpty ? null : emoji,
        colors: const [Color(0xFFFFFFFF), Color(0xFFDFF7C9), Color(0xFF8BD66B)],
        accent: const Color(0xFF7BD389),
      );
}

/// Pops in under the HUD, holds, and fades out (the parent removes it).
class RunBanner extends StatelessWidget {
  final RunBannerData? data;

  const RunBanner({super.key, required this.data});

  @override
  Widget build(BuildContext context) {
    final size = MediaQuery.sizeOf(context);
    final s = (size.shortestSide / 400).clamp(0.75, 1.3);
    return IgnorePointer(
      child: Align(
        alignment: Alignment.topCenter,
        child: Padding(
          padding: EdgeInsets.only(top: 62 * s),
          child: AnimatedSwitcher(
            duration: const Duration(milliseconds: 260),
            switchInCurve: Curves.easeOutBack,
            switchOutCurve: Curves.easeIn,
            transitionBuilder: (child, anim) => FadeTransition(
              opacity: anim,
              child: ScaleTransition(scale: Tween(begin: .7, end: 1.0).animate(anim), child: child),
            ),
            child: data == null
                ? const SizedBox.shrink(key: ValueKey('none'))
                : ConstrainedBox(
                    key: ValueKey(data!.id),
                    constraints: BoxConstraints(maxWidth: size.width * .8),
                    child: FittedBox(fit: BoxFit.scaleDown, child: _pill(data!, s)),
                  ),
          ),
        ),
      ),
    );
  }

  Widget _pill(RunBannerData d, double s) {
    return Container(
      padding: EdgeInsets.fromLTRB(12 * s, 8 * s, 20 * s, 8 * s),
      decoration: BoxDecoration(
        borderRadius: BorderRadius.circular(40 * s),
        gradient: LinearGradient(
          colors: [const Color(0xE6102538), const Color(0xE6081826)],
          begin: Alignment.topCenter,
          end: Alignment.bottomCenter,
        ),
        border: Border.all(color: d.accent.withValues(alpha: .9), width: 2 * s),
        boxShadow: [
          BoxShadow(color: d.accent.withValues(alpha: .45), blurRadius: 22 * s, spreadRadius: 1 * s),
          BoxShadow(color: Colors.black.withValues(alpha: .35), blurRadius: 10 * s, offset: Offset(0, 4 * s)),
        ],
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Container(
            width: 40 * s,
            height: 40 * s,
            alignment: Alignment.center,
            decoration: BoxDecoration(
              shape: BoxShape.circle,
              gradient: RadialGradient(colors: [d.accent, d.accent.withValues(alpha: .55)]),
            ),
            child: d.emoji != null
                ? Text(d.emoji!, style: TextStyle(fontSize: 22 * s))
                : Icon(d.icon ?? Icons.star_rounded, color: Colors.white, size: 26 * s),
          ),
          SizedBox(width: 12 * s),
          Column(
            mainAxisSize: MainAxisSize.min,
            crossAxisAlignment: CrossAxisAlignment.start,
            children: [
              OutlinedGradientText(
                d.title,
                fontSize: 26 * s,
                colors: d.colors,
                outline: const Color(0xFF0B2A44),
                outlineWidth: 4 * s,
                align: TextAlign.left,
              ),
              SizedBox(height: 3 * s),
              Text(
                d.subtitle,
                style: TextStyle(
                  color: Colors.white.withValues(alpha: .88),
                  fontSize: 11.5 * s,
                  fontWeight: FontWeight.w800,
                  letterSpacing: 1.2,
                ),
              ),
            ],
          ),
        ],
      ),
    );
  }
}
