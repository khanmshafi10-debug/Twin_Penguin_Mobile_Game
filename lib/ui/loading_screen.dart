import 'dart:async';
import 'dart:math' as math;
import 'package:flutter/material.dart';
import 'widgets/cartoon_text.dart';
import 'widgets/game_logo.dart';

/// Arcade-style loading screen: a short brand splash, then full-screen key art
/// (the twin penguins under an aurora) with the logo, falling snow, rotating
/// tips and a chunky progress bar. Fades out once the engine is ready.
class LoadingScreen extends StatefulWidget {
  final bool isReady;
  final VoidCallback onDismissed;

  /// Real model-loading progress (0..1) reported by the 3D engine, if known.
  final double? progress;

  const LoadingScreen({
    super.key,
    required this.isReady,
    required this.onDismissed,
    this.progress,
  });

  static const String keyArtAsset = 'assets/ui/loading_keyart.jpg';

  @override
  State<LoadingScreen> createState() => _LoadingScreenState();
}

class _LoadingScreenState extends State<LoadingScreen> with TickerProviderStateMixin {
  late final AnimationController _introController; // splash logo pop + fade to art
  late final AnimationController _zoomController; // slow push-in on the key art
  late final AnimationController _loopController; // snow, bar stripes, logo float
  late final AnimationController _progressController;
  late final AnimationController _exitController;

  late final Animation<double> _logoPop;
  late final Animation<double> _splashFade;
  late final Animation<double> _progressAnimation;

  Timer? _tipTimer;
  int _tipIndex = 0;
  bool _exiting = false;

  static const List<String> tips = [
    'Swipe up to jump over logs and rocks!',
    'Swipe down to slide under icy arches!',
    'Swipe left or right to switch lanes!',
    'Move both penguins together for a Perfect Duo combo!',
    'Try the JUNGLE and SPLIT maps from the menu!',
    'Play online: each friend controls one penguin!',
    'Visit the Wardrobe to dress up your duo!',
  ];

  @override
  void initState() {
    super.initState();
    _introController = AnimationController(vsync: this, duration: const Duration(milliseconds: 1500))..forward();
    _logoPop = CurvedAnimation(parent: _introController, curve: const Interval(0.0, 0.4, curve: Curves.easeOutBack));
    _splashFade = Tween<double>(begin: 1, end: 0).animate(
      CurvedAnimation(parent: _introController, curve: const Interval(0.68, 1.0, curve: Curves.easeInOut)),
    );
    _zoomController = AnimationController(vsync: this, duration: const Duration(seconds: 16))..forward();
    _loopController = AnimationController(vsync: this, duration: const Duration(seconds: 9))..repeat();
    _progressController = AnimationController(vsync: this, duration: const Duration(milliseconds: 2400))..forward();
    _progressAnimation = CurvedAnimation(parent: _progressController, curve: Curves.easeOutCubic);
    _exitController = AnimationController(vsync: this, duration: const Duration(milliseconds: 600));
    _exitController.addStatusListener((status) {
      if (status == AnimationStatus.completed) widget.onDismissed();
    });
    _tipTimer = Timer.periodic(const Duration(milliseconds: 3400), (_) {
      if (mounted) setState(() => _tipIndex = (_tipIndex + 1) % tips.length);
    });
    // Built when the engine is already ready (e.g. the screen was rebuilt):
    // leave right away instead of waiting for a change that never comes.
    if (widget.isReady) _startExit();
  }

  /// Fill the bar, then fade out. Plain timers rather than chained animation
  /// futures, so an interrupted animation can never leave the screen stuck.
  void _startExit() {
    if (_exiting) return;
    _exiting = true;
    _progressController.animateTo(1.0, duration: const Duration(milliseconds: 300));
    Timer(const Duration(milliseconds: 500), () {
      if (mounted) _exitController.forward();
    });
  }

  @override
  void didUpdateWidget(covariant LoadingScreen oldWidget) {
    super.didUpdateWidget(oldWidget);
    if (widget.isReady) _startExit();
  }

  @override
  void dispose() {
    _tipTimer?.cancel();
    _introController.dispose();
    _zoomController.dispose();
    _loopController.dispose();
    _progressController.dispose();
    _exitController.dispose();
    super.dispose();
  }

  double get _shownProgress {
    final simulated = math.min(0.95, _progressAnimation.value);
    final real = widget.progress;
    // Follow the engine's real progress once it reports any, so the bar
    // doesn't park at 95% while models are still loading.
    if (widget.isReady) return 1.0;
    if (real == null) return simulated;
    return math.min(0.98, math.max(real, simulated * 0.12));
  }

