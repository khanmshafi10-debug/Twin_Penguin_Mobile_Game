// Browser preview of the loading screen and wardrobe, framed at real phone
// sizes. Not part of the app: build with
//   flutter build web -t lib/ui_preview.dart --no-web-resources-cdn
import 'dart:async';
import 'package:flutter/material.dart';
import 'game/models/game_models.dart';
import 'ui/character_select_modal.dart';
import 'ui/loading_screen.dart';

void main() => runApp(const UiPreviewApp());

class UiPreviewApp extends StatelessWidget {
  const UiPreviewApp({super.key});

  @override
  Widget build(BuildContext context) {
    return MaterialApp(
      debugShowCheckedModeBanner: false,
      title: 'Twin Penguin Rush - UI preview',
      theme: ThemeData(brightness: Brightness.dark, useMaterial3: true),
      home: const _PreviewHome(),
    );
  }
}

class _Device {
  final String name;
  final Size size;
  const _Device(this.name, this.size);
}

const _devices = [
  _Device('Pixel 8a', Size(914, 411)),
  _Device('Realme C63', Size(800, 360)),
  _Device('Small phone', Size(640, 360)),
  _Device('Tall 21:9', Size(960, 411)),
  _Device('Tablet', Size(1280, 800)),
];

class _PreviewHome extends StatefulWidget {
  const _PreviewHome();

  @override
  State<_PreviewHome> createState() => _PreviewHomeState();
}

class _PreviewHomeState extends State<_PreviewHome> {
  late String _screen;
  late _Device _device;
  int _run = 0;
  double _progress = 0;
  bool _ready = false;
  bool _dismissed = false;
  Timer? _timer;
  String _leftSkin = 'character_classic';
  String _rightSkin = 'character_scarf';
  String? _toast;
  Timer? _toastTimer;

  @override
  void initState() {
    super.initState();
    final q = Uri.base.queryParameters;
    _screen = q['screen'] == 'wardrobe' ? 'wardrobe' : 'loading';
    final d = int.tryParse(q['d'] ?? '');
    _device = d != null && d >= 0 && d < _devices.length ? _devices[d] : (q['device'] == 'realme' ? _devices[1] : _devices[0]);
    _restartLoading();
  }

  void _restartLoading() {
    _timer?.cancel();
    setState(() {
      _run++;
      _progress = 0;
      _ready = false;
      _dismissed = false;
    });
    // pretend the engine reports progress for ~7 seconds
    _timer = Timer.periodic(const Duration(milliseconds: 120), (t) {
      if (!mounted) return;
      setState(() {
        _progress = (_progress + 0.018).clamp(0, 1);
        if (_progress >= 1) {
          _ready = true;
          t.cancel();
        }
      });
    });
  }

  void _say(String text) {
    _toastTimer?.cancel();
    setState(() => _toast = text);
    _toastTimer = Timer(const Duration(milliseconds: 1800), () {
      if (mounted) setState(() => _toast = null);
    });
  }

  @override
  void dispose() {
    _timer?.cancel();
    _toastTimer?.cancel();
    super.dispose();
  }

  Widget _screenWidget() {
    if (_screen == 'wardrobe') {
      return CharacterSelectModal(
        key: ValueKey('wardrobe$_run'),
        initialLeftSkin: _leftSkin,
        initialRightSkin: _rightSkin,
        onSelectSkin: (side, id) {
          final name = PenguinSkin.availableSkins.firstWhere((s) => s.id == id).name;
          if (side == GameSide.left) {
            _leftSkin = id;
          } else {
            _rightSkin = id;
          }
          _say('Equipped $name on the ${side.name.toUpperCase()} penguin');
        },
        onClose: () => _say('Close tapped (returns to the menu in the game)'),
        onStartRun: () => _say('PLAY tapped (starts a run in the game)'),
      );
    }
    if (_dismissed) {
      return ColoredBox(
        color: const Color(0xFF0B2135),
        child: Center(
          child: FilledButton.icon(
            onPressed: _restartLoading,
            icon: const Icon(Icons.replay),
            label: const Text('Loaded - the game starts here. Replay loading'),
          ),
        ),
      );
    }
    return LoadingScreen(
      key: ValueKey('loading$_run'),
      isReady: _ready,
      progress: _progress,
      onDismissed: () => setState(() => _dismissed = true),
    );
  }

