import 'package:flutter/material.dart';
import '../core/obstacle_pattern_manager.dart';
import '../engine/camera3d.dart';

/// Renders 3D obstacles (Ground hurdles, Overhead bars, Lane barriers) on Flutter Canvas.
class Obstacle3DRenderer {
  final Paint _logPaint = Paint()..color = const Color(0xFF5C4033);
  final Paint _snowCapPaint = Paint()..color = const Color(0xFFF0F7FF);
  final Paint _iciclePaint = Paint()..color = const Color(0xDD80D8FF);
  final Paint _fenceWoodPaint = Paint()..color = const Color(0xFF8B5E3C);
  final Paint _fenceWarningPaint = Paint()..color = const Color(0xFFFF5400);

  void render(Canvas canvas, Size size, Camera3D camera, ObstacleEntity obstacle) {
    switch (obstacle.type) {
      case ObstacleType.ground:
        _renderGroundHurdle(canvas, size, camera, obstacle.x, obstacle.z);
        break;

      case ObstacleType.overhead:
        _renderOverheadBar(canvas, size, camera, obstacle.x, obstacle.z);
        break;

      case ObstacleType.lane:
        _renderLaneBarrier(canvas, size, camera, obstacle.x, obstacle.z);
        break;
    }
  }

  void _renderGroundHurdle(Canvas canvas, Size size, Camera3D camera, double x, double z) {
    // Ground log hurdle (requires JUMP: height = 0.50m, width = 1.30m)
    final pLeft = camera.project(x - 0.65, 0.0, z, size);
    final pRight = camera.project(x + 0.65, 0.0, z, size);
    final pTopLeft = camera.project(x - 0.65, 0.50, z, size);
    final pTopRight = camera.project(x + 0.65, 0.50, z, size);

    if (pLeft == null || pRight == null || pTopLeft == null || pTopRight == null) return;

    // Wooden log base
    final logPath = Path()
      ..moveTo(pLeft.x, pLeft.y)
      ..lineTo(pRight.x, pRight.y)
      ..lineTo(pTopRight.x, pTopRight.y)
      ..lineTo(pTopLeft.x, pTopLeft.y)
      ..close();
    canvas.drawPath(logPath, _logPaint);

    // Thick snow cap on top of log
    final snowHeight = 0.12 * pTopLeft.scale;
    final snowPath = Path()
      ..moveTo(pTopLeft.x, pTopLeft.y + snowHeight)
      ..lineTo(pTopRight.x, pTopRight.y + snowHeight)
      ..lineTo(pTopRight.x, pTopRight.y - snowHeight)
      ..lineTo(pTopLeft.x, pTopLeft.y - snowHeight)
      ..close();
    canvas.drawPath(snowPath, _snowCapPaint);
  }

  void _renderOverheadBar(Canvas canvas, Size size, Camera3D camera, double x, double z) {
    // Overhead hanging icicle bar (requires SLIDE: beam at Y = 1.6m)
    final pPostLBase = camera.project(x - 0.72, 0.0, z, size);
    final pPostRBase = camera.project(x + 0.72, 0.0, z, size);
    final pBarL = camera.project(x - 0.72, 1.60, z, size);
    final pBarR = camera.project(x + 0.72, 1.60, z, size);

    if (pPostLBase == null || pPostRBase == null || pBarL == null || pBarR == null) return;

    final postPaint = Paint()
      ..color = const Color(0xFF3D5A80)
      ..strokeWidth = 0.08 * pBarL.scale
      ..style = PaintingStyle.stroke;

    // Vertical support posts
    canvas.drawLine(Offset(pPostLBase.x, pPostLBase.y), Offset(pBarL.x, pBarL.y), postPaint);
    canvas.drawLine(Offset(pPostRBase.x, pPostRBase.y), Offset(pBarR.x, pBarR.y), postPaint);

    // Overhead beam
    final beamPaint = Paint()
      ..color = const Color(0xFF293241)
      ..strokeWidth = 0.12 * pBarL.scale
      ..style = PaintingStyle.stroke;
    canvas.drawLine(Offset(pBarL.x, pBarL.y), Offset(pBarR.x, pBarR.y), beamPaint);

    // Hanging sharp icicles underneath (length ~0.45m)
    final icicleCount = 4;
    for (int i = 0; i <= icicleCount; i++) {
      final t = i / icicleCount;
      final ix = pBarL.x + (pBarR.x - pBarL.x) * t;
      final iy = pBarL.y + (pBarR.y - pBarL.y) * t;
      final icicleLength = 0.45 * pBarL.scale;

      final icicle = Path()
        ..moveTo(ix - 0.08 * pBarL.scale, iy)
        ..lineTo(ix + 0.08 * pBarL.scale, iy)
        ..lineTo(ix, iy + icicleLength)
        ..close();
      canvas.drawPath(icicle, _iciclePaint);
    }
  }

  void _renderLaneBarrier(Canvas canvas, Size size, Camera3D camera, double x, double z) {
    // Solid lane fence barrier (requires STEER LEFT / RIGHT: height = 1.35m, width = 1.20m)
    final pLBase = camera.project(x - 0.60, 0.0, z, size);
    final pRBase = camera.project(x + 0.60, 0.0, z, size);
    final pLTop = camera.project(x - 0.60, 1.35, z, size);
    final pRTop = camera.project(x + 0.60, 1.35, z, size);

    if (pLBase == null || pRBase == null || pLTop == null || pRTop == null) return;

    // Barrier face
    final fenceFace = Path()
      ..moveTo(pLBase.x, pLBase.y)
      ..lineTo(pRBase.x, pRBase.y)
      ..lineTo(pRTop.x, pRTop.y)
      ..lineTo(pLTop.x, pLTop.y)
      ..close();
    canvas.drawPath(fenceFace, _fenceWoodPaint);

    // Diagonal hazard warning stripes
    final stripePaint = Paint()
      ..color = _fenceWarningPaint.color
      ..strokeWidth = 0.09 * pLTop.scale
      ..style = PaintingStyle.stroke;
    canvas.drawLine(Offset(pLBase.x, pLBase.y), Offset(pRTop.x, pRTop.y), stripePaint);
    canvas.drawLine(Offset(pLTop.x, pLTop.y), Offset(pRBase.x, pRBase.y), stripePaint);
  }
}
