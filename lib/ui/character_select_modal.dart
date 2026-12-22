import 'dart:math' as math;
import 'package:flutter/material.dart';
import 'package:flutter/services.dart';
import '../game/models/game_models.dart';
import 'theme/game_theme.dart';
import 'widgets/cartoon_text.dart';
import 'widgets/chunky_button.dart';
import 'widgets/penguin_3d_showcase.dart';

/// Full-screen character wardrobe in an arcade style: a big turntable showcase
/// of the previewed skin with EQUIP / PLAY buttons, a grid of skin cards, and
/// bottom tabs to pick which penguin (left cyan or right orange) to dress.
///
/// Tapping a card previews it; EQUIP (or tapping the previewed card again)
/// puts it on the selected penguin. PLAY equips the preview and starts a run.
class CharacterSelectModal extends StatefulWidget {
  final String initialLeftSkin;
  final String initialRightSkin;
  final void Function(GameSide side, String skinId) onSelectSkin;
  final VoidCallback onClose;
  final VoidCallback? onStartRun;
  final void Function(GameSide side, double deltaAngle)? onRotatePreview;

  const CharacterSelectModal({
    super.key,
    this.initialLeftSkin = 'character_classic',
    this.initialRightSkin = 'character_classic',
    required this.onSelectSkin,
    required this.onClose,
    this.onStartRun,
    this.onRotatePreview,
  });

  @override
  State<CharacterSelectModal> createState() => _CharacterSelectModalState();
}

const Color _ink = Color(0xFF2B2A8F); // indigo title colour
const Color _inkDark = Color(0xFF1A1960); // thin rim outside the white outline
const Color _navyText = Color(0xFF1E2B55);

class _SkinStyle {
  final IconData icon;
  final Color color;
  const _SkinStyle(this.icon, this.color);
}

const Map<String, _SkinStyle> _skinStyles = {
  'character_classic': _SkinStyle(Icons.star_rounded, Color(0xFF3DBA4E)),
  'character_scarf': _SkinStyle(Icons.local_fire_department_rounded, Color(0xFFFF8A1F)),
  'character_cool': _SkinStyle(Icons.wb_sunny_rounded, Color(0xFF16A6E0)),
  'character_explorer': _SkinStyle(Icons.explore_rounded, Color(0xFF3B6FF0)),
  'character_king': _SkinStyle(Icons.emoji_events_rounded, Color(0xFFF2A900)),
  'character_aurora': _SkinStyle(Icons.auto_awesome_rounded, Color(0xFF8B5CF6)),
};

_SkinStyle _styleOf(String id) => _skinStyles[id] ?? const _SkinStyle(Icons.star_rounded, Color(0xFF3DBA4E));

class _CharacterSelectModalState extends State<CharacterSelectModal> with TickerProviderStateMixin {
  late GameSide _activeSide;
  late String _leftSkin;
  late String _rightSkin;
  late String _previewSkin;

  late final AnimationController _popController;
  late final Animation<double> _popAnimation;
  late final AnimationController _enterController;

  @override
  void initState() {
    super.initState();
    _activeSide = GameSide.left;
    _leftSkin = widget.initialLeftSkin;
    _rightSkin = widget.initialRightSkin;
    _previewSkin = widget.initialLeftSkin;
    _popController = AnimationController(vsync: this, duration: const Duration(milliseconds: 280));
    _popAnimation = TweenSequence<double>([
      TweenSequenceItem(tween: Tween(begin: 1.0, end: 1.12).chain(CurveTween(curve: Curves.easeOutBack)), weight: 50),
      TweenSequenceItem(tween: Tween(begin: 1.12, end: 1.0).chain(CurveTween(curve: Curves.easeIn)), weight: 50),
    ]).animate(_popController);
    _enterController = AnimationController(vsync: this, duration: const Duration(milliseconds: 300))..forward();
  }

  @override
  void dispose() {
    _popController.dispose();
    _enterController.dispose();
    super.dispose();
  }

  String get _equipped => _activeSide == GameSide.left ? _leftSkin : _rightSkin;
  Color get _sideColor => _activeSide == GameSide.left ? GameTheme.cyanLeft : GameTheme.orangeRight;

