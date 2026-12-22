import 'dart:math' as math;
import 'package:flutter/material.dart';
import '../engine/camera3d.dart';

enum SceneryType {
  spruceTree,
  larchTree,
  alpineChalet,
  skiLiftPylon,
  rockOutcrop,
  slalomPole,
  snowCannon,
}

class SceneryItem {
  final double x;
  final double z;
  final SceneryType type;
  final double scaleFactor;

  const SceneryItem({
    required this.x,
    required this.z,
    required this.type,
    this.scaleFactor = 1.0,
  });
}

/// Renders the 3D low-poly Alpine environment (Chalets, ski lifts, spruces, boulders, snow cannons).
class AlpineSceneryRenderer {
  final Paint _trunkPaint = Paint()..color = const Color(0xFF4A3525);
  final Paint _foliagePaint = Paint()..color = const Color(0xFF2D5A27);
  final Paint _treeSnowPaint = Paint()..color = const Color(0xFFEEF6FC);
  final Paint _chaletWoodPaint = Paint()..color = const Color(0xFF6B4423);
  final Paint _chaletRoofPaint = Paint()..color = const Color(0xFFE8F2FA);
  final Paint _chaletWindowPaint = Paint()..color = const Color(0xFFFFD166);
  final Paint _metalPylonPaint = Paint()..color = const Color(0xFF6C757D);
  final Paint _cablePaint = Paint()..color = const Color(0xFF343A40)..strokeWidth = 1.5..style = PaintingStyle.stroke;
  final Paint _rockPaint = Paint()..color = const Color(0xFF5E6572);
  final Paint _snowParticlePaint = Paint()..color = const Color(0xCCFFFFFF);

  // Cached scenery items along the endless track
  late final List<SceneryItem> _fixedScenery;
  late final List<math.Point<double>> _snowflakes;
  final math.Random _random = math.Random(42);

  AlpineSceneryRenderer() {
    _fixedScenery = _generateSceneryPattern();
    _snowflakes = List.generate(
      50,
      (_) => math.Point(_random.nextDouble() * 24.0 - 12.0, _random.nextDouble() * 8.0),
    );
  }

  List<SceneryItem> _generateSceneryPattern() {
    final list = <SceneryItem>[];
    // Repeating 120m scenery slice
    for (double z = 4.0; z < 140.0; z += 7.0) {
      // Left side scenery (beyond x = -5.5)
      if (z % 28 == 0) {
        list.add(SceneryItem(x: -8.5, z: z, type: SceneryType.alpineChalet));
      } else if (z % 14 == 0) {
        list.add(SceneryItem(x: -6.8, z: z, type: SceneryType.skiLiftPylon));
      } else if (z % 21 == 0) {
        list.add(SceneryItem(x: -7.2, z: z, type: SceneryType.rockOutcrop));
      } else {
        list.add(SceneryItem(x: -6.2 - (_random.nextDouble() * 3.0), z: z, type: SceneryType.spruceTree));
      }

      // Right side scenery (beyond x = +5.5)
      if (z % 35 == 0) {
        list.add(SceneryItem(x: 9.0, z: z + 3.0, type: SceneryType.alpineChalet));
      } else if (z % 14 == 7) {
        list.add(SceneryItem(x: 7.0, z: z, type: SceneryType.skiLiftPylon));
      } else if (z % 18 == 0) {
        list.add(SceneryItem(x: 6.8, z: z, type: SceneryType.snowCannon));
      } else {
        list.add(SceneryItem(x: 6.2 + (_random.nextDouble() * 3.0), z: z, type: SceneryType.spruceTree));
      }

      // Slalom poles on track edges
      if (z % 12 == 0) {
        list.add(SceneryItem(x: -5.3, z: z, type: SceneryType.slalomPole));
        list.add(SceneryItem(x: 5.3, z: z, type: SceneryType.slalomPole));
      }
    }
    return list;
  }

  void render(Canvas canvas, Size size, Camera3D camera, double playerZ, double time) {
    const cycleLength = 120.0;
    final baseZ = (playerZ / cycleLength).floor() * cycleLength;

    // Render scenery from two repeating chunks
    for (int chunk = 0; chunk <= 1; chunk++) {
      final chunkOffsetZ = baseZ + (chunk * cycleLength);

      for (final item in _fixedScenery) {
        final worldZ = item.z + chunkOffsetZ;
        final relZ = worldZ - camera.z;
        if (relZ < 1.0 || relZ > 75.0) continue; // Culling outside view cone

        switch (item.type) {
          case SceneryType.spruceTree:
            _renderSpruceTree(canvas, size, camera, item.x, worldZ);
            break;
          case SceneryType.alpineChalet:
            _renderAlpineChalet(canvas, size, camera, item.x, worldZ);
            break;
          case SceneryType.skiLiftPylon:
            _renderSkiLiftPylon(canvas, size, camera, item.x, worldZ, time);
            break;
          case SceneryType.rockOutcrop:
            _renderRockOutcrop(canvas, size, camera, item.x, worldZ);
            break;
          case SceneryType.slalomPole:
            _renderSlalomPole(canvas, size, camera, item.x, worldZ);
            break;
          case SceneryType.snowCannon:
            _renderSnowCannon(canvas, size, camera, item.x, worldZ);
            break;
          case SceneryType.larchTree:
            _renderSpruceTree(canvas, size, camera, item.x, worldZ);
            break;
        }
      }
    }

    _renderSnowfallParticles(canvas, size, camera, playerZ, time);
  }

