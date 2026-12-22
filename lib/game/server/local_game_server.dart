import 'dart:io';
import 'package:flutter/foundation.dart';
import 'package:flutter/services.dart';

/// Lightweight embedded local HTTP server running 100% in Dart on 127.0.0.1.
/// Bypasses Android Chromium WebView 'file:/// origin null' CORS restrictions,
/// allowing Three.js to fetch GLB models, shaders, audio, and ES6 modules seamlessly.
class LocalGameServer {
  HttpServer? _server;
  int _port = 0;
  int get port => _port;
  String get url => 'http://127.0.0.1:$_port/index.html';
  bool get isRunning => _server != null;

  /// Fixed port so the page origin (http://127.0.0.1:PORT) is the same on
  /// every launch. The WebView keeps localStorage per origin, so with a random
  /// port the best score, chosen skins and tutorial progress were lost each
  /// time the app restarted.
  static const int preferredPort = 47821;

  Future<int> start() async {
    if (_server != null) return _port;

    try {
      try {
        _server = await HttpServer.bind(InternetAddress.loopbackIPv4, preferredPort);
      } on SocketException catch (e) {
        // Port taken by something else: still run, saves just won't carry over.
        debugPrint('[LocalGameServer] Port $preferredPort busy ($e), using a random port');
        _server = await HttpServer.bind(InternetAddress.loopbackIPv4, 0);
      }
      _port = _server!.port;
      debugPrint('[LocalGameServer] Started local 3D asset server at http://127.0.0.1:$_port');

      _server!.listen(_handleRequest, onError: (err) {
        debugPrint('[LocalGameServer] Server error: $err');
      });

      return _port;
    } catch (e) {
      debugPrint('[LocalGameServer] Failed to bind local server: $e');
      rethrow;
    }
  }

  Future<void> _handleRequest(HttpRequest request) async {
    // Add full CORS headers for WebGL / Three.js
    request.response.headers.add('Access-Control-Allow-Origin', '*');
    request.response.headers.add('Access-Control-Allow-Methods', 'GET, POST, OPTIONS, HEAD');
    request.response.headers.add('Access-Control-Allow-Headers', '*');
    request.response.headers.add('Cache-Control', 'no-cache');

    if (request.method == 'OPTIONS') {
      request.response.statusCode = HttpStatus.ok;
      await request.response.close();
      return;
    }

    var rawPath = request.uri.path;
    if (rawPath == '/' || rawPath.isEmpty) {
      rawPath = '/index.html';
    }

    final decodedPath = Uri.decodeComponent(rawPath);
    var cleanPath = decodedPath.startsWith('/') ? decodedPath.substring(1) : decodedPath;

    // Normalise alternative lookup prefixes used by bundlers and loaders
    if (cleanPath.startsWith('assets/game/')) {
      cleanPath = cleanPath.substring('assets/game/'.length);
    } else if (cleanPath.startsWith('public/')) {
      cleanPath = cleanPath.substring('public/'.length);
    }

    final fileName = cleanPath.split('/').last;
    final candidateKeys = <String>[
      'assets/game/$cleanPath',
      'assets/game/models/$fileName',
      'assets/game/models/props/$fileName',
      'assets/game/assets/models/props/$fileName',
    ];

    ByteData? byteData;
    for (final key in candidateKeys) {
      try {
        byteData = await rootBundle.load(key);
        break;
      } catch (_) {
        // try next candidate
      }
    }

    if (byteData != null) {
      final bytes = byteData.buffer.asUint8List(byteData.offsetInBytes, byteData.lengthInBytes);

      final contentType = _getContentType(cleanPath);
      request.response.headers.contentType = contentType;
      request.response.contentLength = bytes.length;

      // HEAD requests must NOT contain body bytes in HTTP/1.1
      if (request.method != 'HEAD') {
        request.response.add(bytes);
      }
      await request.response.close();
    } else {
      request.response.statusCode = HttpStatus.notFound;
      request.response.headers.contentType = ContentType.text;
      request.response.write('Not found: $cleanPath');
      await request.response.close();
    }
  }

  ContentType _getContentType(String path) {
    final lower = path.toLowerCase();
    if (lower.endsWith('.html') || lower.endsWith('.htm')) {
      return ContentType.html;
    } else if (lower.endsWith('.js') || lower.endsWith('.mjs')) {
      return ContentType('application', 'javascript', charset: 'utf-8');
    } else if (lower.endsWith('.css')) {
      return ContentType('text', 'css', charset: 'utf-8');
    } else if (lower.endsWith('.json')) {
      return ContentType.json;
    } else if (lower.endsWith('.glb')) {
      return ContentType('model', 'gltf-binary');
    } else if (lower.endsWith('.gltf')) {
      return ContentType('model', 'gltf+json');
    } else if (lower.endsWith('.fbx')) {
      return ContentType('application', 'octet-stream');
    } else if (lower.endsWith('.png')) {
      return ContentType('image', 'png');
    } else if (lower.endsWith('.jpg') || lower.endsWith('.jpeg')) {
      return ContentType('image', 'jpeg');
    } else if (lower.endsWith('.svg')) {
      return ContentType('image', 'svg+xml');
    } else if (lower.endsWith('.webp')) {
      return ContentType('image', 'webp');
    } else if (lower.endsWith('.gif')) {
      return ContentType('image', 'gif');
    } else if (lower.endsWith('.ico')) {
      return ContentType('image', 'x-icon');
    } else if (lower.endsWith('.mp3')) {
      return ContentType('audio', 'mpeg');
    } else if (lower.endsWith('.ogg')) {
      return ContentType('audio', 'ogg');
    } else if (lower.endsWith('.wav')) {
      return ContentType('audio', 'wav');
    } else if (lower.endsWith('.woff2')) {
      return ContentType('font', 'woff2');
    } else if (lower.endsWith('.woff')) {
      return ContentType('font', 'woff');
    } else if (lower.endsWith('.ttf')) {
      return ContentType('font', 'ttf');
    }
    return ContentType.binary;
  }

  Future<void> stop() async {
    await _server?.close(force: true);
    _server = null;
    _port = 0;
  }
}
