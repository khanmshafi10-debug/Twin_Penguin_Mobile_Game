import 'dart:math' as math;
import 'package:flutter/material.dart';
import '../core/player_controller.dart';
import '../engine/camera3d.dart';

/// Renders 3D low-poly animated penguins on Flutter Canvas with real world meter sizing.
class Penguin3DRenderer {
  final Paint _shadowPaint = Paint()..color = const Color(0x33000000);
  final Paint _bellyPaint = Paint()..color = const Color(0xFFF4FCFF);
  final Paint _beakPaint = Paint()..color = const Color(0xFFFFA63D);
  final Paint _eyePaint = Paint()..color = const Color(0xFF14242F);
  final Paint _eyeHighlightPaint = Paint()..color = Colors.white;
  final Paint _footPaint = Paint()..color = const Color(0xFFFF9E00);

  // Accessory Paints
  final Paint _scarfPaint = Paint()..color = const Color(0xFFE63946);
  final Paint _glassesPaint = Paint()..color = const Color(0xFF111111);
  final Paint _crownPaint = Paint()..color = const Color(0xFFFFB703);
  final Paint _helmetPaint = Paint()..color = const Color(0xFF588157);

  void render(
    Canvas canvas,
    Size size,
    Camera3D camera,
    PlayerController player,
    Color bodyColor,
    String skinId,
    double gameTime,
  ) {
    final pt = camera.project(player.posX, player.posY, player.posZ, size);
    if (pt == null) return;

    final scale = pt.scale;
    final sx = pt.x;
    final sy = pt.y;

    // 1. Ground Drop Shadow (in meters: ~0.85m wide)
    final shadowPt = camera.project(player.posX, 0.0, player.posZ, size);
    if (shadowPt != null) {
      final shadowWidth = (player.isSliding ? 1.30 : 0.85) * shadowPt.scale;
      final shadowHeight = (player.isSliding ? 0.50 : 0.35) * shadowPt.scale;
      canvas.drawOval(
        Rect.fromCenter(center: Offset(shadowPt.x, shadowPt.y), width: shadowWidth, height: shadowHeight),
        _shadowPaint,
      );
    }

    // 2. Render Animated Penguin (in meters: ~1.05m tall)
    if (player.isSliding) {
      _renderSlidingPenguin(canvas, sx, sy, scale, bodyColor, skinId);
    } else {
      _renderStandingPenguin(canvas, sx, sy, scale, bodyColor, skinId, player.isJumping, gameTime);
    }
  }

  void _renderStandingPenguin(
    Canvas canvas,
    double x,
    double y,
    double scale,
    Color bodyColor,
    String skinId,
    bool isJumping,
    double time,
  ) {
    final bodyPaint = Paint()..color = bodyColor;

    // Running waddle oscillation
    final waddleAngle = isJumping ? 0.0 : math.sin(time * 14.0) * 0.10;
    final footOffset = isJumping ? 0.0 : math.sin(time * 14.0) * 0.10 * scale;

    canvas.save();
    canvas.translate(x, y);
    canvas.rotate(waddleAngle);

    // Height = 1.05m, Width = 0.72m
    final width = 0.72 * scale;
    final height = 1.05 * scale;

    // Feet
    canvas.drawOval(
      Rect.fromCenter(center: Offset(-0.20 * scale, footOffset), width: 0.26 * scale, height: 0.12 * scale),
      _footPaint,
    );
    canvas.drawOval(
      Rect.fromCenter(center: Offset(0.20 * scale, -footOffset), width: 0.26 * scale, height: 0.12 * scale),
      _footPaint,
    );

    // Body Capsule
    final bodyRect = Rect.fromCenter(center: Offset(0, -height * 0.5), width: width, height: height);
    canvas.drawRRect(RRect.fromRectAndRadius(bodyRect, Radius.circular(width * 0.45)), bodyPaint);

    // White Belly Oval
    final bellyRect = Rect.fromCenter(center: Offset(0, -height * 0.44), width: width * 0.68, height: height * 0.65);
    canvas.drawOval(bellyRect, _bellyPaint);

    // Flippers / Wings
    final flipperAngle = isJumping ? 0.55 : math.sin(time * 14.0) * 0.25;
    // Left Flipper
    canvas.save();
    canvas.translate(-width * 0.46, -height * 0.45);
    canvas.rotate(-flipperAngle);
    canvas.drawOval(Rect.fromCenter(center: Offset(0, 0.12 * scale), width: 0.16 * scale, height: 0.40 * scale), bodyPaint);
    canvas.restore();

    // Right Flipper
    canvas.save();
    canvas.translate(width * 0.46, -height * 0.45);
    canvas.rotate(flipperAngle);
    canvas.drawOval(Rect.fromCenter(center: Offset(0, 0.12 * scale), width: 0.16 * scale, height: 0.40 * scale), bodyPaint);
    canvas.restore();

    // Eyes
    final eyeY = -height * 0.72;
    final eyeRadius = 0.085 * scale;
    canvas.drawCircle(Offset(-0.13 * scale, eyeY), eyeRadius, _eyePaint);
    canvas.drawCircle(Offset(0.13 * scale, eyeY), eyeRadius, _eyePaint);
    canvas.drawCircle(Offset(-0.10 * scale, eyeY - 0.02 * scale), eyeRadius * 0.35, _eyeHighlightPaint);
    canvas.drawCircle(Offset(0.16 * scale, eyeY - 0.02 * scale), eyeRadius * 0.35, _eyeHighlightPaint);

    // Beak
    final beakPath = Path()
      ..moveTo(-0.12 * scale, eyeY + 0.08 * scale)
      ..lineTo(0.12 * scale, eyeY + 0.08 * scale)
      ..lineTo(0, eyeY + 0.22 * scale)
      ..close();
    canvas.drawPath(beakPath, _beakPaint);

    // Skin Accessories
    _renderSkinAccessories(canvas, scale, height, skinId);

    canvas.restore();
  }