  void _switchSide(GameSide side) {
    if (_activeSide == side) return;
    HapticFeedback.selectionClick();
    setState(() {
      _activeSide = side;
      _previewSkin = _equipped;
    });
  }

  void _preview(String skinId) {
    if (skinId == _previewSkin) {
      _equip();
      return;
    }
    HapticFeedback.selectionClick();
    setState(() => _previewSkin = skinId);
  }

  void _equip() {
    if (_previewSkin == _equipped) return;
    HapticFeedback.mediumImpact();
    setState(() {
      if (_activeSide == GameSide.left) {
        _leftSkin = _previewSkin;
      } else {
        _rightSkin = _previewSkin;
      }
    });
    _popController.forward(from: 0);
    widget.onSelectSkin(_activeSide, _previewSkin);
  }

  void _play() {
    _equip();
    widget.onStartRun?.call();
  }

  @override
  Widget build(BuildContext context) {
    final skin = PenguinSkin.availableSkins.firstWhere(
      (s) => s.id == _previewSkin,
      orElse: () => PenguinSkin.availableSkins.first,
    );
    final enter = CurvedAnimation(parent: _enterController, curve: Curves.easeOutCubic);
    return Material(
      type: MaterialType.transparency,
      child: FadeTransition(
        opacity: enter,
        child: Stack(
          fit: StackFit.expand,
          children: [
            const RepaintBoundary(child: CustomPaint(painter: _IceWallPainter())),
            SafeArea(
              child: ScaleTransition(
                scale: Tween<double>(begin: 0.97, end: 1).animate(enter),
                child: _fitLarge(Column(
                  children: [
                    _TopBar(leftSkin: _leftSkin, rightSkin: _rightSkin),
                    Expanded(
                      child: Padding(
                        padding: const EdgeInsets.fromLTRB(14, 2, 14, 6),
                        child: Row(
                          crossAxisAlignment: CrossAxisAlignment.stretch,
                          children: [
                            Expanded(flex: 44, child: _buildHero(skin)),
                            const SizedBox(width: 12),
                            Expanded(flex: 56, child: _buildGrid()),
                          ],
                        ),
                      ),
                    ),
                    _BottomTabs(
                      activeSide: _activeSide,
                      leftSkin: _leftSkin,
                      rightSkin: _rightSkin,
                      onSide: _switchSide,
                      onClose: () {
                        HapticFeedback.selectionClick();
                        widget.onClose();
                      },
                    ),
                  ],
                )),
              ),
            ),
          ],
        ),
      ),
    );
  }

  /// Tablets and other big screens: lay the wardrobe out at phone size and
  /// scale it up, so titles, buttons and tabs stay in proportion.
  Widget _fitLarge(Widget child) {
    return LayoutBuilder(builder: (context, box) {
      final k = math.min(box.maxWidth / 860, box.maxHeight / 400).clamp(1.0, 1.9);
      if (k < 1.05 || !box.hasBoundedWidth || !box.hasBoundedHeight) return child;
      return FittedBox(
        fit: BoxFit.contain,
        child: SizedBox(width: box.maxWidth / k, height: box.maxHeight / k, child: child),
      );
    });
  }

