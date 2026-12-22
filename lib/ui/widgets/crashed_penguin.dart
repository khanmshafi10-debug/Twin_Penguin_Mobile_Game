import 'dart:math' as math;

import 'package:flutter/material.dart';

import '../theme/game_theme.dart';

/// Animated "knocked over" penguin for the Game Over card.
///
/// Uses the crashed penguin's own skin render: it drops in, bounces, tips
/// over with a squash, kicks up a snow puff, then wobbles while dizzy stars
/// circle its head. Everything is sized from [size], and motion is skipped
/// when the device asks for reduced animations.
class CrashedPenguin extends StatefulWidget {
  final String skinId;
  final double size;

  /// Gold sparkle stars for a new record instead of the dizzy ones.
  final bool celebrate;

  const CrashedPenguin({
    super.key,
    required this.skinId,
    required this.size,
    this.celebrate = false,
  });

  static String imageFor(String skinId) => 'assets/game/images/skins/$skinId.png';

  @override
  State<CrashedPenguin> createState() => _CrashedPenguinState();
}

class _CrashedPenguinState extends State<CrashedPenguin> with TickerProviderStateMixin {
  late final AnimationController _drop =
      AnimationController(vsync: this, duration: const Duration(milliseconds: 950))..forward();
  late final AnimationController _loop =
      AnimationController(vsync: this, duration: const Duration(milliseconds: 1700))..repeat();

  @override
  void dispose() {
    _drop.dispose();
    _loop.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final still = MediaQuery.maybeDisableAnimationsOf(context) ?? false;
    final s = widget.size;
    final box = s * 1.3;

    return Semantics(
      image: true,
      label: widget.celebrate ? 'Penguin celebrating a new record' : 'Crashed penguin',
      child: SizedBox(
        width: box,
        height: box,
        child: AnimatedBuilder(
          animation: Listenable.merge([_drop, _loop]),
          builder: (context, _) {
            final t = still ? 1.0 : _drop.value;
            final loop = still ? 0.25 : _loop.value;

            // Drop in from above with a bounce, then tip over.
            final land = Curves.bounceOut.transform(t);
            final dy = (1 - land) * -s * 0.9;
            final tip = Curves.easeOutBack.transform(((t - 0.35) / 0.65).clamp(0.0, 1.0));
            final wobble = math.sin(loop * math.pi * 2) * 0.06 * tip;
            final angle = widget.celebrate ? wobble * 1.5 : -0.5 * tip + wobble;
            // Squash on each bounce impact.
            final impact = (1 - t) * math.max(0.0, math.sin(t * math.pi * 3));
            final squash = 1 + 0.18 * impact;

            final penguinLeft = (box - s) / 2;
            final groundY = box - s * 0.1;
            final children = <Widget>[
              // Fluffy snow cloud the penguin lands on.
              Positioned(
                left: box / 2 - s * 0.6,
                top: groundY - s * 0.2,
                child: Opacity(
                  opacity: (0.35 + 0.65 * land).clamp(0.0, 1.0),
                  child: SizedBox(
                    width: s * 1.2,
                    height: s * 0.36,
                    child: Stack(
                      clipBehavior: Clip.none,
                      children: [
                        for (final (x, y, r) in const [
                          (0.06, 0.38, 0.17), (0.24, 0.18, 0.22), (0.46, 0.08, 0.26),
                          (0.68, 0.2, 0.21), (0.86, 0.4, 0.16), (0.42, 0.42, 0.22),
                        ])
                          Positioned(
                            left: s * 1.2 * x - s * r,
                            top: s * 0.36 * y - s * r * 0.6,
                            child: Container(
                              width: s * r * 2,
                              height: s * r * 2,
                              decoration: BoxDecoration(
                                shape: BoxShape.circle,
                                gradient: const RadialGradient(
                                  center: Alignment(-0.3, -0.4),
                                  colors: [Colors.white, Color(0xFFDDEBFA)],
                                ),
                                boxShadow: [
                                  BoxShadow(color: const Color(0x55203A5C), blurRadius: s * 0.08, offset: Offset(0, s * 0.03)),
                                ],
                              ),
                            ),
                          ),
                      ],
                    ),
                  ),
                ),
              ),
              Positioned(
                left: penguinLeft,
                top: groundY - s,
                child: Transform.translate(
                  offset: Offset(0, dy),
                  child: Transform.rotate(
                    angle: angle,
                    alignment: const Alignment(0, 0.9),
                    child: Transform.scale(
                      scaleX: squash,
                      scaleY: 2 - squash,
                      alignment: Alignment.bottomCenter,
                      child: Image.asset(
                        CrashedPenguin.imageFor(widget.skinId),
                        width: s,
                        height: s,
                        fit: BoxFit.contain,
                        filterQuality: FilterQuality.medium,
                        errorBuilder: (context, error, stack) => Icon(
                          Icons.ac_unit_rounded,
                          size: s * 0.7,
                          color: GameTheme.iceGlacier,
                        ),
                      ),
                    ),
                  ),
                ),
              ),
            ];

            // Snow puff burst on the first impact.
            final puff = ((t - 0.3) / 0.45).clamp(0.0, 1.0);
            if (puff > 0 && puff < 1) {
              for (var i = 0; i < 7; i++) {
                final a = math.pi + (i / 6) * math.pi; // fan out upward
                final dist = s * (0.25 + 0.4 * puff);
                final r = s * (0.07 + 0.03 * (i % 3)) * (1 - puff * 0.4);
                children.add(Positioned(
                  left: box / 2 + math.cos(a) * dist - r,
                  top: groundY + math.sin(a) * dist * 0.5 - r,
                  child: Opacity(
                    opacity: (1 - puff).clamp(0.0, 1.0),
                    child: Container(
                      width: r * 2,
                      height: r * 2,
                      decoration: const BoxDecoration(color: Colors.white, shape: BoxShape.circle),
                    ),
                  ),
                ));
              }
            }

            // Stars orbiting the (tipped) head.
            final starsIn = ((t - 0.55) / 0.3).clamp(0.0, 1.0);
            if (starsIn > 0) {
              final cx = box / 2 - (widget.celebrate ? 0 : s * 0.2 * tip);
              final cy = groundY - s * (widget.celebrate ? 1.02 : 0.92);
              for (var i = 0; i < 3; i++) {
                final a = loop * math.pi * 2 + i * math.pi * 2 / 3;
                final depth = (math.sin(a) + 1) / 2; // 0 back .. 1 front
                final starSize = s * 0.17 * (0.7 + 0.3 * depth);
                children.add(Positioned(
                  left: cx + math.cos(a) * s * 0.3 - starSize / 2,
                  top: cy + math.sin(a) * s * 0.09 - starSize / 2,
                  child: Opacity(
                    opacity: starsIn * (0.55 + 0.45 * depth),
                    child: Icon(
                      Icons.star_rounded,
                      size: starSize,
                      color: widget.celebrate ? GameTheme.gold : const Color(0xFFFFE066),
                      shadows: const [Shadow(color: Color(0x88000000), blurRadius: 4)],
                    ),
                  ),
                ));
              }
            }

            return Stack(clipBehavior: Clip.none, children: children);
          },
        ),
      ),
    );
  }
}
