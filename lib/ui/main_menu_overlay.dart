import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

import '../game/models/game_models.dart';
import 'theme/game_theme.dart';
import 'theme/premium_ui.dart';

/// Home screen, drawn over the live 3D alpine scene.
///
/// Layout: a light top/bottom gradient keeps the 3D world visible while text
/// stays readable; title, PLAY and the two secondary actions are centred in
/// the upper area; the bottom shows a name chip under each 3D penguin. All
/// sizes derive from one scale factor, so it fits small phones and tablets.
class MainMenuOverlay extends StatefulWidget {
  final int bestScore;
  final String leftSkinId;
  final String rightSkinId;
  final bool isMuted;
  final VoidCallback onPlay;
  final VoidCallback onSkins;
  final VoidCallback onTutorial;
  final VoidCallback onToggleAudio;

  /// Current map: 'alpine' or 'forest'.
  final String mapId;
  final VoidCallback? onToggleMap;

  /// Opens the "play with a friend" online room screen.
  final VoidCallback? onPlayOnline;

  const MainMenuOverlay({
    super.key,
    required this.bestScore,
    this.leftSkinId = 'character_classic',
    this.rightSkinId = 'character_scarf',
    this.isMuted = false,
    required this.onPlay,
    required this.onSkins,
    required this.onTutorial,
    required this.onToggleAudio,
    this.mapId = 'alpine',
    this.onToggleMap,
    this.onPlayOnline,
  });

  @override
  State<MainMenuOverlay> createState() => _MainMenuOverlayState();
}

/// Scale relative to a 900x410 landscape phone, clamped for tiny and huge screens.
double menuScale(Size size) {
  final s = math.min(size.width / 900, size.height / 410);
  return s.clamp(0.72, 1.6).toDouble();
}

String skinName(String id) =>
    PenguinSkin.availableSkins.firstWhere((s) => s.id == id, orElse: () => PenguinSkin.availableSkins.first).name;

class _MainMenuOverlayState extends State<MainMenuOverlay> with TickerProviderStateMixin {
  late final AnimationController _entrance;
  late final AnimationController _pulse;

  @override
  void initState() {
    super.initState();
    _entrance = AnimationController(vsync: this, duration: const Duration(milliseconds: 800))..forward();
    _pulse = AnimationController(vsync: this, duration: const Duration(milliseconds: 1500))..repeat(reverse: true);
  }

  @override
  void dispose() {
    _entrance.dispose();
    _pulse.dispose();
    super.dispose();
  }

  Animation<double> _interval(double a, double b) =>
      CurvedAnimation(parent: _entrance, curve: Interval(a, b, curve: Curves.easeOutCubic));

  Widget _reveal(Widget child, double a, double b, {double dy = 18}) {
    final anim = _interval(a, b);
    return AnimatedBuilder(
      animation: anim,
      builder: (context, c) => Opacity(
        opacity: anim.value,
        child: Transform.translate(offset: Offset(0, (1 - anim.value) * dy), child: c),
      ),
      child: child,
    );
  }

