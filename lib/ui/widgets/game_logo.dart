import 'package:flutter/material.dart';
import 'cartoon_text.dart';

/// The "TWIN PENGUIN / RUSH" title logo.
///
/// [mono] is the white splash version; otherwise "RUSH" gets the gold fill.
class GameLogo extends StatelessWidget {
  final double width;
  final bool mono;

  const GameLogo({super.key, required this.width, this.mono = false});

  @override
  Widget build(BuildContext context) {
    const navy = Color(0xFF0A1A3F);
    final outline = mono ? const Color(0xFF0C5FA8) : navy;
    return SizedBox(
      width: width,
      child: FittedBox(
        fit: BoxFit.contain,
        child: Transform.rotate(
          angle: -0.035,
          child: Column(
            mainAxisSize: MainAxisSize.min,
            children: [
              CartoonText(
                'TWIN PENGUIN',
                fontSize: 44,
                letterSpacing: 2,
                stroke: outline,
                strokeWidth: 10,
                outerStroke: Colors.white,
                outerWidth: 4,
                fill: Colors.white,
                gradient: mono
                    ? null
                    : const LinearGradient(
                        begin: Alignment.topCenter,
                        end: Alignment.bottomCenter,
                        colors: [Colors.white, Color(0xFFCDEBFF)],
                      ),
                shadowOffset: const Offset(0, 5),
                shadowColor: mono ? const Color(0x55003A70) : const Color(0x99000000),
              ),
              Transform.translate(
                offset: const Offset(0, -8),
                child: CartoonText(
                  'RUSH',
                  fontSize: 104,
                  letterSpacing: 6,
                  height: 0.95,
                  stroke: outline,
                  strokeWidth: 14,
                  outerStroke: Colors.white,
                  outerWidth: 5,
                  fill: Colors.white,
                  gradient: mono
                      ? null
                      : const LinearGradient(
                          begin: Alignment.topCenter,
                          end: Alignment.bottomCenter,
                          colors: [Color(0xFFFFF07A), Color(0xFFFFC21A), Color(0xFFFF8A00)],
                          stops: [0.0, 0.5, 1.0],
                        ),
                  shadowOffset: const Offset(0, 7),
                  shadowColor: mono ? const Color(0x55003A70) : const Color(0x99000000),
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
