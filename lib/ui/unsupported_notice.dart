import 'package:flutter/material.dart';
import 'widgets/cartoon_text.dart';

/// Shown instead of the game when the phone can't run the 3D engine (no
/// WebGL 2: a very old graphics chip or an outdated Android System WebView).
class UnsupportedNotice extends StatelessWidget {
  const UnsupportedNotice({super.key});

  @override
  Widget build(BuildContext context) {
    return ColoredBox(
      color: const Color(0xFF0B2135),
      child: SafeArea(
        child: Center(
          child: SingleChildScrollView(
            padding: const EdgeInsets.all(24),
            child: ConstrainedBox(
              constraints: const BoxConstraints(maxWidth: 520),
              child: const Column(
                mainAxisSize: MainAxisSize.min,
                children: [
                  Icon(Icons.system_update_rounded, color: Color(0xFF48CAE4), size: 48),
                  SizedBox(height: 12),
                  CartoonText('UPDATE NEEDED', fontSize: 26, strokeWidth: 6),
                  SizedBox(height: 12),
                  Text(
                    "This phone can't show the game's 3D graphics yet.",
                    textAlign: TextAlign.center,
                    style: TextStyle(color: Colors.white, fontSize: 16, fontWeight: FontWeight.w800),
                  ),
                  SizedBox(height: 10),
                  Text(
                    'Open the Play Store, update "Android System WebView" and "Chrome", then open Twin Penguin Rush again.',
                    textAlign: TextAlign.center,
                    style: TextStyle(color: Color(0xFFD8ECFF), fontSize: 14, fontWeight: FontWeight.w600, height: 1.4),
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