  @override
  Widget build(BuildContext context) {
    final size = MediaQuery.sizeOf(context);
    final s = menuScale(size);

    return SizedBox.expand(
      child: DecoratedBox(
        // Gentle gradients instead of a dark full-screen vignette: the 3D
        // world stays bright, text keeps its contrast.
        decoration: const BoxDecoration(
          gradient: LinearGradient(
            begin: Alignment.topCenter,
            end: Alignment.bottomCenter,
            stops: [0.0, 0.38, 0.72, 1.0],
            colors: [Color(0xB3061423), Color(0x33061423), Color(0x00061423), Color(0x80061423)],
          ),
        ),
        child: SafeArea(
          minimum: EdgeInsets.symmetric(horizontal: 14 * s, vertical: 8 * s),
          child: Stack(
            children: [
              // Top bar
              Align(
                alignment: Alignment.topCenter,
                child: _reveal(
                  Row(
                    mainAxisAlignment: MainAxisAlignment.spaceBetween,
                    children: [
                      _GlassCircleButton(
                        scale: s,
                        icon: widget.isMuted ? Icons.volume_off_rounded : Icons.volume_up_rounded,
                        tooltip: widget.isMuted ? 'Sound off' : 'Sound on',
                        onTap: () {
                          HapticFeedback.selectionClick();
                          widget.onToggleAudio();
                        },
                      ),
                      _BestChip(scale: s, best: widget.bestScore),
                    ],
                  ),
                  0.0,
                  0.5,
                  dy: -12,
                ),
              ),

              // Title, PLAY, secondary actions
              Align(
                alignment: const Alignment(0, -0.72),
                child: FittedBox(
                  fit: BoxFit.scaleDown,
                  child: Column(
                    mainAxisSize: MainAxisSize.min,
                    children: [
                      _reveal(_Title(scale: s), 0.0, 0.6, dy: -16),
                      SizedBox(height: 8 * s),
                      _reveal(_Tagline(scale: s), 0.15, 0.7),
                      SizedBox(height: 8 * s),
                      _reveal(
                        Row(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            _playButton(s),
                            if (widget.onPlayOnline != null) ...[
                              SizedBox(width: 10 * s),
                              GlossyButton(
                                label: 'PLAY WITH FRIEND',
                                icon: Icons.people_alt_rounded,
                                colors: GlossyButton.cyan,
                                lip: GlossyButton.cyanLip,
                                glow: GlossyButton.cyanGlow,
                                width: 250 * s,
                                height: 58,
                                scale: s,
                                onTap: () {
                                  HapticFeedback.selectionClick();
                                  widget.onPlayOnline!();
                                },
                              ),
                            ],
                          ],
                        ),
                        0.3,
                        0.85,
                      ),
                      SizedBox(height: 6 * s),
                      _reveal(
                        Row(
                          mainAxisSize: MainAxisSize.min,
                          children: [
                            _GlassPill(
                              scale: s,
                              icon: Icons.checkroom_rounded,
                              label: 'PENGUIN WARDROBE',
                              accent: GameTheme.cyanLeft,
                              onTap: () {
                                HapticFeedback.selectionClick();
                                widget.onSkins();
                              },
                            ),
                            SizedBox(width: 12 * s),
                            _GlassPill(
                              scale: s,
                              icon: Icons.school_rounded,
                              label: 'HOW TO PLAY',
                              accent: const Color(0xFF8BE3FF),
                              onTap: () {
                                HapticFeedback.selectionClick();
                                widget.onTutorial();
                              },
                            ),
                            if (widget.onToggleMap != null) ...[
                              SizedBox(width: 12 * s),
                              // Map picker: the 3D world behind swaps instantly.
                              _GlassPill(
                                scale: s,
                                icon: switch (widget.mapId) {
                                  'forest' => Icons.forest_rounded,
                                  'split' => Icons.vertical_split_rounded,
                                  _ => Icons.landscape_rounded,
                                },
                                label: switch (widget.mapId) {
                                  'forest' => 'MAP: JUNGLE',
                                  'split' => 'MAP: SPLIT',
                                  _ => 'MAP: ALPINE',
                                },
                                accent: switch (widget.mapId) {
                                  'forest' => const Color(0xFF7BD389),
                                  'split' => const Color(0xFFFFB347),
                                  _ => const Color(0xFFBFE9FF),
                                },
                                onTap: () {
                                  HapticFeedback.selectionClick();
                                  widget.onToggleMap!();
                                },
                              ),
                            ],
                          ],
                        ),
                        0.45,
                        1.0,
                      ),
                    ],
                  ),
                ),
              ),

              // Name chips sit under the two 3D penguins (left / right lanes).
              Align(
                alignment: const Alignment(-0.38, 1),
                child: _reveal(
                  _PenguinChip(
                    scale: s,
                    side: 'LEFT',
                    name: skinName(widget.leftSkinId),
                    color: GameTheme.cyanLeft,
                    onTap: widget.onSkins,
                  ),
                  0.5,
                  1.0,
                ),
              ),
              Align(
                alignment: const Alignment(0.38, 1),
                child: _reveal(
                  _PenguinChip(
                    scale: s,
                    side: 'RIGHT',
                    name: skinName(widget.rightSkinId),
                    color: GameTheme.orangeRight,
                    onTap: widget.onSkins,
                  ),
                  0.5,
                  1.0,
                ),
              ),
            ],
          ),
        ),
      ),
    );
  }

  Widget _playButton(double s) {
    return SizedBox(
      width: 290 * s,
      height: 70 * s,
      child: Stack(
        alignment: Alignment.center,
        children: [
          Positioned.fill(child: Sparkles(count: 12, maxSize: 3.4 * s, seed: 11)),
          AnimatedBuilder(
            animation: _pulse,
            builder: (context, _) {
              final t = Curves.easeInOut.transform(_pulse.value);
              return Transform.scale(
                scale: 1.0 + t * 0.03,
                child: GlossyButton(
                  label: 'PLAY NOW',
                  icon: Icons.play_arrow_rounded,
                  colors: GlossyButton.orange,
                  lip: GlossyButton.orangeLip,
                  glow: GlossyButton.orangeGlow,
                  width: 270 * s,
                  height: 58,
                  scale: s,
                  pulse: t,
                  onTap: widget.onPlay,
                ),
              );
            },
          ),
        ],
      ),
    );
  }
}