  void _renderSlidingPenguin(
    Canvas canvas,
    double x,
    double y,
    double scale,
    Color bodyColor,
    String skinId,
  ) {
    final bodyPaint = Paint()..color = bodyColor;

    canvas.save();
    canvas.translate(x, y);

    // Slide: Height = 0.42m, Width = 1.15m
    final width = 1.15 * scale;
    final height = 0.42 * scale;

    // Body Capsule (flat)
    final bodyRect = Rect.fromCenter(center: Offset(0, -height * 0.5), width: width, height: height);
    canvas.drawRRect(RRect.fromRectAndRadius(bodyRect, Radius.circular(height * 0.45)), bodyPaint);

    // Belly
    canvas.drawOval(
      Rect.fromCenter(center: Offset(0, -height * 0.5), width: width * 0.72, height: height * 0.58),
      _bellyPaint,
    );

    // Head pointing forward
    final headRadius = 0.22 * scale;
    canvas.drawCircle(Offset(width * 0.38, -height * 0.55), headRadius, bodyPaint);
    canvas.drawCircle(Offset(width * 0.42, -height * 0.65), 0.065 * scale, _eyePaint);

    // Beak
    final beakPath = Path()
      ..moveTo(width * 0.48, -height * 0.68)
      ..lineTo(width * 0.62, -height * 0.55)
      ..lineTo(width * 0.48, -height * 0.42)
      ..close();
    canvas.drawPath(beakPath, _beakPaint);

    // Snow spray particles trailing behind
    final sprayPaint = Paint()..color = const Color(0xBBFFFFFF);
    canvas.drawCircle(Offset(-width * 0.55, -0.05 * scale), 0.08 * scale, sprayPaint);
    canvas.drawCircle(Offset(-width * 0.68, -0.12 * scale), 0.06 * scale, sprayPaint);
    canvas.drawCircle(Offset(-width * 0.78, -0.08 * scale), 0.05 * scale, sprayPaint);

    canvas.restore();
  }

  void _renderSkinAccessories(Canvas canvas, double scale, double height, String skinId) {
    switch (skinId) {
      case 'character_scarf':
        final scarfRect = Rect.fromCenter(center: Offset(0, -height * 0.60), width: 0.62 * scale, height: 0.16 * scale);
        canvas.drawRRect(RRect.fromRectAndRadius(scarfRect, Radius.circular(0.08 * scale)), _scarfPaint);
        canvas.drawRect(Rect.fromLTWH(0.12 * scale, -height * 0.58, 0.14 * scale, 0.32 * scale), _scarfPaint);
        break;

      case 'character_cool':
        final glassesRect = Rect.fromCenter(center: Offset(0, -height * 0.72), width: 0.48 * scale, height: 0.15 * scale);
        canvas.drawRRect(RRect.fromRectAndRadius(glassesRect, Radius.circular(0.06 * scale)), _glassesPaint);
        break;

      case 'character_king':
        final crownPath = Path()
          ..moveTo(-0.24 * scale, -height * 0.95)
          ..lineTo(-0.24 * scale, -height * 1.08)
          ..lineTo(-0.12 * scale, -height * 1.02)
          ..lineTo(0, -height * 1.14)
          ..lineTo(0.12 * scale, -height * 1.02)
          ..lineTo(0.24 * scale, -height * 1.08)
          ..lineTo(0.24 * scale, -height * 0.95)
          ..close();
        canvas.drawPath(crownPath, _crownPaint);
        break;

      case 'character_explorer':
        final helmetRect = Rect.fromCenter(center: Offset(0, -height * 0.95), width: 0.72 * scale, height: 0.22 * scale);
        canvas.drawOval(helmetRect, _helmetPaint);
        break;

      case 'character_olaf':
        final carrotPath = Path()
          ..moveTo(0, -height * 0.72)
          ..lineTo(0.28 * scale, -height * 0.70)
          ..lineTo(0, -height * 0.68)
          ..close();
        canvas.drawPath(carrotPath, _beakPaint);
        final hatPaint = Paint()..color = const Color(0xFF222222);
        canvas.drawRect(Rect.fromCenter(center: Offset(0, -height * 0.95), width: 0.60 * scale, height: 0.10 * scale), hatPaint);
        canvas.drawRect(Rect.fromCenter(center: Offset(0, -height * 1.06), width: 0.38 * scale, height: 0.28 * scale), hatPaint);
        break;
    }
  }
}
