import 'dart:math' as math;
import 'package:flutter/material.dart';

/// Projected 2D screen point with depth and scale information.
class ScreenPoint {
  final double x;
  final double y;
  final double depth;
  final double scale;

  const ScreenPoint({
    required this.x,
    required this.y,
    required this.depth,
    required this.scale,
  });
}

/// 3D Camera for perspective projection in pure Dart.
/// Uses standard camera matrix math: translation, downward pitch, and FOV scaling.
class Camera3D {
  double x = 0.0;
  double y = 1.85; // Camera height above ground
  double z = -5.0; // Distance behind player

  double pitch = 0.16; // ~9.2° downward pitch to view track comfortably
  double shake = 0.0;
  final math.Random _random = math.Random();

  void update(double deltaTime, double leftPenguinX, double rightPenguinX, double playerZ) {
    // Smooth camera center follow between both penguins
    final targetX = (leftPenguinX + rightPenguinX) * 0.35;
    x += (targetX - x) * math.min(1.0, deltaTime * 8.0);

    // Follow player along Z track
    z = playerZ - 5.0;

    // Decay screen shake
    if (shake > 0.0) {
      shake = math.max(0.0, shake - deltaTime * 4.0);
    }
  }

  void triggerShake([double intensity = 0.35]) {
    shake = intensity;
  }

  /// Project a 3D world coordinate into 2D canvas coordinates.
  ScreenPoint? project(double wx, double wy, double wz, Size screenSize) {
    final rx = wx - x;
    final ry = wy - y;
    final rz = wz - z;

    // Rotate point around X-axis by camera pitch
    final cosP = math.cos(pitch);
    final sinP = math.sin(pitch);

    final rotY = ry * cosP - rz * sinP;
    final rotZ = ry * sinP + rz * cosP;

    if (rotZ <= 0.3) return null; // Behind camera

    // Perspective focal length
    final focalLength = screenSize.height * 0.78;
    final scale = focalLength / rotZ;

    double shakeX = 0.0;
    double shakeY = 0.0;
    if (shake > 0.0) {
      shakeX = (_random.nextDouble() - 0.5) * shake * 18.0;
      shakeY = (_random.nextDouble() - 0.5) * shake * 18.0;
    }

    final sx = (screenSize.width * 0.5) + (rx / rotZ) * focalLength + shakeX;
    final sy = (screenSize.height * 0.36) - (rotY / rotZ) * focalLength + shakeY;

    return ScreenPoint(x: sx, y: sy, depth: rotZ, scale: scale);
  }
}