  void _renderSpruceTree(Canvas canvas, Size size, Camera3D camera, double x, double z) {
    final pBase = camera.project(x, 0.0, z, size);
    final pTop = camera.project(x, 4.2, z, size);
    if (pBase == null || pTop == null) return;

    final scale = pBase.scale;
    final trunkWidth = 0.28 * scale;

    // Brown trunk (height = 0.8m)
    canvas.drawRect(
      Rect.fromCenter(center: Offset(pBase.x, pBase.y - 0.40 * scale), width: trunkWidth, height: 0.80 * scale),
      _trunkPaint,
    );

    // 3 Foliage Tiers with thick snow blankets
    for (int tier = 0; tier < 3; tier++) {
      final tierY = pBase.y - (0.70 + tier * 0.95) * scale;
      final tierWidth = (2.20 - tier * 0.45) * scale;
      final tierHeight = 1.10 * scale;

      // Green foliage triangle
      final foliage = Path()
        ..moveTo(pBase.x - tierWidth * 0.5, tierY)
        ..lineTo(pBase.x + tierWidth * 0.5, tierY)
        ..lineTo(pBase.x, tierY - tierHeight)
        ..close();
      canvas.drawPath(foliage, _foliagePaint);

      // White snow cap on tier shoulders
      final snow = Path()
        ..moveTo(pBase.x - tierWidth * 0.5, tierY)
        ..lineTo(pBase.x + tierWidth * 0.5, tierY)
        ..lineTo(pBase.x, tierY - tierHeight * 0.45)
        ..close();
      canvas.drawPath(snow, _treeSnowPaint);
    }
  }

  void _renderAlpineChalet(Canvas canvas, Size size, Camera3D camera, double x, double z) {
    final pBase = camera.project(x, 0.0, z, size);
    final pRoof = camera.project(x, 3.8, z, size);
    if (pBase == null || pRoof == null) return;

    final scale = pBase.scale;
    final w = 4.20 * scale;
    final h = 2.40 * scale;

    // Wooden Cabin Wall
    final wallRect = Rect.fromCenter(center: Offset(pBase.x, pBase.y - h * 0.5), width: w, height: h);
    canvas.drawRect(wallRect, _chaletWoodPaint);

    // Glowing Golden Windows
    final winSize = 0.55 * scale;
    canvas.drawRect(Rect.fromLTWH(pBase.x - w * 0.35, pBase.y - h * 0.7, winSize, winSize), _chaletWindowPaint);
    canvas.drawRect(Rect.fromLTWH(pBase.x + w * 0.15, pBase.y - h * 0.7, winSize, winSize), _chaletWindowPaint);

    // A-Frame Steep Snow Roof
    final roof = Path()
      ..moveTo(pBase.x - w * 0.65, pBase.y - h * 0.85)
      ..lineTo(pBase.x + w * 0.65, pBase.y - h * 0.85)
      ..lineTo(pBase.x, pBase.y - h * 1.55)
      ..close();
    canvas.drawPath(roof, _chaletRoofPaint);
  }

  void _renderSkiLiftPylon(Canvas canvas, Size size, Camera3D camera, double x, double z, double time) {
    final pBase = camera.project(x, 0.0, z, size);
    final pTop = camera.project(x, 5.5, z, size);
    if (pBase == null || pTop == null) return;

    final scale = pBase.scale;

    // Steel tower pole
    final polePaint = Paint()
      ..color = _metalPylonPaint.color
      ..strokeWidth = 0.14 * scale
      ..style = PaintingStyle.stroke;
    canvas.drawLine(Offset(pBase.x, pBase.y), Offset(pTop.x, pTop.y), polePaint);

    // Crossbeam
    final beamHalfWidth = 1.40 * scale;
    canvas.drawLine(
      Offset(pTop.x - beamHalfWidth, pTop.y),
      Offset(pTop.x + beamHalfWidth, pTop.y),
      polePaint,
    );

    // Overhead Haul Cable spanning into distance
    final pCableFar = camera.project(x, 5.5, z + 28.0, size);
    if (pCableFar != null) {
      canvas.drawLine(Offset(pTop.x - beamHalfWidth, pTop.y), Offset(pCableFar.x - beamHalfWidth * 0.5, pCableFar.y), _cablePaint);
      canvas.drawLine(Offset(pTop.x + beamHalfWidth, pTop.y), Offset(pCableFar.x + beamHalfWidth * 0.5, pCableFar.y), _cablePaint);
    }
  }

