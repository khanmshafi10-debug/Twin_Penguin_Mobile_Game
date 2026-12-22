import 'dart:math' as math;

import 'package:flutter/material.dart';
import 'package:flutter/services.dart';

import '../game/models/online_models.dart';
import 'theme/premium_ui.dart';

/// "Play with a friend" card: create a room (get a code to send), or join a
/// friend's room with their code. The host picks the map and starts the race.
class OnlineRoomSheet extends StatefulWidget {
  final OnlineState state;
  final String mapLabel;
  final String serverUrl;
  final VoidCallback onCreate;
  final ValueChanged<String> onJoin;
  final VoidCallback onStart;
  final VoidCallback onToggleMap;
  final VoidCallback onLeave;
  final VoidCallback onClose;
  final ValueChanged<String> onServerChanged;

  const OnlineRoomSheet({
    super.key,
    required this.state,
    required this.mapLabel,
    required this.serverUrl,
    required this.onCreate,
    required this.onJoin,
    required this.onStart,
    required this.onToggleMap,
    required this.onLeave,
    required this.onClose,
    required this.onServerChanged,
  });

  @override
  State<OnlineRoomSheet> createState() => _OnlineRoomSheetState();
}

class _OnlineRoomSheetState extends State<OnlineRoomSheet> {
  final _code = TextEditingController();
  bool _joining = false;

  static const cyan = Color(0xFF3FC7E8);
  static const orange = Color(0xFFFF9F4D);

  @override
  void dispose() {
    _code.dispose();
    super.dispose();
  }

  void _join() {
    final code = _code.text.trim().toUpperCase();
    if (code.length != 5) return;
    FocusScope.of(context).unfocus();
    widget.onJoin(code);
  }

  Future<void> _editServer() async {
    final field = TextEditingController(text: widget.serverUrl);
    final url = await showDialog<String>(
      context: context,
      builder: (context) => AlertDialog(
        backgroundColor: const Color(0xFF102538),
        title: const Text('Game server', style: TextStyle(color: Colors.white)),
        content: TextField(
          controller: field,
          autofocus: true,
          style: const TextStyle(color: Colors.white),
          decoration: const InputDecoration(hintText: 'wss://your-server.example.com'),
        ),
        actions: [
          TextButton(onPressed: () => Navigator.pop(context), child: const Text('CANCEL')),
          TextButton(onPressed: () => Navigator.pop(context, field.text.trim()), child: const Text('SAVE')),
        ],
      ),
    );
    field.dispose();
    if (url != null && (url.startsWith('ws://') || url.startsWith('wss://'))) widget.onServerChanged(url);
  }

