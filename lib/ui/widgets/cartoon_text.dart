import 'package:flutter/material.dart';

/// Chunky arcade-style text: a thick outline (with an optional drop shadow)
/// under a solid or gradient fill.
class CartoonText extends StatelessWidget {
  final String text;
  final double fontSize;
  final Color fill;
  final Gradient? gradient;
  final Color stroke;
  final double strokeWidth;
  final double letterSpacing;
  final double height;
  final Offset shadowOffset;
  final Color shadowColor;
  final TextAlign textAlign;
  final int? maxLines;

  /// Optional second, wider border outside [stroke] (sticker look).
  final Color? outerStroke;
  final double outerWidth;

  const CartoonText(
    this.text, {
    super.key,
    this.fontSize = 18,
    this.fill = Colors.white,
    this.gradient,
    this.stroke = const Color(0xFF0B1B3A),
    this.strokeWidth = 4,
    this.letterSpacing = 0.5,
    this.height = 1.0,
    this.shadowOffset = const Offset(0, 3),
    this.shadowColor = const Color(0x66000000),
    this.textAlign = TextAlign.center,
    this.maxLines = 1,
    this.outerStroke,
    this.outerWidth = 5,
  });

  TextStyle get _base => TextStyle(
    fontSize: fontSize,
    fontWeight: FontWeight.w900,
    letterSpacing: letterSpacing,
    height: height,
  );

  Text _strokeText(Color color, double width, List<Shadow>? shadows) => Text(
    text,
    textAlign: textAlign,
    maxLines: maxLines,
    softWrap: false,
    style: _base.copyWith(
      foreground: Paint()
        ..style = PaintingStyle.stroke
        ..strokeWidth = width
        ..strokeJoin = StrokeJoin.round
        ..color = color,
      shadows: shadows,
    ),
  );

  @override
  Widget build(BuildContext context) {
    final shadows = shadowOffset == Offset.zero
        ? null
        : [Shadow(color: shadowColor, offset: shadowOffset, blurRadius: 0)];
    final hasOuter = outerStroke != null;
    final outline = _strokeText(stroke, strokeWidth, hasOuter ? null : shadows);
    final Widget body = Text(
      text,
      textAlign: textAlign,
      maxLines: maxLines,
      softWrap: false,
      style: _base.copyWith(color: gradient == null ? fill : Colors.white),
    );
    // The outline layers repeat the text; expose it to screen readers once.
    return Semantics(
      label: text,
      child: ExcludeSemantics(
        child: Stack(
          alignment: Alignment.center,
          children: [
            if (hasOuter)
              _strokeText(outerStroke!, strokeWidth + outerWidth * 2, shadows),
            outline,
            if (gradient == null)
              body
            else
              ShaderMask(
                blendMode: BlendMode.srcIn,
                shaderCallback: (rect) => gradient!.createShader(rect),
                child: body,
              ),
          ],
        ),
      ),
    );
  }
}