  Widget _buildHero(PenguinSkin skin) {
    final equipped = _previewSkin == _equipped;
    return Column(
      children: [
        FittedBox(
          fit: BoxFit.scaleDown,
          child: CartoonText(
            skin.name,
            fontSize: 30,
            fill: _ink,
            stroke: Colors.white,
            strokeWidth: 8,
            outerStroke: _inkDark,
            outerWidth: 1.8,
            shadowColor: const Color(0x552B2A8F),
          ),
        ),
        const SizedBox(height: 3),
        FittedBox(
          fit: BoxFit.scaleDown,
          child: CartoonText(
            skin.title.isEmpty ? skin.tag : skin.title,
            fontSize: 15,
            fill: _ink,
            stroke: Colors.white,
            strokeWidth: 4,
            outerStroke: _inkDark,
            outerWidth: 1.2,
            shadowOffset: Offset.zero,
          ),
        ),
        Expanded(
          child: LayoutBuilder(builder: (context, box) {
            final s = math.max(60.0, math.min(box.maxHeight * 1.15, box.maxWidth * 0.95));
            return Stack(
              alignment: Alignment.center,
              clipBehavior: Clip.none,
              children: [
                // floor spotlight + selection ring in the penguin's team colour
                Positioned(
                  bottom: math.max(0, (box.maxHeight - s) / 2) + s * 0.06,
                  child: AnimatedContainer(
                    duration: const Duration(milliseconds: 220),
                    width: s * 0.62,
                    height: s * 0.16,
                    decoration: BoxDecoration(
                      borderRadius: BorderRadius.all(Radius.elliptical(s * 0.31, s * 0.08)),
                      gradient: RadialGradient(colors: [
                        _sideColor.withValues(alpha: 0.45),
                        _sideColor.withValues(alpha: 0.08),
                      ]),
                      border: Border.all(color: _sideColor, width: 3),
                    ),
                  ),
                ),
                ScaleTransition(
                  scale: _popAnimation,
                  child: Penguin3DShowcase(
                    key: ValueKey('showcase_${_previewSkin}_${_activeSide.name}'),
                    skinId: _previewSkin,
                    bodyColor: _sideColor,
                    size: s,
                    showPedestal: false,
                  ),
                ),
                Positioned(
                  top: 2,
                  right: 0,
                  child: _TagChip(tag: skin.tag, style: _styleOf(skin.id)),
                ),
                Positioned(
                  left: 0,
                  bottom: 0,
                  child: Row(
                    children: [
                      Icon(Icons.threesixty_rounded, size: 16, color: _ink.withValues(alpha: 0.55)),
                      const SizedBox(width: 3),
                      Text(
                        'DRAG TO SPIN',
                        style: TextStyle(
                          color: _ink.withValues(alpha: 0.55),
                          fontSize: 10,
                          fontWeight: FontWeight.w900,
                          letterSpacing: 0.6,
                        ),
                      ),
                    ],
                  ),
                ),
              ],
            );
          }),
        ),
        const SizedBox(height: 4),
        Row(
          children: [
            Expanded(
              child: equipped
                  ? ChunkyButton(
                      label: 'EQUIPPED',
                      icon: Icons.check_rounded,
                      color: const Color(0xFF38B6F2),
                      edge: const Color(0xFF1872B5),
                      textStroke: const Color(0xFF0E5A92),
                      height: 42,
                      fontSize: 16,
                      onTap: () => HapticFeedback.selectionClick(),
                    )
                  : ChunkyButton(
                      label: 'EQUIP',
                      icon: Icons.checkroom_rounded,
                      color: const Color(0xFF5DCB34),
                      edge: const Color(0xFF2F8A12),
                      textStroke: const Color(0xFF1F6A0A),
                      height: 42,
                      fontSize: 16,
                      onTap: _equip,
                    ),
            ),
            if (widget.onStartRun != null) ...[
              const SizedBox(width: 10),
              Expanded(
                child: ChunkyButton(
                  label: 'PLAY',
                  icon: Icons.play_arrow_rounded,
                  color: const Color(0xFFFFC928),
                  edge: const Color(0xFFE08A00),
                  textStroke: const Color(0xFFB35900),
                  height: 42,
                  fontSize: 16,
                  onTap: _play,
                ),
              ),
            ],
          ],
        ),
      ],
    );
  }