  @override
  Widget build(BuildContext context) {
    final size = MediaQuery.sizeOf(context);
    final s = math.min(size.width / 900, size.height / 410).clamp(0.75, 1.4).toDouble();
    return Container(
      color: const Color(0x9904101C),
      child: SafeArea(
        child: Center(
          child: FittedBox(
            fit: BoxFit.scaleDown,
            child: Container(
              width: 500 * s,
              margin: EdgeInsets.all(10 * s),
              padding: EdgeInsets.fromLTRB(22 * s, 16 * s, 22 * s, 14 * s),
              decoration: glowCard(rim: cyan, scale: s, glow: 0.5),
              child: Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Row(
                    children: [
                      Icon(Icons.people_alt_rounded, color: cyan, size: 26 * s),
                      SizedBox(width: 10 * s),
                      Expanded(
                        child: FittedBox(
                          fit: BoxFit.scaleDown,
                          alignment: Alignment.centerLeft,
                          child: OutlinedGradientText(
                            'PLAY WITH A FRIEND',
                            fontSize: 26 * s,
                            colors: const [Colors.white, Color(0xFFBFF0FF), Color(0xFF5FD8FF)],
                            outlineWidth: 4 * s,
                            align: TextAlign.left,
                          ),
                        ),
                      ),
                      IconButton(
                        tooltip: widget.state.inRoom ? 'Leave room' : 'Close',
                        onPressed: widget.state.inRoom ? widget.onLeave : widget.onClose,
                        icon: Icon(Icons.close_rounded, color: Colors.white70, size: 26 * s),
                      ),
                    ],
                  ),
                  SizedBox(height: 10 * s),
                  _body(s),
                  if (widget.state.error != null) ...[
                    SizedBox(height: 10 * s),
                    Text(
                      widget.state.error!,
                      textAlign: TextAlign.center,
                      style: TextStyle(color: const Color(0xFFFF8A80), fontSize: 13 * s, fontWeight: FontWeight.w700),
                    ),
                  ],
                  SizedBox(height: 10 * s),
                  _footer(s),
                ],
              ),
            ),
          ),
        ),
      ),
    );
  }

  Widget _body(double s) {
    final st = widget.state;
    switch (st.phase) {
      case OnlinePhase.connecting:
        return _status(
          s,
          st.waking ? 'Waking up the game server… this can take up to a minute.' : 'Connecting to the game server…',
          spinner: true,
        );
      case OnlinePhase.waiting:
        return Column(
          children: [
            _codeCard(s, st.code),
            SizedBox(height: 10 * s),
            _youAre(s, cyanSide: true),
            SizedBox(height: 10 * s),
            _status(s, 'Waiting for your friend to join…', spinner: true),
            SizedBox(height: 8 * s),
            _mapPill(s),
          ],
        );
      case OnlinePhase.ready:
      case OnlinePhase.racing:
        return Column(
          children: [
            _status(s, st.isHost ? 'Your friend joined room ${st.code}!' : 'You joined room ${st.code}!', ok: true),
            SizedBox(height: 8 * s),
            _youAre(s, cyanSide: st.isHost),
            SizedBox(height: 12 * s),
            if (st.isHost) ...[
              _mapPill(s),
              SizedBox(height: 12 * s),
              GlossyButton(
                label: 'START RACE',
                icon: Icons.flag_rounded,
                colors: GlossyButton.orange,
                lip: GlossyButton.orangeLip,
                glow: GlossyButton.orangeGlow,
                width: 300 * s,
                height: 56,
                scale: s,
                onTap: widget.onStart,
              ),
            ] else
              _status(s, 'Waiting for the host to start the race…', spinner: true),
          ],
        );
      case OnlinePhase.idle:
        return _joining ? _joinForm(s) : _choose(s);
    }
  }

  Widget _choose(double s) {
    return Column(
      children: [
        Text(
          'Each of you controls one penguin on your own phone.',
          textAlign: TextAlign.center,
          style: TextStyle(color: Colors.white.withValues(alpha: .85), fontSize: 14 * s, fontWeight: FontWeight.w600),
        ),
        SizedBox(height: 16 * s),
        Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            GlossyButton(
              label: 'CREATE ROOM',
              icon: Icons.add_rounded,
              colors: GlossyButton.orange,
              lip: GlossyButton.orangeLip,
              glow: GlossyButton.orangeGlow,
              width: 210 * s,
              height: 54,
              scale: s,
              onTap: widget.onCreate,
            ),
            SizedBox(width: 14 * s),
            GlossyButton(
              label: 'JOIN ROOM',
              icon: Icons.login_rounded,
              colors: GlossyButton.cyan,
              lip: GlossyButton.cyanLip,
              glow: GlossyButton.cyanGlow,
              width: 210 * s,
              height: 54,
              scale: s,
              onTap: () => setState(() => _joining = true),
            ),
          ],
        ),
      ],
    );
  }

  Widget _joinForm(double s) {
    return Column(
      children: [
        Text(
          'Type the 5-letter room code from your friend',
          style: TextStyle(color: Colors.white.withValues(alpha: .85), fontSize: 14 * s, fontWeight: FontWeight.w600),
        ),
        SizedBox(height: 10 * s),
        SizedBox(
          width: 260 * s,
          child: TextField(
            key: const ValueKey('roomCodeField'),
            controller: _code,
            autofocus: true,
            textAlign: TextAlign.center,
            maxLength: 5,
            textCapitalization: TextCapitalization.characters,
            inputFormatters: [
              FilteringTextInputFormatter.allow(RegExp('[A-Za-z0-9]')),
              TextInputFormatter.withFunction((oldValue, newValue) => newValue.copyWith(text: newValue.text.toUpperCase())),
            ],
            onSubmitted: (_) => _join(),
            onChanged: (_) => setState(() {}),
            style: TextStyle(color: Colors.white, fontSize: 30 * s, fontWeight: FontWeight.w900, letterSpacing: 10 * s),
            decoration: InputDecoration(
              counterText: '',
              hintText: 'ABCDE',
              hintStyle: TextStyle(color: Colors.white24, fontSize: 30 * s, letterSpacing: 10 * s),
              filled: true,
              fillColor: Colors.white.withValues(alpha: .08),
              border: OutlineInputBorder(borderRadius: BorderRadius.circular(16 * s), borderSide: BorderSide.none),
            ),
          ),
        ),
        SizedBox(height: 12 * s),
        Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            SteelButton(
              label: 'BACK',
              icon: Icons.arrow_back_rounded,
              height: 50,
              scale: s,
              onTap: () => setState(() => _joining = false),
            ),
            SizedBox(width: 12 * s),
            Opacity(
              opacity: _code.text.trim().length == 5 ? 1 : .45,
              child: GlossyButton(
                label: 'JOIN',
                icon: Icons.login_rounded,
                colors: GlossyButton.cyan,
                lip: GlossyButton.cyanLip,
                glow: GlossyButton.cyanGlow,
                width: 170 * s,
                height: 50,
                scale: s,
                onTap: _join,
              ),
            ),
          ],
        ),
      ],
    );
  }

  Widget _codeCard(double s, String code) {
    return Container(
      padding: EdgeInsets.symmetric(horizontal: 16 * s, vertical: 10 * s),
      decoration: BoxDecoration(
        color: Colors.white.withValues(alpha: .07),
        borderRadius: BorderRadius.circular(18 * s),
        border: Border.all(color: cyan.withValues(alpha: .6), width: 1.4 * s),
      ),
      child: Column(
        children: [
          Text('ROOM CODE', style: TextStyle(color: Colors.white70, fontSize: 12 * s, fontWeight: FontWeight.w800, letterSpacing: 2)),
          Row(
            mainAxisSize: MainAxisSize.min,
            children: [
              SelectableText(
                code,
                style: TextStyle(color: Colors.white, fontSize: 40 * s, fontWeight: FontWeight.w900, letterSpacing: 12 * s),
              ),
              SizedBox(width: 6 * s),
              IconButton(
                tooltip: 'Copy code',
                onPressed: () {
                  Clipboard.setData(ClipboardData(text: code));
                  HapticFeedback.selectionClick();
                  ScaffoldMessenger.maybeOf(context)?.showSnackBar(
                    const SnackBar(content: Text('Room code copied'), duration: Duration(seconds: 2)),
                  );
                },
                icon: Icon(Icons.copy_rounded, color: cyan, size: 26 * s),
              ),
            ],
          ),
          Text('Send this code to your friend', style: TextStyle(color: Colors.white60, fontSize: 12 * s, fontWeight: FontWeight.w600)),
        ],
      ),
    );
  }

  Widget _youAre(double s, {required bool cyanSide}) {
    final c = cyanSide ? cyan : orange;
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        Container(width: 12 * s, height: 12 * s, decoration: BoxDecoration(color: c, shape: BoxShape.circle)),
        SizedBox(width: 8 * s),
        Flexible(
          child: Text(
            cyanSide ? 'You are the CYAN penguin (left)' : 'You are the ORANGE penguin (right)',
            style: TextStyle(color: c, fontSize: 14 * s, fontWeight: FontWeight.w800),
          ),
        ),
      ],
    );
  }

  Widget _mapPill(double s) {
    return InkWell(
      onTap: widget.onToggleMap,
      borderRadius: BorderRadius.circular(30 * s),
      child: Container(
        padding: EdgeInsets.symmetric(horizontal: 14 * s, vertical: 7 * s),
        decoration: BoxDecoration(
          color: Colors.white.withValues(alpha: .08),
          borderRadius: BorderRadius.circular(30 * s),
          border: Border.all(color: Colors.white24),
        ),
        child: Row(
          mainAxisSize: MainAxisSize.min,
          children: [
            Icon(Icons.map_rounded, color: Colors.white, size: 18 * s),
            SizedBox(width: 6 * s),
            Text('MAP: ${widget.mapLabel}  (tap to change)',
                style: TextStyle(color: Colors.white, fontSize: 13 * s, fontWeight: FontWeight.w800)),
          ],
        ),
      ),
    );
  }

  Widget _status(double s, String text, {bool spinner = false, bool ok = false}) {
    return Row(
      mainAxisSize: MainAxisSize.min,
      children: [
        if (spinner)
          SizedBox(width: 18 * s, height: 18 * s, child: const CircularProgressIndicator(strokeWidth: 2.4, color: cyan))
        else if (ok)
          Icon(Icons.check_circle_rounded, color: const Color(0xFF7BD389), size: 22 * s),
        SizedBox(width: 10 * s),
        Flexible(
          child: Text(text, style: TextStyle(color: Colors.white, fontSize: 15 * s, fontWeight: FontWeight.w800)),
        ),
      ],
    );
  }

  Widget _footer(double s) {
    final ping = widget.state.pingMs;
    return Row(
      children: [
        if (ping != null && widget.state.inRoom) ...[
          Icon(Icons.network_check_rounded, color: ping < 120 ? const Color(0xFF7BD389) : orange, size: 16 * s),
          SizedBox(width: 4 * s),
          Text('$ping ms', style: TextStyle(color: Colors.white60, fontSize: 12 * s, fontWeight: FontWeight.w700)),
        ],
        const Spacer(),
        if (!widget.state.inRoom)
          TextButton.icon(
            onPressed: _editServer,
            icon: Icon(Icons.dns_rounded, size: 16 * s, color: Colors.white38),
            label: Text('SERVER', style: TextStyle(color: Colors.white38, fontSize: 12 * s, fontWeight: FontWeight.w800)),
          ),
      ],
    );
  }
}
