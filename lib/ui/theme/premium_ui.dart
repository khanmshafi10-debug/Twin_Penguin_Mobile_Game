import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

/// Shared "premium" building blocks for the menus: glossy candy buttons,
/// frosted steel buttons, glowing glass cards, outlined gradient titles and
/// twinkling sparkles. Everything takes a [scale] so screens stay responsive.

/// Gradient-filled text with a solid outline and drop shadow, the carved
/// ice / gold look of the titles.
class OutlinedGradientText extends StatelessWidget {
  final String text;
  final double fontSize;
  final List<Color> colors;
  final List<double>? stops;
  final Color outline;
  final double outlineWidth;
  final double letterSpacing;
  final TextAlign align;

  const OutlinedGradientText(
    this.text, {
    super.key,
    required this.fontSize,
    required this.colors,
    this.stops,
    this.outline = const Color(0xFF0B3A66),
    this.outlineWidth = 4,
    this.letterSpacing = 1,
    this.align = TextAlign.center,
  });

  @override
  Widget build(BuildContext context) {
    final base = TextStyle(
      fontSize: fontSize,
      fontWeight: FontWeight.w900,
      letterSpacing: letterSpacing,
      height: 1.0,
    );
    return Stack(
      children: [
        // Outline + shadow layer (hidden from screen readers: same words).
        ExcludeSemantics(
          child: Text(
          text,
          textAlign: align,
          style: base.copyWith(
            foreground: Paint()
              ..style = PaintingStyle.stroke
              ..strokeWidth = outlineWidth
              ..strokeJoin = StrokeJoin.round
              ..color = outline,
            shadows: [Shadow(color: const Color(0x99000000), offset: Offset(0, fontSize * 0.08), blurRadius: fontSize * 0.12)],
          ),
        ),
        ),
        // Gradient fill layer.
        ShaderMask(
          blendMode: BlendMode.srcIn,
          shaderCallback: (rect) => LinearGradient(
            begin: Alignment.topCenter,
            end: Alignment.bottomCenter,
            colors: colors,
            stops: stops,
          ).createShader(rect),
          child: Text(text, textAlign: align, style: base.copyWith(color: Colors.white)),
        ),
      ],
    );
  }
}

/// Candy-gloss button (PLAY / RESUME): gradient body, darker lip, glossy
/// highlight and a soft coloured glow. Presses down on touch.
class GlossyButton extends StatefulWidget {
  final String label;
  final IconData icon;
  final List<Color> colors;
  final Color lip;
  final Color glow;
  final double height;
  final double scale;
  final double? width;
  final VoidCallback onTap;
  final double pulse;

  const GlossyButton({
    super.key,
    required this.label,
    required this.icon,
    required this.colors,
    required this.lip,
    required this.glow,
    required this.onTap,
    this.height = 56,
    this.scale = 1,
    this.width,
    this.pulse = 0,
  });

  static const orange = [Color(0xFFFFC069), Color(0xFFFF8A1F), Color(0xFFF26B0C)];
  static const orangeLip = Color(0xFFB8480A);
  static const orangeGlow = Color(0xFFFF8A1F);
  static const cyan = [Color(0xFF8AEBFF), Color(0xFF2BB8F0), Color(0xFF0E8FD4)];
  static const cyanLip = Color(0xFF0A5E92);
  static const cyanGlow = Color(0xFF39C6FF);

  @override
  State<GlossyButton> createState() => _GlossyButtonState();
}

class _GlossyButtonState extends State<GlossyButton> {
  bool _down = false;

