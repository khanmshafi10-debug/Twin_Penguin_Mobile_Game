import 'dart:math' as math;
import 'dart:ui' show lerpDouble;

import 'package:flutter/material.dart';

import '../../game/models/game_models.dart';

/// Flies a food icon from where the penguin ate it into the HUD food counter.
///
/// The engine reports each pickup's screen position (0..1). Each flight arcs
/// up to the counter found through [targetKey], shrinking as it goes, and a
/// "+points" label floats up at the pickup spot. [onArrive] fires when an icon
/// lands, so the counter only ticks up as the food reaches it. The layer
/// never takes touches.
class FoodFlyLayer extends StatefulWidget {
  final GlobalKey targetKey;
  final VoidCallback onArrive;

  const FoodFlyLayer({super.key, required this.targetKey, required this.onArrive});

  @override
  State<FoodFlyLayer> createState() => FoodFlyLayerState();
}

class _Flight {
  final Offset from;
  final Offset to;
  final FoodPickup pickup;
  final AnimationController controller;
  _Flight(this.from, this.to, this.pickup, this.controller);
}

class FoodFlyLayerState extends State<FoodFlyLayer> with TickerProviderStateMixin {
  static const int _maxFlights = 16;
  final List<_Flight> _flights = [];

  /// Icons still on their way to the counter.
  int get inFlight => _flights.length;

  void launch(FoodPickup p) {
    final size = context.size;
    if (!mounted || size == null || _flights.length >= _maxFlights) {
      widget.onArrive();
      return;
    }
    final controller = AnimationController(
      vsync: this,
      duration: Duration(milliseconds: p.gold ? 720 : 580),
    );
    // Measured here, at event time: render boxes must not be read while the
    // tree is being laid out.
    final flight = _Flight(
      Offset(p.x.clamp(0.0, 1.0) * size.width, p.y.clamp(0.0, 1.0) * size.height),
      _target(size),
      p,
      controller,
    );
    controller.addStatusListener((status) {
      if (status != AnimationStatus.completed) return;
      widget.onArrive();
      if (mounted) setState(() => _flights.remove(flight));
      controller.dispose();
    });
    setState(() => _flights.add(flight));
    controller.forward();
  }

  Offset _target(Size size) {
    final targetBox = widget.targetKey.currentContext?.findRenderObject() as RenderBox?;
    final me = context.findRenderObject() as RenderBox?;
    if (targetBox != null && targetBox.attached && targetBox.hasSize && me != null && me.attached) {
      // The counter's icon sits at its left end.
      final iconCentre = Offset(targetBox.size.height * 0.5 + 4, targetBox.size.height / 2);
      return me.globalToLocal(targetBox.localToGlobal(iconCentre));
    }
    return Offset(size.width * 0.2, 32);
  }

  @override
  void dispose() {
    for (final f in _flights) {
      f.controller.dispose();
    }
    super.dispose();
  }

  static String _emoji(String kind) {
    switch (kind) {
      case 'krill':
        return '🦐';
      case 'crab':
        return '🦀';
      case 'squid':
        return '🦑';
      case 'jelly':
        return '🪼';
      default:
        return '🐟';
    }
  }

  @override
  Widget build(BuildContext context) {
    final size = MediaQuery.sizeOf(context);
    final unit = (math.min(size.width, size.height) / 411).clamp(0.75, 1.4).toDouble();
    return IgnorePointer(
      child: Stack(
        clipBehavior: Clip.none,
        children: [
          for (final f in _flights) ..._flightWidgets(f, f.to, unit),
        ],
      ),
    );
  }

  List<Widget> _flightWidgets(_Flight f, Offset target, double unit) {
    final p = f.pickup;
    final tint = Color(0xFF000000 | p.tint);
    final iconSize = (p.gold ? 44.0 : 36.0) * unit;
    return [
      // "+points" floats up where the food was eaten.
      AnimatedBuilder(
        animation: f.controller,
        builder: (context, _) {
          final t = f.controller.value;
          return Positioned(
            left: f.from.dx - 30 * unit,
            top: f.from.dy - 30 * unit - 46 * unit * Curves.easeOut.transform(t),
            width: 60 * unit,
            child: Opacity(
              opacity: (1 - t).clamp(0.0, 1.0),
              child: Text(
                '+${p.value}',
                textAlign: TextAlign.center,
                style: TextStyle(
                  color: p.gold ? const Color(0xFFFFD34D) : Colors.white,
                  fontSize: (p.gold ? 22 : 17) * unit,
                  fontWeight: FontWeight.w900,
                  shadows: const [Shadow(color: Color(0xAA000000), blurRadius: 4, offset: Offset(0, 2))],
                ),
              ),
            ),
          );
        },
      ),
      // The icon arcs up into the counter.
      AnimatedBuilder(
        animation: f.controller,
        builder: (context, _) {
          final t = f.controller.value;
          final e = Curves.easeInCubic.transform(t);
          // Quadratic Bezier with a control point above both ends.
          final control = Offset(
            (f.from.dx + target.dx) / 2 + (target.dx - f.from.dx) * -0.15,
            math.min(f.from.dy, target.dy) - 90 * unit,
          );
          final a = Offset.lerp(f.from, control, e)!;
          final b = Offset.lerp(control, target, e)!;
          final pos = Offset.lerp(a, b, e)!;
          final pop = Curves.easeOutBack.transform((t / 0.22).clamp(0.0, 1.0));
          final scale = lerpDouble(1.15, 0.55, e)! * pop;
          return Positioned(
            left: pos.dx - iconSize / 2,
            top: pos.dy - iconSize / 2,
            child: Transform.scale(
              scale: scale,
              child: Container(
                width: iconSize,
                height: iconSize,
                alignment: Alignment.center,
                decoration: BoxDecoration(
                  shape: BoxShape.circle,
                  gradient: RadialGradient(
                    colors: p.gold
                        ? const [Color(0xFFFFF3B0), Color(0xFFFFB703)]
                        : [Color.lerp(tint, Colors.white, 0.55)!, tint.withValues(alpha: 0.95)],
                  ),
                  border: Border.all(color: Colors.white.withValues(alpha: 0.85), width: 1.6),
                  boxShadow: [
                    BoxShadow(
                      color: (p.gold ? const Color(0xFFFFC93C) : tint).withValues(alpha: 0.6),
                      blurRadius: 12 * unit,
                    ),
                  ],
                ),
                child: Text(_emoji(p.kind), style: TextStyle(fontSize: iconSize * 0.52)),
              ),
            ),
          );
        },
      ),
    ];
  }
}