  Widget _buildGrid() {
    const cols = 3;
    const gap = 9.0;
    final skins = PenguinSkin.availableSkins;
    final rows = (skins.length / cols).ceil().clamp(1, 2);
    return LayoutBuilder(builder: (context, box) {
      final cellW = (box.maxWidth - gap * (cols - 1)) / cols;
      final cellH = math.max(60.0, (box.maxHeight - gap * (rows - 1)) / rows);
      return GridView.builder(
        padding: EdgeInsets.zero,
        physics: skins.length > cols * 2 ? const BouncingScrollPhysics() : const NeverScrollableScrollPhysics(),
        gridDelegate: SliverGridDelegateWithFixedCrossAxisCount(
          crossAxisCount: cols,
          childAspectRatio: cellW / cellH,
          crossAxisSpacing: gap,
          mainAxisSpacing: gap,
        ),
        itemCount: skins.length,
        itemBuilder: (context, i) {
          final s = skins[i];
          return _SkinCell(
            skin: s,
            selected: s.id == _previewSkin,
            onLeft: s.id == _leftSkin,
            onRight: s.id == _rightSkin,
            sideColor: _sideColor,
            onTap: () => _preview(s.id),
          );
        },
      );
    });
  }
}

class _TopBar extends StatelessWidget {
  final String leftSkin;
  final String rightSkin;
  const _TopBar({required this.leftSkin, required this.rightSkin});

  @override
  Widget build(BuildContext context) {
    return Padding(
      padding: const EdgeInsets.fromLTRB(16, 6, 16, 2),
      child: Row(
        children: [
          const Flexible(
            child: FittedBox(
              fit: BoxFit.scaleDown,
              alignment: Alignment.centerLeft,
              child: CartoonText(
                'WARDROBE',
                fontSize: 26,
                fill: _ink,
                stroke: Colors.white,
                strokeWidth: 8,
                outerStroke: _inkDark,
                outerWidth: 1.8,
                letterSpacing: 1.5,
                shadowColor: Color(0x552B2A8F),
              ),
            ),
          ),
          const Spacer(),
          const Text(
            'YOUR DUO',
            style: TextStyle(color: _ink, fontSize: 11, fontWeight: FontWeight.w900, letterSpacing: 1),
          ),
          const SizedBox(width: 8),
          _DuoAvatar(skinId: leftSkin, color: GameTheme.cyanLeft),
          const SizedBox(width: 6),
          _DuoAvatar(skinId: rightSkin, color: GameTheme.orangeRight),
        ],
      ),
    );
  }
}

class _DuoAvatar extends StatelessWidget {
  final String skinId;
  final Color color;
  const _DuoAvatar({required this.skinId, required this.color});

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 36,
      height: 36,
      decoration: BoxDecoration(
        shape: BoxShape.circle,
        color: Colors.white,
        border: Border.all(color: color, width: 3),
        boxShadow: const [BoxShadow(color: Color(0x261B3A6B), blurRadius: 4, offset: Offset(0, 2))],
      ),
      child: ClipOval(
        child: Transform.scale(
          scale: 1.9,
          alignment: const Alignment(0, -0.55),
          child: Image.asset(
            'assets/game/images/skins/$skinId.png',
            fit: BoxFit.contain,
            filterQuality: FilterQuality.medium,
            errorBuilder: (c, e, s) => Icon(Icons.person_rounded, color: color, size: 20),
          ),
        ),
      ),
    );
  }
}

class _TagChip extends StatelessWidget {
  final String tag;
  final _SkinStyle style;
  const _TagChip({required this.tag, required this.style});

  @override
  Widget build(BuildContext context) {
    return Container(
      padding: const EdgeInsets.fromLTRB(6, 3, 9, 3),
      decoration: BoxDecoration(
        color: style.color,
        borderRadius: BorderRadius.circular(10),
        border: Border.all(color: Colors.white, width: 2),
        boxShadow: const [BoxShadow(color: Color(0x331B3A6B), blurRadius: 4, offset: Offset(0, 2))],
      ),
      child: Row(
        mainAxisSize: MainAxisSize.min,
        children: [
          Icon(style.icon, color: Colors.white, size: 14),
          const SizedBox(width: 3),
          Text(tag, style: const TextStyle(color: Colors.white, fontSize: 10, fontWeight: FontWeight.w900, letterSpacing: 0.6)),
        ],
      ),
    );
  }
}

class _SkinCell extends StatelessWidget {
  final PenguinSkin skin;
  final bool selected;
  final bool onLeft;
  final bool onRight;
  final Color sideColor;
  final VoidCallback onTap;