  @override
  Widget build(BuildContext context) {
    final mq = MediaQuery.of(context);
    // ?bare=1 shows only the app screen (used for documentation screenshots).
    if (Uri.base.queryParameters['bare'] == '1') return Scaffold(body: SizedBox.expand(child: _screenWidget()));
    return Scaffold(
      backgroundColor: const Color(0xFF15161A),
      body: Column(
        children: [
          Padding(
            padding: const EdgeInsets.fromLTRB(16, 12, 16, 8),
            child: Wrap(
              spacing: 12,
              runSpacing: 8,
              crossAxisAlignment: WrapCrossAlignment.center,
              children: [
                const Text('Twin Penguin Rush - UI preview',
                    style: TextStyle(fontWeight: FontWeight.w800, fontSize: 16)),
                SegmentedButton<String>(
                  segments: const [
                    ButtonSegment(value: 'loading', label: Text('Loading screen'), icon: Icon(Icons.hourglass_top)),
                    ButtonSegment(value: 'wardrobe', label: Text('Wardrobe'), icon: Icon(Icons.checkroom)),
                  ],
                  selected: {_screen},
                  onSelectionChanged: (v) {
                    setState(() => _screen = v.first);
                    if (_screen == 'loading') _restartLoading();
                  },
                ),
                SegmentedButton<int>(
                  segments: [
                    for (var i = 0; i < _devices.length; i++)
                      ButtonSegment(value: i, label: Text(_devices[i].name), icon: const Icon(Icons.smartphone)),
                  ],
                  selected: {_devices.indexOf(_device)},
                  onSelectionChanged: (v) => setState(() => _device = _devices[v.first]),
                ),
                OutlinedButton.icon(
                  onPressed: _restartLoading,
                  icon: const Icon(Icons.replay),
                  label: const Text('Replay'),
                ),
              ],
            ),
          ),
          Expanded(
            child: Padding(
              padding: const EdgeInsets.all(16),
              child: FittedBox(
                child: Container(
                  padding: const EdgeInsets.all(12),
                  decoration: BoxDecoration(
                    color: Colors.black,
                    borderRadius: BorderRadius.circular(36),
                    boxShadow: const [BoxShadow(color: Colors.black54, blurRadius: 30)],
                  ),
                  child: ClipRRect(
                    borderRadius: BorderRadius.circular(24),
                    child: SizedBox.fromSize(
                      size: _device.size,
                      child: MediaQuery(
                        data: mq.copyWith(size: _device.size, padding: EdgeInsets.zero, viewPadding: EdgeInsets.zero),
                        child: Stack(
                          fit: StackFit.expand,
                          children: [
                            _screenWidget(),
                            if (_toast != null)
                              Positioned(
                                top: 10,
                                left: 0,
                                right: 0,
                                child: Center(
                                  child: Container(
                                    padding: const EdgeInsets.symmetric(horizontal: 14, vertical: 8),
                                    decoration: BoxDecoration(
                                      color: Colors.black87,
                                      borderRadius: BorderRadius.circular(20),
                                    ),
                                    child: Text(_toast!, style: const TextStyle(color: Colors.white, fontSize: 12)),
                                  ),
                                ),
                              ),
                          ],
                        ),
                      ),
                    ),
                  ),
                ),
              ),
            ),
          ),
          Padding(
            padding: const EdgeInsets.only(bottom: 10),
            child: Text(
              '${_device.name}: ${_device.size.width.toInt()} x ${_device.size.height.toInt()} (landscape, logical pixels)',
              style: const TextStyle(color: Colors.white54, fontSize: 12),
            ),
          ),
        ],
      ),
    );
  }
}