class _Title extends StatelessWidget {
  final double scale;
  const _Title({required this.scale});

  @override
  Widget build(BuildContext context) {
    final s = scale;
    return Semantics(
      header: true,
      label: 'TWIN PENGUIN RUSH',
      child: ExcludeSemantics(
        child: Column(
          mainAxisSize: MainAxisSize.min,
          children: [
            // Snow-white top band over icy blue, carved with a deep outline.
            OutlinedGradientText(
              'TWIN PENGUIN',
              fontSize: 32 * s,
              colors: const [Colors.white, Colors.white, Color(0xFFBFE9FF), Color(0xFF6DBDEB)],
              stops: const [0, 0.32, 0.6, 1],
              outline: const Color(0xFF0B3A66),
              outlineWidth: 5 * s,
              letterSpacing: 3,
            ),
            SizedBox(height: 2 * s),
            OutlinedGradientText(
              'RUSH',
              fontSize: 54 * s,
              colors: const [Color(0xFFFFF8DC), Color(0xFFFFD34D), Color(0xFFFF9A1F), Color(0xFFE8650A)],
              stops: const [0, 0.3, 0.62, 1],
              outline: const Color(0xFF7A3500),
              outlineWidth: 6 * s,
              letterSpacing: 6,
            ),
          ],
        ),
      ),
    );
  }
}

class _Tagline extends StatelessWidget {
  final double scale;
  const _Tagline({required this.scale});

  @override
  Widget build(BuildContext context) {
    final s = scale;
    return Container(
      padding: EdgeInsets.symmetric(horizontal: 14 * s, vertical: 5 * s),
      decoration: BoxDecoration(
        color: const Color(0x66061423),
        borderRadius: BorderRadius.circular(999),
        border: Border.all(color: Colors.white.withValues(alpha: 0.18)),
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          _dot(GameTheme.cyanLeft, s),
          SizedBox(width: 8 * s),
          Text(
            'TWO PENGUINS  •  TWO THUMBS  •  ONE SNOWY DASH',
            style: TextStyle(
              color: GameTheme.iceGlacier,
              fontSize: 10.5 * s,
              fontWeight: FontWeight.w800,
              letterSpacing: 1.6,
            ),
          ),
          SizedBox(width: 8 * s),
          _dot(GameTheme.orangeRight, s),
        ],
      ),
    );
  }

  Widget _dot(Color c, double s) => Container(
        width: 7 * s,
        height: 7 * s,
        decoration: BoxDecoration(color: c, shape: BoxShape.circle, boxShadow: [BoxShadow(color: c, blurRadius: 6 * s)]),
      );
}

class _GlassPill extends StatelessWidget {
  final double scale;
  final IconData icon;
  final String label;
  final Color accent;
  final VoidCallback onTap;

  const _GlassPill({
    required this.scale,
    required this.icon,
    required this.label,
    required this.accent,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    final s = scale;
    return Semantics(
      button: true,
      label: label,
      child: GestureDetector(
        behavior: HitTestBehavior.opaque,
        onTap: onTap,
        child: Container(
          height: 42 * s,
          padding: EdgeInsets.symmetric(horizontal: 18 * s),
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(23 * s),
            gradient: LinearGradient(
              begin: Alignment.topCenter,
              end: Alignment.bottomCenter,
              colors: [Colors.white.withValues(alpha: 0.42), Colors.white.withValues(alpha: 0.16)],
            ),
            color: const Color(0x66203A55),
            border: Border.all(color: Colors.white.withValues(alpha: 0.65), width: 1.4 * s),
            boxShadow: [BoxShadow(color: const Color(0x55000000), offset: Offset(0, 4 * s), blurRadius: 10 * s)],
          ),
          child: Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              Icon(icon, color: accent, size: 19 * s),
              SizedBox(width: 8 * s),
              Text(
                label,
                style: TextStyle(color: Colors.white, fontSize: 12.5 * s, fontWeight: FontWeight.w800, letterSpacing: 1.0),
              ),
            ],
          ),
        ),
      ),
    );
  }
}

