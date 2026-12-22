import 'package:flutter/material.dart';

/// Design tokens and styles for Twin Penguin Rush.
class GameTheme {
  // Brand Palette
  static const Color cyanLeft = Color(0xFF00B4D8);
  static const Color cyanLeftDark = Color(0xFF0077B6);
  static const Color cyanLeftGlow = Color(0x6600B4D8);

  static const Color orangeRight = Color(0xFFFF7B00);
  static const Color orangeRightDark = Color(0xFFE85D04);
  static const Color orangeRightGlow = Color(0x66FF7B00);

  static const Color deepNavy = Color(0xFF0B2135);
  static const Color surfaceNavy = Color(0xFF142B42);
  static const Color iceGlacier = Color(0xFFD8ECFF);
  static const Color snowWhite = Color(0xFFF4FCFF);
  static const Color gold = Color(0xFFFFB703);
  static const Color goldDark = Color(0xFFFB8500);

  // Frosty Glass Decorations
  static BoxDecoration glassCard({
    double radius = 20,
    Color borderColor = const Color(0x40FFFFFF),
    Color backgroundColor = const Color(0xCC0B2135),
  }) {
    return BoxDecoration(
      color: backgroundColor,
      borderRadius: BorderRadius.circular(radius),
      border: Border.all(color: borderColor, width: 2),
      boxShadow: const [
        BoxShadow(
          color: Color(0x4D000000),
          blurRadius: 18,
          offset: Offset(0, 8),
        ),
      ],
    );
  }

  // Arcade Button Decoration
  static BoxDecoration arcadeButton({
    required Color primaryColor,
    required Color shadowColor,
    double radius = 18,
    bool isPressed = false,
  }) {
    return BoxDecoration(
      gradient: LinearGradient(
        begin: Alignment.topCenter,
        end: Alignment.bottomCenter,
        colors: [
          primaryColor.withValues(alpha: 0.95),
          primaryColor,
        ],
      ),
      borderRadius: BorderRadius.circular(radius),
      border: Border.all(color: Colors.white.withValues(alpha: 0.4), width: 2),
      boxShadow: [
        BoxShadow(
          color: shadowColor.withValues(alpha: 0.7),
          blurRadius: 0,
          offset: isPressed ? const Offset(0, 1) : const Offset(0, 5),
        ),
      ],
    );
  }
}
