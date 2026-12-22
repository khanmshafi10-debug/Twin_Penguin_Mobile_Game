import 'dart:io';

import 'package:flutter_test/flutter_test.dart';
import 'package:twin_penguin_rush/game/server/local_game_server.dart';

/// Guards the bug fixes applied to the built 3D engine bundle by
/// tools/patch_engine.mjs. If the bundle is ever rebuilt or replaced, these
/// fail until the fixes are re-applied (run: node tools/patch_engine.mjs).
void main() {
  TestWidgetsFlutterBinding.ensureInitialized();

  group('engine bundle fixes', () {
    late String bundle;

    setUpAll(() {
      final dir = Directory('assets/game/assets');
      final file = dir
          .listSync()
          .whereType<File>()
          .firstWhere((f) => f.path.contains('index-BqbgLG9U') && f.path.endsWith('.js'));
      bundle = file.readAsStringSync();
    });

    final expected = <String, String>{
      'real Main Menu API (no hidden run behind the home screen)': 'window.goToMainMenu=',
      'hidden 5 s revive timer disabled inside Flutter': 'window.FlutterBridge?void 0:this.hasRevivedThisRun?setTimeout(',
      'revive can only be used once': 's.hasRevivedThisRun=!0,s.reviveRun()',
      'models get enough time to load on phones': 'a=new Promise(o=>setTimeout(o,6e4))',
      'simulation sub-steps so penguins cannot pass through obstacles': 'Math.ceil(e*60)',
      'frame-rate independent lane change': 'Sr.lerp(n,this.targetX,1-Math.exp(-16*e))',
      'detailed obstacle models fitted to the hitboxes': 'tpr-obstacles-v2',
      'obstacles rebuilt with real tree models after loading': 'this.obstacleManager.rebuildVisuals()',
      'penguin backs readable (not black blobs)': 'mm.name==="Mat_Penguin_Body"',
      'icy log hitbox matches the model': 'this.box.max.set(e.x+.65,.52,e.z+.32)',
      'obstacles spawn out in the fog': 'this.spawnDistanceAhead=85',
      'score messages throttled': 'this._ps!==e',
      'skins reported on engineReady': 'leftSkin:this.leftPenguin.currentSkinKey',
      'saved mute setting reported on engineReady': 'muted:!!this.audioManager.isMuted',
      'forest map worlds present': 'TPR_FOREST=[',
      'river swim and rope swing set pieces': 'const TPRS={',
      'split screen renders two halves': 'tprRender(){',
      'online session in the engine': 'const TPMP={',
      'online: a phone moves only its own penguin (jump)': 'jump(){if(!TPMP.gate(this,"jump"))return;',
      'online: a phone moves only its own penguin (lanes)': 'moveLeft(){if(!TPMP.gate(this,"left"))return;',
      'online: friend penguin moves only from the network': 'gate(c,a){if(!this.on||this.net)return!0;if(c.side!==this.side',
      'in the app the page swipe handler is off (no double moves)': 'this.enabled=e&&!window.FlutterBridge',
      'online runs use fixed synced steps': 'S=MP?TPMP.due()',
      'shared-seed obstacle patterns': 't[Math.floor(TPR_RNG.r()*t.length)].spawn()',
      'each phone judges its own crashes': '(!TPMP.on||TPMP.side==="left")',
      'flutter can open rooms': 'window.mpCreate=u=>TPMP.create(u)',
      'jungle plants registered': 'jungle_palm:e("forest/jungle_palm.glb")',
      'jungle half has its own sky and light': 'B.applyPalette(B.sampleWith(z,TPR_FOREST))',
      'no snowfall in the jungle': 'sf.visible=this.mapId!=="forest"',
      'split map can be chosen': 'm=m==="forest"||m==="split"?m:"alpine"',
      'split obstacles get a look per side': 'this.vA=a,this.vB=b',
      'split food drawn per side': 'this.typesR={}',
      'penguins swim and swing': 'tprMove(e,t){',
      'no jump while on the rope': 'this.penguin.isCrashed||this.penguin.ropeMode||this.isJumping||(',
      'set piece banner sent to Flutter': 'this.postToBridge("section",{kind:e})',
      'ground cut away for river and canyon': 'this.renderer.localClippingEnabled=!0',
      'forest map assets registered': 'forest_oak:e("forest/forest_oak.glb")',
      'map can be switched from Flutter': 'window.setGameMap=',
      'saved map restored at start-up': 'this.setMap(localStorage.getItem("twin_penguin_map")',
      'real loading progress reported': 'this.postToBridge("loadProgress"',
      'anti-aliasing on (HD)': 'antialias:!0,powerPreference',
      'adaptive resolution keeps it smooth': 'this.adaptRes(e)',
      'adaptive resolution follows the real refresh rate': 'adaptRes(e){TPRQ.adapt(this,e)}',
      'steady half-rate mode when a phone cannot keep up': 'if(TPRQ.half&&(TPRQ.skip^=1))return;',
      'refresh rate passed in by the app is used': '/[?&]hz=([0-9.]+)/.exec(sp)',
      'weak GPUs detected (e.g. Mali-G57 in the Realme C63)': 'Mali-(G31|G51|G52|G57|',
      'track is one flat surface per section (not 210 tiles)': 'o.userData.gFull=G,o.userData.gHalf=H',
      'scenery uses cheap Lambert lighting': 'matte:new nn({vertexColors:!0,flatShading:!1})',
      'ground clipping only near a river or canyon': 'TPRQ.clip(act,z,this.warm)',
      'score messages limited to about 12 a second': 'performance.now()-(this._pst||0)>80',
      'lanes match the painted lines': 'this.laneSpacing=1.7',
      'night mode lamps placed': 'this.dressLamps(e,t,c,o)',
      'night lights are instanced (no per-lamp meshes)': 'e.userData.lampInst=L',
      'food drawn once per frame': 'this.obstacleManager.food.draw()',
      'food collectibles system present': 'tpr-food',
      'food trails spawn after obstacle rows': 'this.food.spawnTrail(i)',
      'food count sent to the HUD': 'food:this.obstacleManager&&this.obstacleManager.food?',
      'food count sent on game over': 'this.postToBridge("gameOver",{food:',
      'night trees get twinkling fairy lights': 'prop_tree_m:8,',
      'Aurora Glow skin model registered': 'character_aurora:e("Aurora_Penguin.glb")',
      'saved snowman choice falls back to a penguin': 'x!=="character_olaf"?x:"character_classic"',
    };

    expected.forEach((description, marker) {
      test(description, () {
        expect(bundle.contains(marker), isTrue, reason: 'missing: $marker');
      });
    });

    test('old buggy values are gone', () {
      expect(bundle.contains('this.spawnDistanceAhead=52'), isFalse);
      expect(bundle.contains('Sr.lerp(n,this.targetX,16*e)'), isFalse);
      expect(bundle.contains('setTimeout(o,12e3)'), isFalse);
      expect(bundle.contains('OLAF_Model.fbx'), isFalse, reason: 'snowman skin model should no longer load');
    });
  });

  group('LocalGameServer', () {
    // flutter_test answers every HTTP request with 400 by default; these
    // tests only talk to 127.0.0.1, so allow real connections.
    setUp(() => HttpOverrides.global = null);

    test('binds the fixed port so saves survive app restarts, and serves the game', () async {
      final server = LocalGameServer();
      final port = await server.start();
      addTearDown(server.stop);

      expect(port, LocalGameServer.preferredPort);
      expect(server.url, 'http://127.0.0.1:${LocalGameServer.preferredPort}/index.html');

      final client = HttpClient();
      addTearDown(client.close);
      final req = await client.getUrl(Uri.parse(server.url));
      final res = await req.close();
      expect(res.statusCode, HttpStatus.ok);
      expect(res.headers.contentType?.mimeType, 'text/html');
      await res.drain<void>();

      final missing = await (await client.getUrl(Uri.parse('http://127.0.0.1:$port/nope.txt'))).close();
      expect(missing.statusCode, HttpStatus.notFound);
      await missing.drain<void>();
    });

    test('falls back to a free port when the fixed one is taken', () async {
      final blocker = await ServerSocket.bind(InternetAddress.loopbackIPv4, LocalGameServer.preferredPort);
      addTearDown(blocker.close);
      final server = LocalGameServer();
      final port = await server.start();
      addTearDown(server.stop);
      expect(port, isNot(LocalGameServer.preferredPort));
      expect(port, greaterThan(0));
    });
  });
}