class _GlassCircleButton extends StatelessWidget {
  final double scale;
  final IconData icon;
  final String tooltip;
  final VoidCallback onTap;

  const _GlassCircleButton({required this.scale, required this.icon, required this.tooltip, required this.onTap});

  @override
  Widget build(BuildContext context) {
    final s = scale;
    return Semantics(
      button: true,
      label: tooltip,
      child: GestureDetector(
        behavior: HitTestBehavior.opaque,
        onTap: onTap,
        child: Container(
          width: 44 * s,
          height: 44 * s,
          decoration: BoxDecoration(
            shape: BoxShape.circle,
            color: const Color(0x99081A2B),
            border: Border.all(color: Colors.white.withValues(alpha: 0.35), width: 1.2 * s),
          ),
          child: Icon(icon, color: Colors.white, size: 21 * s),
        ),
      ),
    );
  }
}

class _BestChip extends StatelessWidget {
  final double scale;
  final int best;
  const _BestChip({required this.scale, required this.best});

  @override
  Widget build(BuildContext context) {
    final s = scale;
    return Container(
      height: 44 * s,
      padding: EdgeInsets.symmetric(horizontal: 16 * s),
      decoration: BoxDecoration(
        color: const Color(0x99081A2B),
        borderRadius: BorderRadius.circular(22 * s),
        border: Border.all(color: GameTheme.gold.withValues(alpha: 0.6), width: 1.2 * s),
        boxShadow: [BoxShadow(color: GameTheme.gold.withValues(alpha: 0.18), blurRadius: 12 * s)],
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(Icons.emoji_events_rounded, color: GameTheme.gold, size: 20 * s),
          SizedBox(width: 8 * s),
          Text(
            'BEST: ${best}m',
            style: TextStyle(color: Colors.white, fontSize: 14 * s, fontWeight: FontWeight.w900, letterSpacing: 0.6),
          ),
        ],
      ),
    );
  }
}

class _PenguinChip extends StatelessWidget {
  final double scale;
  final String side;
  final String name;
  final Color color;
  final VoidCallback onTap;

  const _PenguinChip({
    required this.scale,
    required this.side,
    required this.name,
    required this.color,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    final s = scale;
    return Semantics(
      button: true,
      label: '$side penguin: $name. Change skin',
      child: GestureDetector(
        behavior: HitTestBehavior.opaque,
        onTap: () {
          HapticFeedback.selectionClick();
          onTap();
        },
        child: Container(
          padding: EdgeInsets.fromLTRB(8 * s, 5 * s, 14 * s, 5 * s),
          decoration: BoxDecoration(
            color: const Color(0xB3081A2B),
            borderRadius: BorderRadius.circular(999),
            border: Border.all(color: color.withValues(alpha: 0.8), width: 1.4 * s),
            boxShadow: [BoxShadow(color: color.withValues(alpha: 0.25), blurRadius: 10 * s)],
          ),
          child: Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              Container(
                padding: EdgeInsets.symmetric(horizontal: 7 * s, vertical: 2 * s),
                decoration: BoxDecoration(color: color, borderRadius: BorderRadius.circular(999)),
                child: Text(
                  side,
                  style: TextStyle(color: Colors.white, fontSize: 9.5 * s, fontWeight: FontWeight.w900, letterSpacing: 0.8),
                ),
              ),
              SizedBox(width: 8 * s),
              Text(
                name,
                style: TextStyle(color: Colors.white, fontSize: 12.5 * s, fontWeight: FontWeight.w800),
              ),
              SizedBox(width: 6 * s),
              Icon(Icons.edit_rounded, color: Colors.white.withValues(alpha: 0.6), size: 13 * s),
            ],
          ),
        ),
      ),
    );
  }
}
