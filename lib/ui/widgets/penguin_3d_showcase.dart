import 'dart:async';
import 'dart:math' as math;

import 'package:flutter/material.dart';

/// Renders the actual 3D GLB character model with glowing pedestal,
/// ambient reflection, and razor-sharp, crystal-clear 360° turntable rotation.
class Penguin3DShowcase extends StatefulWidget {
  final String skinId;
  final Color bodyColor;
  final double size;
  final bool isInteractive;
  final bool autoTurntable;
  final VoidCallback? onTap;
  final ValueChanged<double>? onDragRotate;

  /// Draw the built-in glowing pedestal (screens with their own floor turn it off).
  final bool showPedestal;

  const Penguin3DShowcase({
    super.key,
    required this.skinId,
    required this.bodyColor,
    this.size = 180,
    this.isInteractive = true,
    this.autoTurntable = true,
    this.onTap,
    this.onDragRotate,
    this.showPedestal = true,
  });

  @override
  State<Penguin3DShowcase> createState() => _Penguin3DShowcaseState();
}

class _Penguin3DShowcaseState extends State<Penguin3DShowcase>
    with SingleTickerProviderStateMixin {
  late final AnimationController _turnController;

  // 36 true 3D rendered camera angles (every 10.0°)
  static const int _totalFrames = 36;

  // Drag interaction state
  double _dragAngleOffset = 0.0;
  bool _isDragging = false;
  Timer? _resumeTimer;

  @override
  void initState() {
    super.initState();
    // 6.5 seconds per complete 360° rotation: lively, crisp arcade showcase pace
    _turnController = AnimationController(
      vsync: this,
      duration: const Duration(milliseconds: 6500),
    );

    if (widget.autoTurntable) {
      _turnController.repeat();
    }
  }

  @override
  void didChangeDependencies() {
    super.didChangeDependencies();
    _preloadFrames();
  }

  @override
  void didUpdateWidget(Penguin3DShowcase oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (widget.skinId != oldWidget.skinId) {
      _preloadFrames();
    }
    if (widget.autoTurntable != oldWidget.autoTurntable) {
      if (widget.autoTurntable) {
        _turnController.repeat();
      } else {
        _turnController.stop();
      }
    }
  }

  void _preloadFrames() {
    // Pre-cache all 36 true 3D turntable frames into memory for instant, zero-latency rendering
    for (int i = 0; i < _totalFrames; i++) {
      final numStr = i.toString().padLeft(2, '0');
      precacheImage(
        AssetImage('assets/game/images/skins/${widget.skinId}_$numStr.png'),
        context,
      );
    }
  }

  @override
  void dispose() {
    _resumeTimer?.cancel();
    _turnController.dispose();
    super.dispose();
  }

  void _onHorizontalDragStart(DragStartDetails details) {
    if (!widget.isInteractive) return;
    _resumeTimer?.cancel();
    _turnController.stop();
    setState(() {
      _isDragging = true;
    });
  }

  void _onHorizontalDragUpdate(DragUpdateDetails details) {
    if (!widget.isInteractive) return;
    // Positive drag to right rotates the turntable clockwise
    final delta = details.primaryDelta! * 0.016;
    setState(() {
      _dragAngleOffset += delta;
    });
    widget.onDragRotate?.call(delta);
  }

  void _onHorizontalDragEnd(DragEndDetails details) {
    if (!widget.isInteractive) return;
    setState(() {
      _isDragging = false;
    });

    _resumeTimer?.cancel();
    // 650ms inspection pause before smoothly resuming continuous rotation from the current angle
    _resumeTimer = Timer(const Duration(milliseconds: 650), () {
      if (!mounted || _isDragging || !widget.autoTurntable) return;

      // Align the AnimationController value to currentAngle so resuming has zero jump
      final currentAngle =
          (_turnController.value * math.pi * 2 + _dragAngleOffset) %
          (math.pi * 2);
      final safeAngle = currentAngle < 0
          ? currentAngle + math.pi * 2
          : currentAngle;

      _dragAngleOffset = 0.0;
      _turnController.value = (safeAngle / (math.pi * 2)).clamp(0.0, 1.0);
      _turnController.repeat();
    });
  }

  @override
  Widget build(BuildContext context) {
    return GestureDetector(
      onTap: widget.onTap,
      onHorizontalDragStart: _onHorizontalDragStart,
      onHorizontalDragUpdate: _onHorizontalDragUpdate,
      onHorizontalDragEnd: _onHorizontalDragEnd,
      behavior: HitTestBehavior.opaque,
      child: AnimatedBuilder(
        animation: _turnController,
        builder: (context, _) {
          // Continuous rotation angle in radians [0, 2*pi]
          final double baseAngle = _turnController.value * math.pi * 2;
          final double angle = (baseAngle + _dragAngleOffset) % (math.pi * 2);
          final double normalized = angle < 0 ? angle + math.pi * 2 : angle;

          // Map continuous angle cleanly to the closest 3D camera angle frame (0..35)
          final int frameIndex =
              ((normalized / (math.pi * 2)) * _totalFrames).round() %
              _totalFrames;
          final String frameStr = frameIndex.toString().padLeft(2, '0');
          final String assetPath =
              'assets/game/images/skins/${widget.skinId}_$frameStr.png';

          // Subtle floating / breathing bob
          final bob = math.sin(_turnController.value * math.pi * 2) * 4.0;

          return SizedBox(
            width: widget.size,
            height: widget.size,
            child: Stack(
              alignment: Alignment.center,
              children: [
                // 1. Glowing Pedestal on Ground
                if (widget.showPedestal)
                  Positioned(
                    bottom: 6,
                    child: Container(
                      width: widget.size * 0.72,
                      height: widget.size * 0.22,
                      decoration: BoxDecoration(
                        shape: BoxShape.circle,
                        boxShadow: [
                          BoxShadow(
                            color: widget.bodyColor.withValues(alpha: 0.45),
                            blurRadius: 18,
                            spreadRadius: 2,
                          ),
                        ],
                        gradient: RadialGradient(
                          colors: [
                            widget.bodyColor.withValues(alpha: 0.5),
                            const Color(0x33061421),
                            Colors.transparent,
                          ],
                        ),
                        border: Border.all(
                          color: widget.bodyColor.withValues(alpha: 0.7),
                          width: 2.0,
                        ),
                      ),
                    ),
                  ),

                // 2. Crystal-Clear 3D GLB Multi-Angle Turntable (Zero Blur, High Filter Quality)
                Transform.translate(
                  offset: Offset(0, bob - 10),
                  child: Image.asset(
                    assetPath,
                    key: ValueKey(assetPath),
                    gaplessPlayback: true,
                    filterQuality:
                        FilterQuality.high, // Razor-sharp high-DPI scaling
                    isAntiAlias: true,
                    width: widget.size * 0.85,
                    height: widget.size * 0.85,
                    fit: BoxFit.contain,
                    errorBuilder: (context, error, stackTrace) {
                      return Image.asset(
                        'assets/game/images/skins/${widget.skinId}.png',
                        filterQuality: FilterQuality.high,
                        isAntiAlias: true,
                        width: widget.size * 0.85,
                        height: widget.size * 0.85,
                        fit: BoxFit.contain,
                        errorBuilder: (c, e, s) => const Icon(
                          Icons.person_rounded,
                          size: 64,
                          color: Colors.white,
                        ),
                      );
                    },
                  ),
                ),
              ],
            ),
          );
        },
      ),
    );
  }
}

/// Renders the real 3D GLB character thumbnail for cards and menu badges.
class Penguin3DThumbnail extends StatelessWidget {
  final String skinId;
  final Color bodyColor;
  final double size;
  final double angle;

  const Penguin3DThumbnail({
    super.key,
    required this.skinId,
    required this.bodyColor,
    this.size = 64,
    this.angle = 0.0,
  });

  @override
  Widget build(BuildContext context) {
    final assetPath = 'assets/game/images/skins/$skinId.png';

    return Container(
      width: size,
      height: size,
      alignment: Alignment.center,
      child: Transform.rotate(
        angle: angle,
        child: Image.asset(
          assetPath,
          filterQuality: FilterQuality.high,
          isAntiAlias: true,
          width: size,
          height: size,
          fit: BoxFit.contain,
          errorBuilder: (context, error, stackTrace) {
            return const Icon(
              Icons.person_rounded,
              size: 28,
              color: Colors.white,
            );
          },
        ),
      ),
    );
  }
}