  const _SkinCell({
    required this.skin,
    required this.selected,
    required this.onLeft,
    required this.onRight,
    required this.sideColor,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    final style = _styleOf(skin.id);
    return Semantics(
      button: true,
      selected: selected,
      label: skin.name,
      excludeSemantics: true,
      child: GestureDetector(
        behavior: HitTestBehavior.opaque,
        onTap: onTap,
        child: AnimatedContainer(
          duration: const Duration(milliseconds: 160),
          decoration: BoxDecoration(
            color: Colors.white.withValues(alpha: selected ? 0.94 : 0.74),
            borderRadius: BorderRadius.circular(16),
            border: Border.all(
              color: selected ? sideColor : Colors.white.withValues(alpha: 0.95),
              width: selected ? 3 : 1.5,
            ),
            boxShadow: [
              selected
                  ? BoxShadow(color: sideColor.withValues(alpha: 0.4), blurRadius: 12, spreadRadius: 1)
                  : const BoxShadow(color: Color(0x1F1B3A6B), blurRadius: 6, offset: Offset(0, 3)),
            ],
          ),
          child: LayoutBuilder(builder: (context, box) {
            final h = box.maxHeight;
            return Stack(
              children: [
                // floor shadow / selection ring
                Positioned(
                  left: box.maxWidth * 0.22,
                  right: box.maxWidth * 0.22,
                  bottom: h * 0.17,
                  height: h * 0.11,
                  child: DecoratedBox(
                    decoration: BoxDecoration(
                      borderRadius: BorderRadius.all(Radius.elliptical(box.maxWidth * 0.3, h * 0.06)),
                      color: selected ? sideColor.withValues(alpha: 0.3) : const Color(0x241B3A6B),
                      border: selected ? Border.all(color: sideColor, width: 2.5) : null,
                    ),
                  ),
                ),
                Positioned(
                  left: 4,
                  right: 4,
                  top: h * 0.05,
                  bottom: h * 0.17,
                  child: AnimatedScale(
                    scale: selected ? 1.08 : 1.0,
                    duration: const Duration(milliseconds: 180),
                    curve: Curves.easeOutBack,
                    child: Image.asset(
                      'assets/game/images/skins/${skin.id}.png',
                      fit: BoxFit.contain,
                      filterQuality: FilterQuality.medium,
                      errorBuilder: (c, e, s) => const Icon(Icons.person_rounded, color: _navyText, size: 32),
                    ),
                  ),
                ),
                Positioned(
                  left: 4,
                  right: 4,
                  bottom: h * 0.035,
                  child: Text(
                    skin.name,
                    maxLines: 1,
                    overflow: TextOverflow.ellipsis,
                    textAlign: TextAlign.center,
                    style: const TextStyle(color: _navyText, fontSize: 11, fontWeight: FontWeight.w900),
                  ),
                ),
                Positioned(top: 5, right: 5, child: _Badge(style: style)),
                Positioned(
                  top: 5,
                  left: 5,
                  child: Row(
                    children: [
                      if (onLeft) const _SideChip(label: 'L', color: GameTheme.cyanLeft),
                      if (onLeft && onRight) const SizedBox(width: 3),
                      if (onRight) const _SideChip(label: 'R', color: GameTheme.orangeRight),
                    ],
                  ),
                ),
              ],
            );
          }),
        ),
      ),
    );
  }
}

class _Badge extends StatelessWidget {
  final _SkinStyle style;
  const _Badge({required this.style});

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 24,
      height: 24,
      decoration: BoxDecoration(
        color: style.color,
        borderRadius: BorderRadius.circular(7),
        border: Border.all(color: Colors.white, width: 2),
        boxShadow: const [BoxShadow(color: Color(0x331B3A6B), blurRadius: 3, offset: Offset(0, 2))],
      ),
      child: Icon(style.icon, color: Colors.white, size: 14),
    );
  }
}

class _SideChip extends StatelessWidget {
  final String label;
  final Color color;
  const _SideChip({required this.label, required this.color});

