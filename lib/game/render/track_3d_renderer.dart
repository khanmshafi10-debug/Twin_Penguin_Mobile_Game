import 'package:flutter/material.dart';
import '../engine/camera3d.dart';

/// Renders the 3D Alpine Piste track, groomed snow texture, and mountain horizon.
class Track3DRenderer {
  final Paint _skyPaint = Paint();
  final Paint _mountainPaint = Paint()..color = const Color(0xFF6C8FA8);
  final Paint _mountainSnowPaint = Paint()..color = const Color(0xFFF0F7FD);
  final Paint _deepSnowPaint = Paint()..color = const Color(0xFFD6E8F7);
  final Paint _pistePaint = Paint()..color = const Color(0xFFEDF6FF);
  final Paint _pisteGroovePaint = Paint()
    ..color = const Color(0xFFC7DEEE)
    ..strokeWidth = 1.2
    ..style = PaintingStyle.stroke;
  final Paint _dividerPaint = Paint()..color = const Color(0xFFFFB703);
  final Paint _laneDashPaint = Paint()
    ..color = const Color(0x6690B8D6)
    ..strokeWidth = 1.0
    ..style = PaintingStyle.stroke;

  void render(Canvas canvas, Size size, Camera3D camera, double playerZ) {
    _renderSkyAndHorizon(canvas, size);
    _render3DGroundAndTrack(canvas, size, camera, playerZ);
  }

  void _renderSkyAndHorizon(Canvas canvas, Size size) {
    final horizonY = size.height * 0.36;

    // Alpine morning sky gradient
    final skyRect = Rect.fromLTWH(0, 0, size.width, horizonY + 2);
    _skyPaint.shader = const LinearGradient(
      begin: Alignment.topCenter,
      end: Alignment.bottomCenter,
      colors: [
        Color(0xFF0077B6), // Deep Alpine Sky Blue
        Color(0xFF48CAE4), // Glacier Cyan
        Color(0xFFD8ECFF), // Horizon Snow Mist
      ],
    ).createShader(skyRect);
    canvas.drawRect(skyRect, _skyPaint);

    // Jagged Alpine Mountain Silhouettes with snow caps
    final path = Path();
    path.moveTo(0, horizonY);
    path.lineTo(0, horizonY - 45);
    path.lineTo(size.width * 0.15, horizonY - 80);
    path.lineTo(size.width * 0.28, horizonY - 50);
    path.lineTo(size.width * 0.42, horizonY - 105);
    path.lineTo(size.width * 0.55, horizonY - 60);
    path.lineTo(size.width * 0.70, horizonY - 95);
    path.lineTo(size.width * 0.85, horizonY - 55);
    path.lineTo(size.width, horizonY - 75);
    path.lineTo(size.width, horizonY);
    path.close();
    canvas.drawPath(path, _mountainPaint);

    // Snow caps on peaks
    final snowPath = Path();
    snowPath.moveTo(size.width * 0.38, horizonY - 92);
    snowPath.lineTo(size.width * 0.42, horizonY - 105);
    snowPath.lineTo(size.width * 0.46, horizonY - 90);
    snowPath.lineTo(size.width * 0.42, horizonY - 85);
    snowPath.close();

    snowPath.moveTo(size.width * 0.67, horizonY - 82);
    snowPath.lineTo(size.width * 0.70, horizonY - 95);
    snowPath.lineTo(size.width * 0.73, horizonY - 80);
    snowPath.lineTo(size.width * 0.70, horizonY - 76);
    snowPath.close();
    canvas.drawPath(snowPath, _mountainSnowPaint);
  }