  void _renderRockOutcrop(Canvas canvas, Size size, Camera3D camera, double x, double z) {
    final pBase = camera.project(x, 0.0, z, size);
    if (pBase == null) return;

    final scale = pBase.scale;
    final rockPath = Path()
      ..moveTo(pBase.x - 1.20 * scale, pBase.y)
      ..lineTo(pBase.x - 0.70 * scale, pBase.y - 0.90 * scale)
      ..lineTo(pBase.x + 0.20 * scale, pBase.y - 1.25 * scale)
      ..lineTo(pBase.x + 0.90 * scale, pBase.y - 0.60 * scale)
      ..lineTo(pBase.x + 1.25 * scale, pBase.y)
      ..close();
    canvas.drawPath(rockPath, _rockPaint);

    // Snow dusting on rock top
    final snowPath = Path()
      ..moveTo(pBase.x - 0.70 * scale, pBase.y - 0.90 * scale)
      ..lineTo(pBase.x + 0.20 * scale, pBase.y - 1.25 * scale)
      ..lineTo(pBase.x + 0.90 * scale, pBase.y - 0.60 * scale)
      ..lineTo(pBase.x + 0.70 * scale, pBase.y - 0.50 * scale)
      ..lineTo(pBase.x + 0.10 * scale, pBase.y - 1.00 * scale)
      ..lineTo(pBase.x - 0.50 * scale, pBase.y - 0.75 * scale)
      ..close();
    canvas.drawPath(snowPath, _treeSnowPaint);
  }

  void _renderSlalomPole(Canvas canvas, Size size, Camera3D camera, double x, double z) {
    final pBase = camera.project(x, 0.0, z, size);
    final pTop = camera.project(x, 1.8, z, size);
    if (pBase == null || pTop == null) return;

    final scale = pBase.scale;
    final isRed = (z.toInt() % 24) < 12;
    final polePaint = Paint()
      ..color = isRed ? const Color(0xFFE63946) : const Color(0xFF1D3557)
      ..strokeWidth = 0.08 * scale
      ..style = PaintingStyle.stroke;

    canvas.drawLine(Offset(pBase.x, pBase.y), Offset(pTop.x, pTop.y), polePaint);

    // Flag banner
    final flag = Path()
      ..moveTo(pTop.x, pTop.y)
      ..lineTo(pTop.x + (isRed ? 0.35 : -0.35) * scale, pTop.y + 0.15 * scale)
      ..lineTo(pTop.x, pTop.y + 0.30 * scale)
      ..close();
    canvas.drawPath(flag, Paint()..color = isRed ? const Color(0xFFE63946) : const Color(0xFF1D3557));
  }

  void _renderSnowCannon(Canvas canvas, Size size, Camera3D camera, double x, double z) {
    final pBase = camera.project(x, 0.0, z, size);
    final pTop = camera.project(x, 1.8, z, size);
    if (pBase == null || pTop == null) return;

    final scale = pBase.scale;
    // Tripod stand
    final standPaint = Paint()
      ..color = const Color(0xFFFFB703)
      ..strokeWidth = 0.07 * scale
      ..style = PaintingStyle.stroke;
    canvas.drawLine(Offset(pBase.x - 0.35 * scale, pBase.y), Offset(pTop.x, pTop.y), standPaint);
    canvas.drawLine(Offset(pBase.x + 0.35 * scale, pBase.y), Offset(pTop.x, pTop.y), standPaint);

    // Cannon cylinder
    final barrelPaint = Paint()..color = const Color(0xFF333333);
    canvas.drawCircle(Offset(pTop.x, pTop.y), 0.22 * scale, barrelPaint);
  }

  void _renderSnowfallParticles(Canvas canvas, Size size, Camera3D camera, double playerZ, double time) {
    for (int i = 0; i < _snowflakes.length; i++) {
      final flake = _snowflakes[i];
      final flakeZ = camera.z + ((flake.x * 2.0 + time * 12.0) % 24.0) + 1.0;
      final flakeX = flake.x + math.sin(time * 2.0 + i) * 1.5;
      final flakeY = 5.0 - ((flake.y + time * 2.5) % 5.0);

      final pt = camera.project(flakeX, flakeY, flakeZ, size);
      if (pt != null) {
        canvas.drawCircle(Offset(pt.x, pt.y), math.max(1.0, 0.04 * pt.scale), _snowParticlePaint);
      }
    }
  }
}