  @override
  Widget build(BuildContext context) {
    return Container(
      width: 22,
      height: 22,
      alignment: Alignment.center,
      decoration: BoxDecoration(
        color: color,
        shape: BoxShape.circle,
        border: Border.all(color: Colors.white, width: 2),
      ),
      child: Text(label, style: const TextStyle(color: Colors.white, fontSize: 11, fontWeight: FontWeight.w900)),
    );
  }
}

class _BottomTabs extends StatelessWidget {
  final GameSide activeSide;
  final String leftSkin;
  final String rightSkin;
  final ValueChanged<GameSide> onSide;
  final VoidCallback onClose;

  const _BottomTabs({
    required this.activeSide,
    required this.leftSkin,
    required this.rightSkin,
    required this.onSide,
    required this.onClose,
  });

  @override
  Widget build(BuildContext context) {
    const barH = 50.0;
    return SizedBox(
      height: barH + 6,
      child: Stack(
        clipBehavior: Clip.none,
        alignment: Alignment.bottomCenter,
        children: [
          Container(
            height: barH,
            margin: const EdgeInsets.symmetric(horizontal: 10),
            padding: const EdgeInsets.all(5),
            decoration: const BoxDecoration(
              borderRadius: BorderRadius.vertical(top: Radius.circular(18)),
              gradient: LinearGradient(
                begin: Alignment.topCenter,
                end: Alignment.bottomCenter,
                colors: [Color(0xFF1D3567), Color(0xFF0F1D3D)],
              ),
              boxShadow: [BoxShadow(color: Color(0x401B3A6B), blurRadius: 8, offset: Offset(0, -2))],
            ),
            child: Row(
              children: [
                Expanded(
                  child: _SideTab(
                    label: 'LEFT PENGUIN',
                    color: GameTheme.cyanLeft,
                    skinId: leftSkin,
                    selected: activeSide == GameSide.left,
                    onTap: () => onSide(GameSide.left),
                  ),
                ),
                const SizedBox(width: 78),
                Expanded(
                  child: _SideTab(
                    label: 'RIGHT PENGUIN',
                    color: GameTheme.orangeRight,
                    skinId: rightSkin,
                    selected: activeSide == GameSide.right,
                    onTap: () => onSide(GameSide.right),
                  ),
                ),
              ],
            ),
          ),
          Positioned(
            bottom: 4,
            child: Semantics(
              button: true,
              label: 'Close wardrobe',
              child: GestureDetector(
                behavior: HitTestBehavior.opaque,
                onTap: onClose,
                child: Container(
                  width: 58,
                  height: 58,
                  decoration: BoxDecoration(
                    shape: BoxShape.circle,
                    gradient: const LinearGradient(
                      begin: Alignment.topCenter,
                      end: Alignment.bottomCenter,
                      colors: [Color(0xFFFF6E61), Color(0xFFD7261C)],
                    ),
                    border: Border.all(color: Colors.white, width: 3.5),
                    boxShadow: const [BoxShadow(color: Color(0x66000000), blurRadius: 8, offset: Offset(0, 4))],
                  ),
                  child: const Icon(
                    Icons.close_rounded,
                    color: Colors.white,
                    size: 34,
                    shadows: [Shadow(color: Color(0xFF8E140C), offset: Offset(0, 2))],
                  ),
                ),
              ),
            ),
          ),
        ],
      ),
    );
  }
}

class _SideTab extends StatelessWidget {
  final String label;
  final Color color;
  final String skinId;
  final bool selected;
  final VoidCallback onTap;

  const _SideTab({
    required this.label,
    required this.color,
    required this.skinId,
    required this.selected,
    required this.onTap,
  });

