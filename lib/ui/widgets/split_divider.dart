import 'package:flutter/material.dart';

/// The glowing seam down the middle of the screen in the SPLIT map: cyan at
/// the top (left penguin), warm orange at the bottom (right penguin), with a
/// small pulsing emblem in the centre. Never takes touches.
class SplitDivider extends StatelessWidget {
  const SplitDivider({super.key});

  // Drawn once and cached: it used to pulse with a blurred glow every frame,
  // which cost GPU time on low-end phones during play.
  @override
  Widget build(BuildContext context) {
    final s = (MediaQuery.sizeOf(context).shortestSide / 400).clamp(0.75, 1.3);
    const cyan = Color(0xFF3FC7E8);
    const orange = Color(0xFFFF9F4D);
    return IgnorePointer(
      child: RepaintBoundary(
        child: Center(
          child: Stack(
            alignment: Alignment.center,
            children: [
              // Seam: dark core with a coloured glow on both sides.
              Container(
                width: 4 * s,
                decoration: BoxDecoration(
                  gradient: const LinearGradient(
                    begin: Alignment.topCenter,
                    end: Alignment.bottomCenter,
                    colors: [cyan, Colors.white, orange],
                  ),
                  boxShadow: [
                    BoxShadow(color: cyan.withValues(alpha: .67), blurRadius: 10 * s, spreadRadius: 1 * s),
                    BoxShadow(color: Colors.black.withValues(alpha: .45), blurRadius: 3 * s),
                  ],
                ),
              ),
              // Centre emblem.
              Container(
                width: 30 * s,
                height: 30 * s,
                decoration: BoxDecoration(
                  shape: BoxShape.circle,
                  gradient: const LinearGradient(colors: [cyan, orange]),
                  border: Border.all(color: Colors.white, width: 2 * s),
                  boxShadow: [
                    BoxShadow(color: Colors.white.withValues(alpha: .5), blurRadius: 16 * s),
                  ],
                ),
                child: Icon(Icons.bolt_rounded, color: Colors.white, size: 20 * s),
              ),
            ],
          ),
        ),
      ),
    );
  }
}
