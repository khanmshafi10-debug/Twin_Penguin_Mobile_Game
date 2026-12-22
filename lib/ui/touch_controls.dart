import 'dart:async';

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

import '../game/models/game_models.dart';

/// Button-free controls: the left half of the screen steers the left penguin,
/// the right half the right penguin.
///
/// Swipe up = jump, swipe down = slide, swipe left / right = change lane,
/// quick tap = jump. A swipe fires as soon as the finger has moved far enough
/// (no waiting for release), and both thumbs work at the same time. A small
/// hint shows for the first seconds of every run, then fades away.
class TouchControls extends StatefulWidget {
  final void Function(GameSide side, GameAction action) onAction;

  /// Online: the whole screen steers this player's own penguin.
  final GameSide? localSide;

  const TouchControls({
    super.key,
    required this.onAction,
    this.localSide,
  });

  @override
  State<TouchControls> createState() => _TouchControlsState();
}

class _Touch {
  final Offset start;
  final GameSide side;
  final DateTime at;
  bool fired = false;

  _Touch(this.start, this.side) : at = DateTime.now();
}

class _TouchControlsState extends State<TouchControls> {
  final Map<int, _Touch> _touches = {};
  bool _showHint = true;
  Timer? _hintTimer;

  @override
  void initState() {
    super.initState();
    _hintTimer = Timer(const Duration(milliseconds: 5500), () {
      if (mounted) setState(() => _showHint = false);
    });
  }

  @override
  void dispose() {
    _hintTimer?.cancel();
    super.dispose();
  }

  double get _threshold => 22 * (MediaQuery.sizeOf(context).shortestSide / 411.0).clamp(0.8, 1.4);

  void _fire(GameSide side, GameAction action) {
    HapticFeedback.selectionClick();
    widget.onAction(side, action);
  }

  void _down(PointerDownEvent e, double width) {
    // The top strip belongs to the HUD (pause, sound): not a steering touch.
    if (e.localPosition.dy < 64 * (MediaQuery.sizeOf(context).shortestSide / 411.0).clamp(0.75, 1.25)) return;
    _touches[e.pointer] = _Touch(
      e.localPosition,
      widget.localSide ?? (e.localPosition.dx < width / 2 ? GameSide.left : GameSide.right),
    );
  }

  void _move(PointerMoveEvent e) {
    final t = _touches[e.pointer];
    if (t == null || t.fired) return;
    final d = e.localPosition - t.start;
    if (d.distance < _threshold) return;
    t.fired = true;
    final GameAction action;
    if (d.dy.abs() > d.dx.abs()) {
      action = d.dy < 0 ? GameAction.jump : GameAction.slide;
    } else {
      action = d.dx < 0 ? GameAction.left : GameAction.right;
    }
    _fire(t.side, action);
  }

  void _up(PointerEvent e) {
    final t = _touches.remove(e.pointer);
    if (t == null || t.fired) return;
    // A short tap that never became a swipe = jump.
    if (DateTime.now().difference(t.at) < const Duration(milliseconds: 300)) _fire(t.side, GameAction.jump);
  }

  @override
  Widget build(BuildContext context) {
    final s = (MediaQuery.sizeOf(context).shortestSide / 411.0).clamp(0.75, 1.25).toDouble();
    return Positioned.fill(
      child: LayoutBuilder(
        builder: (context, box) => Listener(
          behavior: HitTestBehavior.translucent,
          onPointerDown: (e) => _down(e, box.maxWidth),
          onPointerMove: _move,
          onPointerUp: _up,
          onPointerCancel: (e) => _touches.remove(e.pointer),
          child: IgnorePointer(
            child: AnimatedOpacity(
              opacity: _showHint ? 1 : 0,
              duration: const Duration(milliseconds: 600),
              child: Align(
                alignment: const Alignment(0, .78),
                child: widget.localSide != null
                    ? _Hint(
                        scale: s,
                        color: widget.localSide == GameSide.left ? const Color(0xFF3FC7E8) : const Color(0xFFFF9F4D),
                      )
                    : Row(
                        children: [
                          Expanded(child: Center(child: _Hint(scale: s, color: const Color(0xFF3FC7E8)))),
                          Expanded(child: Center(child: _Hint(scale: s, color: const Color(0xFFFF9F4D)))),
                        ],
                      ),
              ),
            ),
          ),
        ),
      ),
    );
  }
}

/// "Swipe to move" reminder shown in each half at the start of a run.
class _Hint extends StatelessWidget {
  final double scale;
  final Color color;

  const _Hint({required this.scale, required this.color});

  @override
  Widget build(BuildContext context) {
    final s = scale;
    return FittedBox(
      fit: BoxFit.scaleDown,
      child: Container(
        padding: EdgeInsets.symmetric(horizontal: 14 * s, vertical: 8 * s),
        decoration: BoxDecoration(
          color: const Color(0xB3102538),
          borderRadius: BorderRadius.circular(30 * s),
          border: Border.all(color: color.withValues(alpha: .85), width: 1.6 * s),
        ),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(Icons.swipe_rounded, color: color, size: 22 * s),
            SizedBox(width: 8 * s),
            Text(
              'SWIPE  ↑ JUMP  ↓ SLIDE  ← →',
              style: TextStyle(color: Colors.white, fontSize: 12.5 * s, fontWeight: FontWeight.w800, letterSpacing: .8),
            ),
          ],
        ),
      ),
    );
  }
}