  @override
  Widget build(BuildContext context) {
    return Semantics(
      button: true,
      selected: selected,
      label: label,
      excludeSemantics: true,
      child: GestureDetector(
        behavior: HitTestBehavior.opaque,
        onTap: onTap,
        child: AnimatedContainer(
          duration: const Duration(milliseconds: 180),
          decoration: BoxDecoration(
            borderRadius: BorderRadius.circular(12),
            gradient: selected
                ? const LinearGradient(
                    begin: Alignment.topCenter,
                    end: Alignment.bottomCenter,
                    colors: [Color(0xFF5BB0FF), Color(0xFF2A6BDB)],
                  )
                : null,
            color: selected ? null : const Color(0xFF223A6E),
            border: Border.all(color: selected ? Colors.white : Colors.white.withValues(alpha: 0.12), width: 2),
          ),
          child: Padding(
            padding: const EdgeInsets.symmetric(horizontal: 8),
            child: FittedBox(
              fit: BoxFit.scaleDown,
              child: Row(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Container(
                    width: 12,
                    height: 12,
                    decoration: BoxDecoration(
                      color: color,
                      shape: BoxShape.circle,
                      border: Border.all(color: Colors.white, width: 2),
                    ),
                  ),
                  const SizedBox(width: 6),
                  SizedBox(
                    width: 26,
                    height: 26,
                    child: Image.asset(
                      'assets/game/images/skins/$skinId.png',
                      filterQuality: FilterQuality.medium,
                      errorBuilder: (c, e, s) => const SizedBox.shrink(),
                    ),
                  ),
                  const SizedBox(width: 4),
                  CartoonText(
                    label,
                    fontSize: 14,
                    fill: selected ? Colors.white : Colors.white.withValues(alpha: 0.75),
                    strokeWidth: 4,
                    stroke: const Color(0xFF0B1B3A),
                    shadowOffset: const Offset(0, 2),
                  ),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }
}

/// Bright igloo-style ice-brick wall over a dotted snow floor.
class _IceWallPainter extends CustomPainter {
  const _IceWallPainter();

  @override
  void paint(Canvas canvas, Size size) {
    final rect = Offset.zero & size;
    canvas.drawRect(
      rect,
      Paint()
        ..shader = const LinearGradient(
          begin: Alignment.topCenter,
          end: Alignment.bottomCenter,
          colors: [Color(0xFFDCEEFC), Color(0xFFCFE5F8)],
        ).createShader(rect),
    );
    final wallBottom = size.height * 0.66;
    const brickH = 30.0;
    const brickW = 74.0;
    const gap = 3.5;
    final brick = Paint();
    var row = 0;
    for (double y = -6; y < wallBottom; y += brickH, row++) {
      final offset = row.isOdd ? -brickW / 2 : 0.0;
      var col = 0;
      for (double x = offset; x < size.width; x += brickW, col++) {
        final hash = ((row * 73856093) ^ (col * 19349663)) & 0xff;
        final light = 0.55 + (hash / 255) * 0.35;
        brick.color = Color.lerp(const Color(0xFFE6F3FD), Colors.white, light)!;
        canvas.drawRRect(
          RRect.fromRectAndRadius(Rect.fromLTWH(x + gap / 2, y + gap / 2, brickW - gap, brickH - gap), const Radius.circular(7)),
          brick,
        );
      }
    }
    // floor
    final floor = Rect.fromLTWH(0, wallBottom, size.width, size.height - wallBottom);
    canvas.drawRect(
      floor,
      Paint()
        ..shader = const LinearGradient(
          begin: Alignment.topCenter,
          end: Alignment.bottomCenter,
          colors: [Color(0xFFE9F4FE), Color(0xFFD2E6F8)],
        ).createShader(floor),
    );
    canvas.drawRect(
      Rect.fromLTWH(0, wallBottom - 2, size.width, 6),
      Paint()..color = const Color(0x1A2B5A8F),
    );
    // halftone dots, growing toward the bottom
    final dot = Paint()..color = const Color(0x5594B8DE);
    const step = 14.0;
    var r = 0;
    for (double y = wallBottom + 10; y < size.height; y += step, r++) {
      final t = (y - wallBottom) / math.max(1, size.height - wallBottom);
      final radius = 0.6 + t * 2.0;
      for (double x = (r.isOdd ? step / 2 : 0); x < size.width; x += step) {
        canvas.drawCircle(Offset(x, y), radius, dot);
      }
    }
  }

  @override
  bool shouldRepaint(covariant _IceWallPainter oldDelegate) => false;
}