  @override
  Widget build(BuildContext context) {
    final size = MediaQuery.sizeOf(context);
    final dpr = MediaQuery.devicePixelRatioOf(context);
    // Decode the art no bigger than the screen needs (saves memory on small phones).
    final decodeWidth = math.min(2400, (size.width * dpr * 1.1).round()).clamp(320, 2400);
    final logoWidth = math.min(size.width * 0.37, size.height * 0.84).clamp(190.0, 480.0);
    final barWidth = math.min(size.width * 0.5, 480.0).clamp(220.0, 480.0);

    return AnimatedBuilder(
      animation: _exitController,
      builder: (context, child) => Opacity(
        opacity: 1 - Curves.easeOut.transform(_exitController.value),
        child: Transform.scale(scale: 1 + 0.06 * Curves.easeOutCubic.transform(_exitController.value), child: child),
      ),
      child: ColoredBox(
        color: const Color(0xFF071233),
        child: Stack(
          fit: StackFit.expand,
          children: [
            // 1. Key art with a slow cinematic push-in
            AnimatedBuilder(
              animation: _zoomController,
              builder: (context, child) => Transform.scale(
                scale: 1.0 + 0.045 * Curves.easeOut.transform(_zoomController.value),
                alignment: const Alignment(0, -0.2),
                child: child,
              ),
              child: Image.asset(
                LoadingScreen.keyArtAsset,
                fit: BoxFit.cover,
                alignment: const Alignment(0, 0.25),
                cacheWidth: decodeWidth,
                filterQuality: FilterQuality.medium,
                gaplessPlayback: true,
                errorBuilder: (context, error, stack) => const DecoratedBox(
                  decoration: BoxDecoration(
                    gradient: LinearGradient(
                      begin: Alignment.topCenter,
                      end: Alignment.bottomCenter,
                      colors: [Color(0xFF071233), Color(0xFF1B3A78), Color(0xFFDDEBFF)],
                    ),
                  ),
                ),
              ),
            ),
            // 2. Shading for legibility (logo on top, bar at the bottom)
            const DecoratedBox(
              decoration: BoxDecoration(
                gradient: LinearGradient(
                  begin: Alignment.topCenter,
                  end: Alignment.bottomCenter,
                  colors: [Color(0x99040A22), Color(0x00040A22), Color(0x00040A22), Color(0xB3071233)],
                  stops: [0.0, 0.34, 0.66, 1.0],
                ),
              ),
            ),
            // 3. Falling snow
            RepaintBoundary(
              child: CustomPaint(painter: _SnowPainter(_loopController)),
            ),
            // 4. Logo, gently floating
            Align(
              alignment: const Alignment(0, -0.93),
              child: AnimatedBuilder(
                animation: _loopController,
                builder: (context, child) => Transform.translate(
                  offset: Offset(0, math.sin(_loopController.value * math.pi * 6) * 3.5),
                  child: child,
                ),
                child: GameLogo(width: logoWidth),
              ),
            ),
            // 5. Tip + progress bar
            Positioned(
              left: 16,
              right: 16,
              bottom: math.max(14, size.height * 0.05),
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  AnimatedSwitcher(
                    duration: const Duration(milliseconds: 450),
                    transitionBuilder: (child, animation) => FadeTransition(
                      opacity: animation,
                      child: SlideTransition(
                        position: Tween<Offset>(begin: const Offset(0, 0.4), end: Offset.zero).animate(animation),
                        child: child,
                      ),
                    ),
                    child: _TipLine(key: ValueKey<int>(_tipIndex), text: tips[_tipIndex]),
                  ),
                  const SizedBox(height: 10),
                  AnimatedBuilder(
                    animation: Listenable.merge([_progressAnimation, _loopController]),
                    builder: (context, _) => _ChunkyProgressBar(
                      width: barWidth,
                      progress: _shownProgress,
                      phase: _loopController.value,
                    ),
                  ),
                ],
              ),
            ),
            // 6. Brand splash on top, fading into the art
            IgnorePointer(
              child: FadeTransition(
                opacity: _splashFade,
                child: DecoratedBox(
                  decoration: const BoxDecoration(
                    gradient: RadialGradient(
                      radius: 1.1,
                      colors: [Color(0xFF34B5F0), Color(0xFF1C93DA), Color(0xFF1279C2)],
                      stops: [0.0, 0.6, 1.0],
                    ),
                  ),
                  child: Center(
                    child: ScaleTransition(
                      scale: Tween<double>(begin: 0.7, end: 1.0).animate(_logoPop),
                      child: GameLogo(width: math.min(size.width * 0.5, 560), mono: true),
                    ),
                  ),
                ),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _TipLine extends StatelessWidget {
  final String text;
  const _TipLine({super.key, required this.text});

  @override
  Widget build(BuildContext context) {
    const shadow = [Shadow(color: Color(0xCC000000), offset: Offset(0, 1.5), blurRadius: 3)];
    return Text.rich(
      TextSpan(children: [
        const TextSpan(
          text: 'TIP  ',
          style: TextStyle(color: Color(0xFFFFC21A), fontWeight: FontWeight.w900, letterSpacing: 1.2, shadows: shadow),
        ),
        TextSpan(
          text: text,
          style: const TextStyle(color: Colors.white, fontWeight: FontWeight.w800, shadows: shadow),
        ),
      ]),
      textAlign: TextAlign.center,
      maxLines: 1,
      overflow: TextOverflow.ellipsis,
      style: const TextStyle(fontSize: 13),
    );
  }
}

/// Dark rounded frame, glossy orange fill with moving stripes, % in the middle.
class _ChunkyProgressBar extends StatelessWidget {
  final double width;
  final double progress;
  final double phase;

  const _ChunkyProgressBar({required this.width, required this.progress, required this.phase});

  @override
  Widget build(BuildContext context) {
    const height = 30.0;
    const inset = 4.0;
    final p = progress.clamp(0.0, 1.0);
    return Container(
      width: width,
      height: height,
      decoration: BoxDecoration(
        color: const Color(0xFF0E1A36),
        borderRadius: BorderRadius.circular(height / 2),
        border: Border.all(color: Colors.white, width: 2.5),
        boxShadow: const [BoxShadow(color: Color(0x80000000), blurRadius: 8, offset: Offset(0, 4))],
      ),
      child: Padding(
        padding: const EdgeInsets.all(inset - 1.5),
        child: Stack(
          children: [
            ClipRRect(
              borderRadius: BorderRadius.circular(height / 2),
              child: Align(
                alignment: Alignment.centerLeft,
                child: FractionallySizedBox(
                  widthFactor: math.max(p, 0.07),
                  heightFactor: 1,
                  child: CustomPaint(painter: _BarFillPainter(phase)),
                ),
              ),
            ),
            Center(
              child: CartoonText(
                '${(p * 100).round()}%',
                fontSize: 15,
                strokeWidth: 4,
                stroke: const Color(0xFF0E1A36),
                shadowOffset: const Offset(0, 1.5),
              ),
            ),
          ],
        ),
      ),
    );
  }
}

class _BarFillPainter extends CustomPainter {
  final double phase;
  _BarFillPainter(this.phase);

  @override
  void paint(Canvas canvas, Size size) {
    final rect = Offset.zero & size;
    final r = RRect.fromRectAndRadius(rect, Radius.circular(size.height / 2));
    canvas.drawRRect(
      r,
      Paint()
        ..shader = const LinearGradient(
          begin: Alignment.topCenter,
          end: Alignment.bottomCenter,
          colors: [Color(0xFFFFC65A), Color(0xFFFF9A0E), Color(0xFFF06A00)],
          stops: [0.0, 0.5, 1.0],
        ).createShader(rect),
    );
    canvas.save();
    canvas.clipRRect(r);
    // moving diagonal stripes
    final stripe = Paint()..color = const Color(0x2EFFFFFF);
    final step = size.height * 1.3;
    final shift = (phase * 12 % 1.0) * step;
    for (double x = -size.height * 2 + shift; x < size.width + size.height; x += step) {
      final path = Path()
        ..moveTo(x, size.height)
        ..lineTo(x + size.height * 0.6, size.height)
        ..lineTo(x + size.height * 1.3, 0)
        ..lineTo(x + size.height * 0.7, 0)
        ..close();
      canvas.drawPath(path, stripe);
    }
    // glossy top highlight
    canvas.drawRRect(
      RRect.fromRectAndRadius(
        Rect.fromLTWH(size.height * 0.3, size.height * 0.12, math.max(0, size.width - size.height * 0.6), size.height * 0.3),
        Radius.circular(size.height * 0.15),
      ),
      Paint()..color = const Color(0x55FFFFFF),
    );
    canvas.restore();
  }

  @override
  bool shouldRepaint(covariant _BarFillPainter old) => old.phase != phase;
}

/// Light snowfall in three depth layers; loops seamlessly with [repaint].
class _SnowPainter extends CustomPainter {
  final Animation<double> anim;
  _SnowPainter(this.anim) : super(repaint: anim);

  static final List<_Flake> _flakes = () {
    final rnd = math.Random(2026);
    return List.generate(70, (i) {
      final layer = i % 3; // 0 far, 2 near
      return _Flake(
        x: rnd.nextDouble(),
        y: rnd.nextDouble(),
        radius: 0.9 + layer * 0.9 + rnd.nextDouble() * 0.8,
        cycles: 1 + layer + rnd.nextInt(2),
        sway: 6 + rnd.nextDouble() * 14,
        swayPhase: rnd.nextDouble() * math.pi * 2,
        alpha: 0.35 + layer * 0.2,
      );
    });
  }();

  @override
  void paint(Canvas canvas, Size size) {
    final t = anim.value;
    final paint = Paint();
    for (final f in _flakes) {
      final y = ((f.y + t * f.cycles) % 1.0) * (size.height + 20) - 10;
      final x = f.x * size.width + math.sin(t * math.pi * 2 * f.cycles + f.swayPhase) * f.sway;
      paint.color = Colors.white.withValues(alpha: f.alpha);
      canvas.drawCircle(Offset(x, y), f.radius, paint);
    }
  }

  @override
  bool shouldRepaint(covariant _SnowPainter old) => false;
}

class _Flake {
  final double x, y, radius, sway, swayPhase, alpha;
  final int cycles;
  const _Flake({
    required this.x,
    required this.y,
    required this.radius,
    required this.cycles,
    required this.sway,
    required this.swayPhase,
    required this.alpha,
  });
}