  void _render3DGroundAndTrack(Canvas canvas, Size size, Camera3D camera, double playerZ) {
    final horizonY = size.height * 0.36;

    // Endless deep snow background plane
    final groundRect = Rect.fromLTWH(0, horizonY, size.width, size.height - horizonY);
    canvas.drawRect(groundRect, _deepSnowPaint);

    // Render perspective track segments from horizon forward
    const int numSegments = 30;
    const double segmentLength = 2.5;
    final startZ = (playerZ / segmentLength).floor() * segmentLength - 2.5;

    for (int i = numSegments - 1; i >= 0; i--) {
      final zNear = startZ + (i * segmentLength);
      final zFar = zNear + segmentLength;

      // Track boundaries:
      // Left track (Cyan): -5.3 to -0.9
      // Divider gap: -0.9 to 0.9
      // Right track (Orange): 0.9 to 5.3
      final pNearLOut = camera.project(-5.3, 0.0, zNear, size);
      final pNearLIn = camera.project(-0.9, 0.0, zNear, size);
      final pFarLOut = camera.project(-5.3, 0.0, zFar, size);
      final pFarLIn = camera.project(-0.9, 0.0, zFar, size);

      final pNearRIn = camera.project(0.9, 0.0, zNear, size);
      final pNearROut = camera.project(5.3, 0.0, zNear, size);
      final pFarRIn = camera.project(0.9, 0.0, zFar, size);
      final pFarROut = camera.project(5.3, 0.0, zFar, size);

      if (pNearLOut == null || pFarLOut == null) continue;

      // Draw Left Piste Segment (Cyan track)
      final leftPiste = Path()
        ..moveTo(pNearLOut.x, pNearLOut.y)
        ..lineTo(pFarLOut.x, pFarLOut.y)
        ..lineTo(pFarLIn!.x, pFarLIn.y)
        ..lineTo(pNearLIn!.x, pNearLIn.y)
        ..close();
      canvas.drawPath(leftPiste, _pistePaint);

      // Draw Right Piste Segment (Orange track)
      if (pNearRIn != null && pFarRIn != null && pNearROut != null && pFarROut != null) {
        final rightPiste = Path()
          ..moveTo(pNearRIn.x, pNearRIn.y)
          ..lineTo(pFarRIn.x, pFarRIn.y)
          ..lineTo(pFarROut.x, pFarROut.y)
          ..lineTo(pNearROut.x, pNearROut.y)
          ..close();
        canvas.drawPath(rightPiste, _pistePaint);
      }

      // Corduroy ski piste grooves
      if (i % 2 == 0) {
        canvas.drawLine(
          Offset(pNearLOut.x, pNearLOut.y),
          Offset(pNearLIn.x, pNearLIn.y),
          _pisteGroovePaint,
        );
        if (pNearRIn != null && pNearROut != null) {
          canvas.drawLine(
            Offset(pNearRIn.x, pNearRIn.y),
            Offset(pNearROut.x, pNearROut.y),
            _pisteGroovePaint,
          );
        }
      }

      // Center Divider line (separates the two tracks)
      final pNearDiv = camera.project(0.0, 0.0, zNear, size);
      final pFarDiv = camera.project(0.0, 0.0, zFar, size);
      if (pNearDiv != null && pFarDiv != null) {
        final divDash = Path()
          ..moveTo(pNearDiv.x - 0.12 * pNearDiv.scale, pNearDiv.y)
          ..lineTo(pFarDiv.x - 0.12 * pFarDiv.scale, pFarDiv.y)
          ..lineTo(pFarDiv.x + 0.12 * pFarDiv.scale, pFarDiv.y)
          ..lineTo(pNearDiv.x + 0.12 * pNearDiv.scale, pNearDiv.y)
          ..close();
        canvas.drawPath(divDash, _dividerPaint);
      }

      // Lane Guide Dashes (-3.1 and +3.1 centers)
      final pNearLaneL1 = camera.project(-3.1 - 0.7, 0.0, zNear, size);
      final pFarLaneL1 = camera.project(-3.1 - 0.7, 0.0, zFar, size);
      if (pNearLaneL1 != null && pFarLaneL1 != null && i % 3 != 0) {
        canvas.drawLine(Offset(pNearLaneL1.x, pNearLaneL1.y), Offset(pFarLaneL1.x, pFarLaneL1.y), _laneDashPaint);
      }

      final pNearLaneL2 = camera.project(-3.1 + 0.7, 0.0, zNear, size);
      final pFarLaneL2 = camera.project(-3.1 + 0.7, 0.0, zFar, size);
      if (pNearLaneL2 != null && pFarLaneL2 != null && i % 3 != 0) {
        canvas.drawLine(Offset(pNearLaneL2.x, pNearLaneL2.y), Offset(pFarLaneL2.x, pFarLaneL2.y), _laneDashPaint);
      }

      final pNearLaneR1 = camera.project(3.1 - 0.7, 0.0, zNear, size);
      final pFarLaneR1 = camera.project(3.1 - 0.7, 0.0, zFar, size);
      if (pNearLaneR1 != null && pFarLaneR1 != null && i % 3 != 0) {
        canvas.drawLine(Offset(pNearLaneR1.x, pNearLaneR1.y), Offset(pFarLaneR1.x, pFarLaneR1.y), _laneDashPaint);
      }

      final pNearLaneR2 = camera.project(3.1 + 0.7, 0.0, zNear, size);
      final pFarLaneR2 = camera.project(3.1 + 0.7, 0.0, zFar, size);
      if (pNearLaneR2 != null && pFarLaneR2 != null && i % 3 != 0) {
        canvas.drawLine(Offset(pNearLaneR2.x, pNearLaneR2.y), Offset(pFarLaneR2.x, pFarLaneR2.y), _laneDashPaint);
      }
    }
  }
}