  @override
  Widget build(BuildContext context) {
    final s = widget.scale;
    final h = widget.height * s;
    final r = h * 0.34;
    final lip = 5 * s;
    return Semantics(
      button: true,
      label: widget.label,
      child: GestureDetector(
        behavior: HitTestBehavior.opaque,
        onTapDown: (_) => setState(() => _down = true),
        onTapCancel: () => setState(() => _down = false),
        onTapUp: (_) => setState(() => _down = false),
        onTap: () {
          HapticFeedback.mediumImpact();
          widget.onTap();
        },
        child: AnimatedContainer(
          duration: const Duration(milliseconds: 70),
          width: widget.width,
          height: h,
          transform: Matrix4.translationValues(0, _down ? lip * 0.7 : 0, 0),
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(r),
            gradient: LinearGradient(begin: Alignment.topCenter, end: Alignment.bottomCenter, colors: widget.colors),
            border: Border.all(color: Colors.white.withValues(alpha: 0.55), width: 1.4 * s),
            boxShadow: [
              BoxShadow(color: widget.lip, offset: Offset(0, _down ? lip * 0.3 : lip)),
              BoxShadow(
                color: widget.glow.withValues(alpha: 0.38 + widget.pulse * 0.22),
                blurRadius: 18 * s + widget.pulse * 10 * s,
                spreadRadius: 1 * s,
                offset: Offset(0, lip),
              ),
            ],
          ),
          child: Stack(
            children: [
              // Glossy highlight across the top half.
              Positioned(
                left: r * 0.45,
                right: r * 0.45,
                top: h * 0.07,
                height: h * 0.42,
                child: DecoratedBox(
                  decoration: BoxDecoration(
                    borderRadius: BorderRadius.circular(r),
                    gradient: LinearGradient(
                      begin: Alignment.topCenter,
                      end: Alignment.bottomCenter,
                      colors: [Colors.white.withValues(alpha: 0.5), Colors.white.withValues(alpha: 0.04)],
                    ),
                  ),
                ),
              ),
              Center(
                child: FittedBox(
                  fit: BoxFit.scaleDown,
                  child: Padding(
                    padding: EdgeInsets.symmetric(horizontal: 14 * s),
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Icon(widget.icon, color: Colors.white, size: h * 0.5,
                            shadows: const [Shadow(color: Color(0x66000000), offset: Offset(0, 2), blurRadius: 3)]),
                        SizedBox(width: 8 * s),
                        Text(
                          widget.label,
                          style: TextStyle(
                            color: Colors.white,
                            fontSize: h * 0.38,
                            fontWeight: FontWeight.w900,
                            letterSpacing: 1.4,
                            shadows: const [Shadow(color: Color(0x80000000), offset: Offset(0, 2), blurRadius: 4)],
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
      ),
    );
  }
}

/// Frosted steel button (RESTART / MAIN MENU / HOME / SHOP).
class SteelButton extends StatefulWidget {
  final String label;
  final IconData icon;
  final double height;
  final double scale;
  final Color iconColor;
  final VoidCallback onTap;

  const SteelButton({
    super.key,
    required this.label,
    required this.icon,
    required this.onTap,
    this.height = 50,
    this.scale = 1,
    this.iconColor = Colors.white,
  });

  @override
  State<SteelButton> createState() => _SteelButtonState();
}

class _SteelButtonState extends State<SteelButton> {
  bool _down = false;

  @override
  Widget build(BuildContext context) {
    final s = widget.scale;
    final h = widget.height * s;
    final r = h * 0.3;
    return Semantics(
      button: true,
      label: widget.label,
      child: GestureDetector(
        behavior: HitTestBehavior.opaque,
        onTapDown: (_) => setState(() => _down = true),
        onTapCancel: () => setState(() => _down = false),
        onTapUp: (_) => setState(() => _down = false),
        onTap: () {
          HapticFeedback.selectionClick();
          widget.onTap();
        },
        child: AnimatedContainer(
          duration: const Duration(milliseconds: 70),
          height: h,
          transform: Matrix4.translationValues(0, _down ? 2.5 * s : 0, 0),
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(r),
            gradient: const LinearGradient(
              begin: Alignment.topCenter,
              end: Alignment.bottomCenter,
              colors: [Color(0xE6485A6E), Color(0xE62A3949), Color(0xE61E2A37)],
            ),
            border: Border.all(color: Colors.white.withValues(alpha: 0.32), width: 1.3 * s),
            boxShadow: [
              BoxShadow(color: const Color(0xFF111A24), offset: Offset(0, _down ? 1 * s : 3.5 * s)),
              BoxShadow(color: const Color(0x55000000), blurRadius: 10 * s, offset: Offset(0, 4 * s)),
            ],
          ),
          child: Stack(
            children: [
              Positioned(
                left: r * 0.5,
                right: r * 0.5,
                top: h * 0.08,
                height: h * 0.38,
                child: DecoratedBox(
                  decoration: BoxDecoration(
                    borderRadius: BorderRadius.circular(r),
                    gradient: LinearGradient(
                      begin: Alignment.topCenter,
                      end: Alignment.bottomCenter,
                      colors: [Colors.white.withValues(alpha: 0.22), Colors.white.withValues(alpha: 0.0)],
                    ),
                  ),
                ),
              ),
              Center(
                child: FittedBox(
                  fit: BoxFit.scaleDown,
                  child: Padding(
                    padding: EdgeInsets.symmetric(horizontal: 10 * s),
                    child: Row(
                      mainAxisSize: MainAxisSize.min,
                      children: [
                        Icon(widget.icon, color: widget.iconColor, size: h * 0.44),
                        SizedBox(width: 8 * s),
                        Text(
                          widget.label,
                          style: TextStyle(
                            color: Colors.white,
                            fontSize: h * 0.34,
                            fontWeight: FontWeight.w900,
                            letterSpacing: 1.0,
                            shadows: const [Shadow(color: Color(0x80000000), offset: Offset(0, 1.5), blurRadius: 3)],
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
      ),
    );
  }
}

/// Dark frosted glass card with a glowing coloured rim.
BoxDecoration glowCard({required Color rim, double radius = 26, double scale = 1, double glow = 0.45}) {
  return BoxDecoration(
    borderRadius: BorderRadius.circular(radius * scale),
    gradient: const LinearGradient(
      begin: Alignment.topCenter,
      end: Alignment.bottomCenter,
      colors: [Color(0xEB2A3646), Color(0xF01A2431), Color(0xF5121A24)],
    ),
    border: Border.all(color: rim.withValues(alpha: 0.95), width: 2.2 * scale),
    boxShadow: [
      BoxShadow(color: rim.withValues(alpha: glow), blurRadius: 26 * scale, spreadRadius: 1.5 * scale),
      BoxShadow(color: const Color(0x80000000), blurRadius: 30 * scale, offset: Offset(0, 12 * scale)),
    ],
  );
}

/// Small twinkling sparkle dots scattered in a box (decoration only).
class Sparkles extends StatefulWidget {
  final int count;
  final Color color;
  final double maxSize;
  final int seed;

  const Sparkles({super.key, this.count = 10, this.color = const Color(0xFFFFE08A), this.maxSize = 4, this.seed = 7});

  @override
  State<Sparkles> createState() => _SparklesState();
}

class _SparklesState extends State<Sparkles> with SingleTickerProviderStateMixin {
  late final AnimationController _c =
      AnimationController(vsync: this, duration: const Duration(milliseconds: 2400))..repeat();

  @override
  void dispose() {
    _c.dispose();
    super.dispose();
  }

  @override
  Widget build(BuildContext context) {
    final still = MediaQuery.maybeDisableAnimationsOf(context) ?? false;
    final rnd = math.Random(widget.seed);
    final dots = List.generate(widget.count, (_) => (rnd.nextDouble(), rnd.nextDouble(), rnd.nextDouble()));
    return IgnorePointer(
      child: AnimatedBuilder(
        animation: _c,
        builder: (context, _) => CustomPaint(
          painter: _SparklePainter(dots, still ? 0.3 : _c.value, widget.color, widget.maxSize),
          size: Size.infinite,
        ),
      ),
    );
  }
}

class _SparklePainter extends CustomPainter {
  final List<(double, double, double)> dots;
  final double t;
  final Color color;
  final double maxSize;
  _SparklePainter(this.dots, this.t, this.color, this.maxSize);

  @override
  void paint(Canvas canvas, Size size) {
    for (final (x, y, phase) in dots) {
      final a = (math.sin((t + phase) * math.pi * 2) + 1) / 2;
      if (a < 0.15) continue;
      final r = maxSize * (0.4 + 0.6 * a);
      final c = Offset(x * size.width, y * size.height);
      final paint = Paint()
        ..color = color.withValues(alpha: a)
        ..maskFilter = MaskFilter.blur(BlurStyle.normal, r * 0.6);
      canvas.drawCircle(c, r * 0.55, paint);
      // Four-point glint.
      final line = Paint()
        ..color = color.withValues(alpha: a * 0.8)
        ..strokeWidth = math.max(0.8, r * 0.18)
        ..strokeCap = StrokeCap.round;
      canvas.drawLine(c - Offset(r * 1.6, 0), c + Offset(r * 1.6, 0), line);
      canvas.drawLine(c - Offset(0, r * 1.6), c + Offset(0, r * 1.6), line);
    }
  }

  @override
  bool shouldRepaint(covariant _SparklePainter old) => old.t != t;
}
