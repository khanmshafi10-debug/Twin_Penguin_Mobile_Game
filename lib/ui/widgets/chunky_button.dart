import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import 'cartoon_text.dart';

/// Big glossy 3D arcade button that presses down when touched.
class ChunkyButton extends StatefulWidget {
  final String label;
  final IconData? icon;
  final Color color;
  final Color edge;
  final Color textStroke;
  final VoidCallback? onTap;
  final double height;
  final double fontSize;
  final double radius;

  const ChunkyButton({
    super.key,
    required this.label,
    required this.color,
    required this.edge,
    required this.textStroke,
    this.icon,
    this.onTap,
    this.height = 46,
    this.fontSize = 17,
    this.radius = 14,
  });

  @override
  State<ChunkyButton> createState() => _ChunkyButtonState();
}

class _ChunkyButtonState extends State<ChunkyButton> {
  bool _down = false;

  static const double _depth = 5;

  void _set(bool v) {
    if (widget.onTap == null || _down == v) return;
    setState(() => _down = v);
  }

  @override
  Widget build(BuildContext context) {
    final enabled = widget.onTap != null;
    final face = enabled ? widget.color : Color.lerp(widget.color, const Color(0xFF9AA7B8), 0.55)!;
    final edge = enabled ? widget.edge : Color.lerp(widget.edge, const Color(0xFF6B7788), 0.55)!;
    final r = BorderRadius.circular(widget.radius);
    return Semantics(
      button: true,
      enabled: enabled,
      label: widget.label,
      excludeSemantics: true,
      child: GestureDetector(
        behavior: HitTestBehavior.opaque,
        onTapDown: (_) => _set(true),
        onTapCancel: () => _set(false),
        onTapUp: (_) => _set(false),
        onTap: enabled
            ? () {
                HapticFeedback.lightImpact();
                widget.onTap!();
              }
            : null,
        child: SizedBox(
          height: widget.height + _depth,
          child: Stack(
            children: [
              // dark lower edge = the button's thickness
              Positioned(
                left: 0,
                right: 0,
                bottom: 0,
                height: widget.height,
                child: DecoratedBox(
                  decoration: BoxDecoration(
                    color: edge,
                    borderRadius: r,
                    boxShadow: const [BoxShadow(color: Color(0x40000000), blurRadius: 6, offset: Offset(0, 3))],
                  ),
                ),
              ),
              AnimatedPositioned(
                duration: const Duration(milliseconds: 70),
                left: 0,
                right: 0,
                top: _down ? _depth - 1 : 0,
                height: widget.height,
                child: DecoratedBox(
                  decoration: BoxDecoration(
                    borderRadius: r,
                    border: Border.all(color: Colors.white.withValues(alpha: 0.85), width: 2),
                    gradient: LinearGradient(
                      begin: Alignment.topCenter,
                      end: Alignment.bottomCenter,
                      colors: [Color.lerp(face, Colors.white, 0.28)!, face, Color.lerp(face, edge, 0.35)!],
                      stops: const [0.0, 0.55, 1.0],
                    ),
                  ),
                  child: Stack(
                    children: [
                      // glossy top shine
                      Positioned(
                        left: 6,
                        right: 6,
                        top: 3,
                        height: widget.height * 0.32,
                        child: DecoratedBox(
                          decoration: BoxDecoration(
                            borderRadius: BorderRadius.circular(widget.radius),
                            color: Colors.white.withValues(alpha: 0.28),
                          ),
                        ),
                      ),
                      Center(
                        child: Padding(
                          padding: const EdgeInsets.symmetric(horizontal: 8),
                          child: FittedBox(
                            fit: BoxFit.scaleDown,
                            child: Row(
                              mainAxisSize: MainAxisSize.min,
                              children: [
                                if (widget.icon != null) ...[
                                  Icon(widget.icon, color: Colors.white, size: widget.fontSize + 6, shadows: [
                                    Shadow(color: widget.textStroke, offset: const Offset(0, 2)),
                                  ]),
                                  const SizedBox(width: 4),
                                ],
                                CartoonText(
                                  widget.label,
                                  fontSize: widget.fontSize,
                                  stroke: widget.textStroke,
                                  strokeWidth: 4,
                                  shadowOffset: const Offset(0, 2),
                                  shadowColor: widget.textStroke.withValues(alpha: 0.6),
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
            ],
          ),
        ),
      ),
    );
  }
}
