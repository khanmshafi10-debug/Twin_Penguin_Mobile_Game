// Bug-fix patches for the built 3D engine bundle (assets/game/assets/index-*.js).
//
// The engine's original source isn't in this project, only the built bundle,
// so each fix is an exact text replacement on the bundle. Every patch must
// match exactly once; the script refuses to run otherwise. It skips patches
// that are already applied, so running it twice is safe.
//
//   node tools/patch_engine.mjs            apply
//   node tools/patch_engine.mjs --check    report status only

import fs from 'node:fs';
import path from 'node:path';
import { fileURLToPath } from 'node:url';

const root = path.resolve(path.dirname(fileURLToPath(import.meta.url)), '..');
const bundle = path.join(root, 'assets/game/assets/index-BqbgLG9U.js');

const PATCHES = [
  {
    id: 'asset-timeouts',
    why: 'Models got 3 s each / 12 s total. On phones ~55 models load at once through the local server, so many timed out and the penguins fell back to placeholder shapes.',
    find: 'a=new Promise(o=>setTimeout(o,12e3))',
    replace: 'a=new Promise(o=>setTimeout(o,6e4))',
  },
  {
    id: 'asset-timeouts-per-file',
    why: 'Per-file load timeout raised from 2-3 s to 30 s (same reason as above).',
    find: '.fbx")?2e3:3e3',
    replace: '.fbx")?3e4:3e4',
  },
  {
    id: 'lane-lerp-framerate',
    why: 'Lane change used lerp(16*dt). Below ~16 fps the factor exceeded 1 and the penguin overshot its lane and wobbled. Now frame-rate independent.',
    find: 'Sr.lerp(n,this.targetX,16*e)',
    replace: 'Sr.lerp(n,this.targetX,1-Math.exp(-16*e))',
  },
  {
    id: 'log-hitbox-min',
    why: 'Icy log hitbox was deeper and taller than the log you can see (crash while visibly clear of it). Matched to the model.',
    find: 'this.box.min.set(e.x-.65,0,e.z-.4)',
    replace: 'this.box.min.set(e.x-.65,0,e.z-.32)',
  },
  {
    id: 'log-hitbox-max',
    why: 'Log top was 0.68 m in the hitbox but ~0.5 m on screen.',
    find: 'this.box.max.set(e.x+.65,.68,e.z+.4)',
    replace: 'this.box.max.set(e.x+.65,.52,e.z+.32)',
  },
  {
    id: 'arch-beam-lower',
    supersededBy: 'tpr-obstacles-v2',
    why: 'The ice arch hitbox starts at 0.52 m but its bar was drawn at ~1.1-1.6 m, above the penguin\'s head, so it looked passable but killed you. The bar now sits where the hitbox is.',
    find: 'h.position.set(0,1.45,0)',
    replace: 'h.position.set(0,.95,0)',
  },
  {
    id: 'arch-top-lower',
    supersededBy: 'tpr-obstacles-v2',
    why: 'Snow cap on the arch bar, moved with the bar.',
    find: 'd.position.set(0,1.62,0)',
    replace: 'd.position.set(0,1.12,0)',
  },
  {
    id: 'arch-icicles-lower',
    supersededBy: 'tpr-obstacles-v2',
    why: 'Icicles hang from the bar; tips now end just above the hitbox start.',
    find: '_.position.set(f,1.25,0)',
    replace: '_.position.set(f,.75,0)',
  },
  {
    id: 'obstacle-models-v2',
    why: 'Obstacles were plain cylinders and cones (the slide arch looked like a brown chair). Detailed models now: a snowy log with bark, rings, snow cap and icicles (jump); a striped ski-race gate with a yellow banner and red/white bars above so it clearly cannot be jumped (slide); the real 3D snowy pine / festive tree models for lane blockers. Hitboxes unchanged, models fitted to them, plus soft ground shadows. Supersedes the arch-* patches.',
    find: `buildMesh(){const e=new nn({color:6045747}),t=new nn({color:15792383}),n=new nn({color:9494767,transparent:!0,opacity:.85}),i=new nn({color:1786674}),r=new nn({color:4871528});switch(this.type){case"ground":{const a=new jn(.24,.24,1.3,8);a.rotateZ(Math.PI*.5);const o=new pe(a,e);o.position.y=.24,o.castShadow=!1,this.group.add(o);const c=new bt(1.2,.1,.35),l=new pe(c,t);l.position.set(0,.44,0),this.group.add(l);const h=new Vn(.15,.45,5),u=new pe(h,n);u.position.set(.48,.22,.1),this.group.add(u);break}case"overhead":{const a=new jn(.1,.1,2.2,6),o=new pe(a,e);o.position.set(-.7,1.1,0);const c=new pe(a,e);c.position.set(.7,1.1,0),this.group.add(o),this.group.add(c);const l=new bt(1.6,.28,.3),h=new pe(l,e);h.position.set(0,1.45,0),this.group.add(h);const u=new bt(1.6,.12,.36),d=new pe(u,t);d.position.set(0,1.62,0),this.group.add(d),[-.4,0,.4].forEach(f=>{const g=new Vn(.08,.35,4);g.rotateX(Math.PI);const _=new pe(g,n);_.position.set(f,1.25,0),this.group.add(_)});break}case"lane":{const a=new jn(.16,.22,1.2,6),o=new pe(a,e);o.position.y=.6,this.group.add(o),[{r:.65,h:.9,y:1.3},{r:.52,h:.8,y:1.8},{r:.36,h:.7,y:2.3}].forEach(u=>{const d=new pe(new Vn(u.r,u.h,7),i);d.position.y=u.y,this.group.add(d);const f=new pe(new Vn(u.r*.7,u.h*.4,7),t);f.position.y=u.y+u.h*.22,this.group.add(f)});const l=new To(.35,0),h=new pe(l,r);h.position.set(.3,.25,.2),this.group.add(h);break}}this.group.traverse(a=>{a.isMesh&&(a.castShadow=!1,a.receiveShadow=!1,a.matrixAutoUpdate=!1,a.updateMatrix())})}`,
    findAlt: `buildMesh(){const e=new nn({color:6045747}),t=new nn({color:15792383}),n=new nn({color:9494767,transparent:!0,opacity:.85}),i=new nn({color:1786674}),r=new nn({color:4871528});switch(this.type){case"ground":{const a=new jn(.24,.24,1.3,8);a.rotateZ(Math.PI*.5);const o=new pe(a,e);o.position.y=.24,o.castShadow=!1,this.group.add(o);const c=new bt(1.2,.1,.35),l=new pe(c,t);l.position.set(0,.44,0),this.group.add(l);const h=new Vn(.15,.45,5),u=new pe(h,n);u.position.set(.48,.22,.1),this.group.add(u);break}case"overhead":{const a=new jn(.1,.1,2.2,6),o=new pe(a,e);o.position.set(-.7,1.1,0);const c=new pe(a,e);c.position.set(.7,1.1,0),this.group.add(o),this.group.add(c);const l=new bt(1.6,.28,.3),h=new pe(l,e);h.position.set(0,.95,0),this.group.add(h);const u=new bt(1.6,.12,.36),d=new pe(u,t);d.position.set(0,1.12,0),this.group.add(d),[-.4,0,.4].forEach(f=>{const g=new Vn(.08,.35,4);g.rotateX(Math.PI);const _=new pe(g,n);_.position.set(f,.75,0),this.group.add(_)});break}case"lane":{const a=new jn(.16,.22,1.2,6),o=new pe(a,e);o.position.y=.6,this.group.add(o),[{r:.65,h:.9,y:1.3},{r:.52,h:.8,y:1.8},{r:.36,h:.7,y:2.3}].forEach(u=>{const d=new pe(new Vn(u.r,u.h,7),i);d.position.y=u.y,this.group.add(d);const f=new pe(new Vn(u.r*.7,u.h*.4,7),t);f.position.y=u.y+u.h*.22,this.group.add(f)});const l=new To(.35,0),h=new pe(l,r);h.position.set(.3,.25,.2),this.group.add(h);break}}this.group.traverse(a=>{a.isMesh&&(a.castShadow=!1,a.receiveShadow=!1,a.matrixAutoUpdate=!1,a.updateMatrix())})}`,
    replace: `buildMesh(){/*tpr-obstacles-v2: detailed obstacles fitted to the same hitboxes*/
const M=(g,m)=>{const x=new pe(g,m);return this.group.add(x),x},
snow=new nn({color:16251903}),moss=new nn({color:0x4f8a35}),FOREST=Nl.map==="forest",
ice=new Rt({color:12577791,roughness:.15,metalness:.1,transparent:!0,opacity:.85,emissive:1056824,emissiveIntensity:.35}),
shade=new Et({color:333896,transparent:!0,opacity:.3,depthWrite:!1}),
blob=(rx,rz)=>{const g=new mr(.5,24);g.rotateX(-Math.PI/2),g.scale(rx*2,1,rz*2),g.translate(0,.015,0),M(g,shade).renderOrder=1},
dome=(sx,sy,sz,x,y,z)=>{const g=new ft(.5,18,8,0,Math.PI*2,0,Math.PI/2);return g.scale(sx,sy,sz),g.translate(x,y,z),g},
icicle=(x,y,z,h)=>{const c=new Vn(.035,h,6);return c.rotateX(Math.PI),c.translate(x,y-h/2,z),c};
switch(this.type){
case"ground":{
const bark=new nn({color:7948842}),ring=new nn({color:14264428}),log=new jn(.23,.23,1.3,16);
log.rotateZ(Math.PI/2),log.translate(0,.23,0),M(log,bark);
const r1=new jn(.205,.205,.02,16);r1.rotateZ(Math.PI/2),r1.translate(.655,.23,0);const r2=new jn(.205,.205,.02,16);r2.rotateZ(Math.PI/2),r2.translate(-.655,.23,0),M(io([r1,r2]),ring);
M(io([dome(1.36,.26,.5,0,.36,0),dome(1.75,.2,.95,0,0,0)]),FOREST?moss:snow);
FOREST||M(io([-.42,-.14,.16,.44].map(x=>icicle(x,.37,.21,.12+Math.abs(x)*.12))),ice);
blob(.85,.45);break}
case"overhead":{if(FOREST){const bark=new nn({color:0x6b4a2f}),ring=new nn({color:0xc9a06a}),leaf=new nn({color:0x3f8a35}),leaf2=new nn({color:0x58a03f}),chev=new nn({color:0xffd23f}),posts=[];for(const x of[-.76,.76]){const g=new jn(.13,.16,2.3,9);g.translate(x,1.15,0),posts.push(g)}M(io(posts),bark);const beam=new jn(.18,.18,1.75,10);beam.rotateZ(Math.PI/2),beam.translate(0,.78,0),M(beam,bark);const q1=new jn(.165,.165,.02,10);q1.rotateZ(Math.PI/2),q1.translate(.876,.78,0);const q2=new jn(.165,.165,.02,10);q2.rotateZ(Math.PI/2),q2.translate(-.876,.78,0),M(io([q1,q2]),ring);M(io([-.48,0,.48].map(x=>{const c=new Vn(.11,.17,3);return c.rotateX(Math.PI),c.scale(1,1,.3),c.translate(x,.78,.19),c})),chev);const can=[];for(const[x,y,r]of[[0,1.75,.62],[-.5,1.6,.5],[.5,1.6,.5],[-.25,2.1,.45],[.3,2.05,.45]]){const g=new ft(r,10,8);g.scale(1.3,1,.55),g.translate(x,y,0),can.push(g)}M(io(can),leaf);const vines=[];for(const x of[-.55,-.2,.15,.5]){const g=new jn(.03,.02,.3,5);g.translate(x,1.12,.05),vines.push(g)}M(io(vines),leaf2);blob(.9,.28);break}
const red=new nn({color:15087942}),white=new nn({color:16316671}),navy=new nn({color:1911631}),
banner=new Rt({color:16762172,roughness:.45,emissive:6045440,emissiveIntensity:.3}),
reds=[],whites=[];
for(const x of[-.74,.74])for(let k=0;k<6;k++){const c=new jn(.07,.07,.367,10);c.translate(x,.367*k+.1835,0),(k%2?whites:reds).push(c)}
const top=new bt(1.62,.14,.16);top.translate(0,2.13,0),reds.push(top);for(const[y,arr]of[[1.25,whites],[1.62,reds],[1.99,whites]]){const g=new bt(1.42,.09,.06);g.translate(0,y,0),arr.push(g)}M(io(reds),red),M(io(whites),white);
const b=new bt(1.44,.34,.07);b.translate(0,.72,0),M(b,banner);
M(io([-.48,0,.48].map(x=>{const c=new Vn(.11,.17,3);return c.rotateX(Math.PI),c.scale(1,1,.3),c.translate(x,.72,.05),c})),navy);
M(dome(1.7,.16,.3,0,2.2,0),snow);
M(io([-.6,-.3,0,.3,.6].map((x,k)=>icicle(x,2.06,.06,.1+(k%2)*.08))),ice);
blob(.9,.28);break}
case"lane":{
const L=Nl.loader,src=L&&(FOREST&&L.getModel(Math.random()<.65?"jungle_bamboo":"forest_birch")||L.getModel(Math.random()<.5?"prop_pine_m":"prop_tree_m")||L.getModel("prop_pine_m"));
if(src){const c=src.clone(!0),z=new Ht().setFromObject(c).getSize(new P),k=Math.min(1.45/z.x,1.45/z.z,4.4/z.y);c.scale.multiplyScalar(k);const bb=new Ht().setFromObject(c),cc=bb.getCenter(new P);c.position.x-=cc.x,c.position.z-=cc.z,c.position.y-=bb.min.y,this.group.add(c)}
else{const e=new nn({color:6045747}),t=new nn({color:15792383}),i=new nn({color:1786674}),r=new nn({color:4871528});const a=new jn(.16,.22,1.2,6),o=new pe(a,e);o.position.y=.6,this.group.add(o),[{r:.65,h:.9,y:1.3},{r:.52,h:.8,y:1.8},{r:.36,h:.7,y:2.3}].forEach(u=>{const d=new pe(new Vn(u.r,u.h,7),i);d.position.y=u.y,this.group.add(d);const f=new pe(new Vn(u.r*.7,u.h*.4,7),t);f.position.y=u.y+u.h*.22,this.group.add(f)});const l=new To(.35,0),h=new pe(l,r);h.position.set(.3,.25,.2),this.group.add(h);}
blob(.8,.8);{const st=new nn({color:FOREST?8223340:10135216,flatShading:!0}),mo=new nn({color:FOREST?5212725:16054783,flatShading:!0}),g1=new To(.78,1);g1.scale(1,.85,.95),g1.translate(0,.42,0),M(g1,st).userData.alt=1;const g2=new To(.5,1);g2.scale(1.15,.45,1),g2.translate(.05,.98,0),M(g2,mo).userData.alt=1;const g3=new mr(1.05,20);g3.rotateX(-Math.PI/2),g3.translate(0,-.29,0);const fo=M(g3,new Et({color:16777215,transparent:!0,opacity:.5,depthWrite:!1}));fo.userData.alt=1,fo.renderOrder=2}break}}
this.group.traverse(a=>{a.isMesh&&(a.castShadow=!1,a.receiveShadow=!1,a.matrixAutoUpdate=!1,a.updateMatrix())})}
`,
  },
  {
    id: 'obstacle-rebuild-method',
    why: 'Lets the obstacle pool rebuild its visuals once the 3D models have loaded.',
    find: 'getActiveObstacles(){return this.activeObstacles}',
    replace: 'rebuildVisuals(){for(const k in this.pool)for(const o of this.pool[k]){for(;o.group.children.length;)o.group.remove(o.group.children[0]);o.buildMesh()}}getActiveObstacles(){return this.activeObstacles}',
  },
  {
    id: 'obstacle-rebuild-after-load',
    why: 'Obstacles are created before models load; rebuild them with the real tree models once loading finishes.',
    find: 'this.leftPenguin.applySkin(e),this.rightPenguin.applySkin(t)}',
    replace: 'this.leftPenguin.applySkin(e),this.rightPenguin.applySkin(t),Nl.loader=this.assetLoader,this.obstacleManager.rebuildVisuals()}',
  },
  {
    id: 'lane-spacing-matches-paint',
    why: 'The painted lane lines are 1.7 m apart (dividers at 2.25 / 3.95 either side of each track centre) but penguins and obstacles used 1.4 m lanes, so outer-lane obstacles sat 0.3 m off the paint and the 1.6 m gate spilled over its lane lines. Gameplay lanes now match the paint.',
    find: 'this.laneSpacing=1.4',
    replace: 'this.laneSpacing=1.7',
  },
  {
    id: 'lane-edge-lines-left',
    why: 'Only the two inner lane dividers were painted, so outer lanes had no edge line and obstacles in them looked misplaced. Paint both outer edges too.',
    find: 'for(const u of[-3.95,-2.25])',
    replace: 'for(const u of[-5.65,-3.95,-2.25,-.55])',
  },
  {
    id: 'lane-edge-lines-right',
    why: 'Same for the right (orange) track.',
    find: 'for(const u of[2.25,3.95])',
    replace: 'for(const u of[.55,2.25,3.95,5.65])',
  },
  {
    id: 'spawn-further-ahead',
    why: 'Obstacles appeared only 52 m ahead, inside the visible range, so they popped in and at top speed gave ~1.4 s to react. Spawned at 85 m they fade in from the fog.',
    find: 'this.spawnDistanceAhead=52',
    replace: 'this.spawnDistanceAhead=85',
  },
  {
    id: 'gate-wood-colour',
    why: 'The start gate pillars were almost black brown and right beside the menu camera, so the home screen showed two black boxes. Lighter, warmer wood.',
    find: 'color:5125166,roughness:.7,metalness:.05',
    replace: 'color:9132587,roughness:.75,metalness:.05,emissive:3483664,emissiveIntensity:.35',
  },
  {
    id: 'substep-simulation',
    why: 'Collision was checked once per frame. At 36 m/s a slow frame moved obstacles up to 3.6 m, so penguins could pass straight through them. The run now updates in steps of at most 1/60 s (under 0.6 m at top speed), and the food is drawn once per frame.',
    find: 'if(this.state===je.PLAYING){const t=this.tutorialManager?this.tutorialManager.getTimeScale():1,n=e*t;this.difficultyManager.update(n);const i=this.difficultyManager.getSpeed();this.leftController.update(n,i),this.rightController.update(n,i),this.scoreManager.addDistance(i*n);const r=this.leftPenguin.position.z;this.environmentManager.update(r,n),this.obstacleManager.update(n,r),this.tutorialManager&&this.tutorialManager.update(e,r),this.collisionManager.checkCollisions(),this.cameraManager.update(n,this.leftPenguin,this.rightPenguin),this.particleSystem.update(n,r)}',
    replace: 'if(this.state===je.PLAYING){const S=Math.max(1,Math.ceil(e*60)),E=e/S;for(let k=0;k<S&&this.state===je.PLAYING;k++){const t=this.tutorialManager?this.tutorialManager.getTimeScale():1,n=E*t;this.difficultyManager.update(n);const i=this.difficultyManager.getSpeed();this.leftController.update(n,i),this.rightController.update(n,i),this.scoreManager.addDistance(i*n);const r=this.leftPenguin.position.z;this.environmentManager.update(r,n),this.obstacleManager.update(n,r),this.tutorialManager&&this.tutorialManager.update(E,r),this.collisionManager.checkCollisions()}this.obstacleManager.food&&this.obstacleManager.food.draw();const T=e*(this.tutorialManager?this.tutorialManager.getTimeScale():1);this.cameraManager.update(T,this.leftPenguin,this.rightPenguin),this.particleSystem.update(T,this.leftPenguin.position.z)}',
  },
  {
    id: 'throttle-score-bridge',
    why: 'Score was posted to Flutter every frame (60+ messages/s), forcing a full Flutter rebuild each frame. Now only when the numbers change.',
    find: 'this.postToBridge("scoreUpdate",{score:e,best:t,combo:this.scoreManager.combo,speedPercent:this.difficultyManager.getSpeedPercentage()})',
    replace: '(this._ps!==e||this._pb!==t||this._pc!==this.scoreManager.combo)&&(this._ps=e,this._pb=t,this._pc=this.scoreManager.combo,this.postToBridge("scoreUpdate",{score:e,best:t,combo:this.scoreManager.combo,food:this.obstacleManager&&this.obstacleManager.food?this.obstacleManager.food.count:0,speedPercent:this.difficultyManager.getSpeedPercentage()}))',
  },
  {
    id: 'no-hidden-revive-timer-in-flutter',
    why: 'After a crash the engine ran its own (hidden) 5 s revive countdown. Inside the app Flutter shows the revive/game-over screens, so if you tapped Revive or Play Again within 5 s that hidden timer still fired and forced GAME OVER in the middle of the new run.',
    find: 'this.hasRevivedThisRun?setTimeout(',
    replace: 'window.FlutterBridge?void 0:this.hasRevivedThisRun?setTimeout(',
  },
  {
    id: 'revive-once',
    why: 'Revive from Flutter never marked the run as revived, so revives were unlimited.',
    find: 'window.reviveGame=()=>{s&&s.reviveRun()}',
    replace: 'window.reviveGame=()=>{s&&(s.hasRevivedThisRun=!0,s.reviveRun())}',
  },
  {
    id: 'go-to-main-menu-api',
    why: 'Flutter\'s "Main Menu" called restartGame(), which started a new run behind the home screen; the penguins then crashed and Game Over popped up over the menu. This adds a real "go to menu".',
    find: 'window.setWebHUDVisible=',
    replace: 'window.goToMainMenu=()=>{s&&s.setState(je.MAIN_MENU)},window.setWebHUDVisible=',
  },
  {
    id: 'loading-progress-to-flutter',
    why: 'Flutter\'s loading bar was simulated and sat at 95% while models were still loading. Report the real progress.',
    find: 'this.uiManager.updateLoadingProgress(e,this.assetLoader.describe(t))',
    replace: 'this.uiManager.updateLoadingProgress(e,this.assetLoader.describe(t)),this.postToBridge("loadProgress",{progress:e,label:this.assetLoader.describe(t)})',
  },
  {
    id: 'menu-penguins-face-player',
    why: 'On the home screen the penguins showed only the backs of their heads, playing the run animation in place. They now idle and face the player; every run/revive turns them forward again (see menu-reset-facing).',
    find: 'case je.MAIN_MENU:this.inputManager.setEnabled(!1),this.uiManager.updateMenuBestScore(this.scoreManager.bestScore),this.uiManager.showScreen("menu"),this.audioManager.stopBgm(),this.resetGameScene();break;',
    replace: 'case je.MAIN_MENU:this.inputManager.setEnabled(!1),this.uiManager.updateMenuBestScore(this.scoreManager.bestScore),this.uiManager.showScreen("menu"),this.audioManager.stopBgm(),this.resetGameScene(),this.leftPenguin.group.rotation.y=Math.PI,this.rightPenguin.group.rotation.y=Math.PI,this.leftPenguin.setAnimation("idle"),this.rightPenguin.setAnimation("idle");break;',
  },
  {
    id: 'menu-reset-facing',
    why: 'Turn the penguins back to face down the track whenever a run starts or a revive happens.',
    find: 'revive(){this.animationState="run",',
    replace: 'revive(){this.swimY=0,this.ropeMode=!1,this.group.rotation.y=0,this.animationState="run",',
  },
  {
    id: 'menu-camera-lift',
    why: 'Menu framing put the penguins at the very bottom edge, hidden behind the LEFT/RIGHT badges. On menu screens the camera tilts down slightly so they sit just above the badges; it eases back for the run.',
    find: 'this._desiredLook.set(0,this.lookAtOffset.y+r*.2,i+this.lookAtOffset.z)',
    replace: 'this._desiredLook.set(0,this.lookAtOffset.y+r*.2-(this.menuLift||0),i+this.lookAtOffset.z)',
  },
  {
    id: 'menu-camera-lift-state',
    why: 'Set the menu tilt from the game state.',
    find: 'setState(e){switch(this.state=e,',
    replace: 'setState(e){switch(this.state=e,this.cameraManager.menuLift=e===je.MAIN_MENU||e===je.CHAR_SELECT?1.8:0,',
  },
  {
    id: 'animate-during-countdown',
    why: 'During 3-2-1 the whole scene froze (no animation or camera updates). It now keeps animating and the camera eases into the run view.',
    find: 'this.state===je.MAIN_MENU||this.state===je.CHAR_SELECT||this.state===je.TUTORIAL||this.state===je.PAUSED',
    replace: 'this.state===je.MAIN_MENU||this.state===je.CHAR_SELECT||this.state===je.TUTORIAL||this.state===je.PAUSED||this.state===je.COUNTDOWN',
  },
  {
    id: 'penguin-back-readable',
    why: 'Seen from the run camera the penguins are viewed from behind, and their body material is near pure black, so they read as black blobs. A deep slate colour with a faint glow keeps them "black" but shows the shape and shading.',
    find: 't.traverse(h=>{if(!h.isMesh)return;const u=(h.name||"").toLowerCase();',
    replace: 't.traverse(h=>{if(!h.isMesh)return;const mm=h.material;mm&&mm.name==="Mat_Penguin_Body"&&!mm.userData.tprLit&&(mm.color.setHex(2832204),mm.emissive&&mm.emissive.setHex(989480),mm.roughness=.55,mm.userData.tprLit=!0);const u=(h.name||"").toLowerCase();',
  },
  {
    id: 'hd-antialias',
    why: 'Anti-aliasing was off, so every edge looked jagged. MSAA is cheap on mobile tile GPUs.',
    find: 'antialias:!1,powerPreference:"high-performance",precision:"highp",stencil:!1',
    replace: 'antialias:!0,powerPreference:"high-performance",precision:"highp",stencil:!1',
  },
  {
    id: 'hd-pixel-ratio-init',
    why: 'Rendering was capped at 1.25x on phones (blurry on 2.5x screens). Start sharper (1.6x phones, 2x desktop, never above the screen) and let adaptive-resolution keep it smooth.',
    find: 'const t=this.isMobile?1.25:1.5;this.renderer.setPixelRatio(Math.min(window.devicePixelRatio||1,t))',
    replace: 'this.prMax=Math.min(window.devicePixelRatio||1,2),this.pr=Math.min(this.prMax,this.isMobile?1.5:2),this.renderer.setPixelRatio(this.pr)',
  },
  {
    id: 'hd-pixel-ratio-resize',
    why: 'Keep the adaptive resolution when the window is resized/rotated.',
    find: 'const r=this.isMobile?1.25:1.5;this.renderer.setPixelRatio(Math.min(window.devicePixelRatio||1,r))',
    replace: 'this.renderer.setPixelRatio(this.pr||1.25)',
  },
  {
    id: 'adaptive-resolution',
    why: 'Frame rate first, on every screen: it learns the display refresh interval (60/90/120 Hz) from the best recent frame times. When frames start missing that rate it lowers resolution and keeps that level as a ceiling for a while; when frames are on time it raises sharpness again, up to the screen. A 120 Hz phone holds 120 fps; a 60 Hz phone gets maximum sharpness at 60 fps.',
    find: 'loop(){requestAnimationFrame(this.boundLoop);const e=Math.min(this.clock.getDelta(),.1);',
    replace: 'adaptRes(e){if(this._ft=(this._ft||0)+e,this._fn=(this._fn||0)+1,this._fn<90)return;const a=this._ft/this._fn;this._ft=0,this._fn=0;this._best=Math.min((this._best||a)*1.003,a),this._cool=Math.max(0,(this._cool||0)-1),this._ceil=Math.min(this.prMax,(this._ceil||this.prMax)+(this._cool===0?.01:0));let p=this.pr;a>this._best*1.12&&p>1?(this._ceil=Math.max(1,p-.05),p=Math.max(1,p-.15),this._cool=6):this._cool===0&&a<this._best*1.04&&p<this._ceil&&(p=Math.min(this._ceil,p+.1)),p!==this.pr&&(this.pr=p,this.renderer.setPixelRatio(p))}loop(){requestAnimationFrame(this.boundLoop);const e=Math.min(this.clock.getDelta(),.1);this.adaptRes(e);',
  },
  {
    id: 'lantern-glass-pivot',
    why: 'The prop baker enlarged the lantern glass around a wrong point (0, 2.65, -1.2); measured from the model the glass centre is (0.36, 1.83, 0.21). With the wrong pivot the glowing glass ended ~0.7 m away from its metal frame.',
    find: 'new P(0,2.65,-1.2)',
    replace: 'new P(.36,1.83,.21)',
  },
  {
    id: 'night-lamps-pool',
    why: 'The lantern model (Prop_Lantern_Post) was loaded and the prop baker even had glow handling for its glass, but no track segment had a pool for it. Give each segment room for 12 lanterns and 8 lit festive trees.',
    find: 'alpine_lift_base:2,alpine_lift_top:2}',
    replace: 'alpine_lift_base:2,alpine_lift_top:2,prop_lantern:12,prop_tree_m:8,forest_oak:28,forest_fir:28,forest_birch:22,forest_bush:36,forest_fern:50,forest_grass:60,forest_mushroom:12,forest_glowshroom:24,forest_rock:8,forest_log:6,forest_stump:6,forest_flowers:26,jungle_palm:22,jungle_tree:16,jungle_banana:20,jungle_monstera:30,jungle_bamboo:10}',
  },
  {
    id: 'night-lamps-methods',
    why: 'Night mode: lantern posts (scaled 1.4x to street-lamp height) every 12 m along both outer track edges, turned so the lamp faces the track, a bright two-layer glow at each lamp head, a soft cone of light down to the snow and a warm light pool below; plus festive trees off the road wrapped in twinkling fairy lights (one instanced draw call per segment) with a gold star and a warm glow on the snow. Decoration only (outside the lanes, no collision). All of it is instanced (6 draw calls per segment) and reused when segments recycle, so nothing is allocated while running.',
    find: 'dressSegment(e,t){',
    replace: 'makeLampFx(){const R=(w,st)=>{const cv=document.createElement("canvas");cv.width=cv.height=w;const g=cv.getContext("2d"),r=g.createRadialGradient(w/2,w/2,0,w/2,w/2,w/2);st.forEach(([o,c])=>r.addColorStop(o,c)),g.fillStyle=r,g.fillRect(0,0,w,w);const t=new u_(cv);return t.colorSpace=yt,t},core=R(128,[[0,"rgba(255,252,240,1)"],[.22,"rgba(255,226,160,.9)"],[.55,"rgba(255,176,86,.3)"],[1,"rgba(255,150,60,0)"]]),soft=R(128,[[0,"rgba(255,214,146,.75)"],[.45,"rgba(255,172,92,.25)"],[1,"rgba(255,150,60,0)"]]),dotTex=R(64,[[0,"rgba(255,255,255,1)"],[.32,"rgba(255,255,255,.6)"],[1,"rgba(255,255,255,0)"]]),bc=document.createElement("canvas");bc.width=4,bc.height=128;const bg=bc.getContext("2d"),lg=bg.createLinearGradient(0,0,0,128);lg.addColorStop(0,"rgba(255,218,156,.95)"),lg.addColorStop(1,"rgba(255,190,110,0)"),bg.fillStyle=lg,bg.fillRect(0,0,4,128);const beamTex=new u_(bc);beamTex.colorSpace=yt;const A=(map,color,opacity,side=0)=>new Et({map,color,transparent:!0,depthWrite:!1,blending:2,fog:!1,opacity,side}),beam=new jn(.12,1.55,2.5,24,1,!0);beam.translate(0,-1.25,0);const rc=document.createElement("canvas");rc.width=64,rc.height=256;const rg=rc.getContext("2d"),hz=rg.createLinearGradient(0,0,64,0);hz.addColorStop(0,"rgba(255,244,210,0)"),hz.addColorStop(.5,"rgba(255,244,210,1)"),hz.addColorStop(1,"rgba(255,244,210,0)"),rg.fillStyle=hz,rg.fillRect(0,0,64,256),rg.globalCompositeOperation="destination-in";const vt=rg.createLinearGradient(0,0,0,256);vt.addColorStop(0,"rgba(0,0,0,.9)"),vt.addColorStop(1,"rgba(0,0,0,0)"),rg.fillStyle=vt,rg.fillRect(0,0,64,256);const rayTex=new u_(rc);rayTex.colorSpace=yt;const pg=new Hn(5.8,4.6);return pg.rotateX(-Math.PI/2),{rayG:new Hn(3.2,17),rayM:A(rayTex,0xfff1c2,.2,2),core:A(core,16777215,1),soft:A(soft,16766904,.8),beam:A(beamTex,16767400,.34,2),pool:A(soft,16761470,.95),hg:new Hn(1.35,1.35),sg:new Hn(4.4,4.4),bg:beam,pg,dotG:new Hn(1,1),dotA:A(dotTex,16777215,1),dotB:A(dotTex,16777215,1)}}dressLamps(e,t,c,o){const F=this.lampFx||(this.lampFx=this.makeLampFx()),col=this._dotCol||(this._dotCol=new te);let L=e.userData.lampInst;if(!L){L={pool:new bo(F.pg,F.pool,24),beam:new bo(F.bg,F.beam,12),soft:new bo(F.sg,F.soft,12),core:new bo(F.hg,F.core,12),dotA:new bo(F.dotG,F.dotA,160),dotB:new bo(F.dotG,F.dotB,160),ray:new bo(F.rayG,F.rayM,8)};const ro={pool:2,beam:3,soft:4,core:5,dotA:6,dotB:6,ray:7};for(const k in L){const q=L[k];q.frustumCulled=!1,q.renderOrder=ro[k],q.instanceMatrix.setUsage(Tu),q.count=0,e.add(q)}e.userData.lampInst=L}for(const k in L)L[k].count=0;const put=(q,x,y,z,sc,h)=>{const n=q.count;n>=q.instanceMatrix.count||(Pl.set(x,y,z),Cl.identity(),Ll.setScalar(sc),Rl.compose(Pl,Cl,Ll),q.setMatrixAt(n,Rl),h!=null&&q.setColorAt(n,col.setHex(h)),q.count=n+1)};if(t&&/night$/.test(t.id)){for(const s of[-1,1])for(let z=-o+4;z<o;z+=12){if(!c("prop_lantern",s*6.646,0,z,1.4,s>0?3.747:.605))continue;const lx=s*6.065,lz=z+s*.045;put(L.pool,lx,.04,lz,1),put(L.beam,lx,2.5,lz,1),put(L.soft,lx,2.56,lz+.08,1),put(L.core,lx,2.56,lz+.1,1)}const pal=[16765562,16734830,8382719,10288778,16747238];if(this.map==="forest"){const ff=[0xc8ff6a,0xfff07a,0x9cff8a];for(const s of[-1,1])for(let k=0;k<28;k++)put(k%2?L.dotB:L.dotA,s*(6.8+Math.random()*14),.5+Math.random()*3.2,-o+Math.random()*o*2,.3+Math.random()*.22,ff[k%3])}else for(const s of[-1,1])for(let z=-o+9;z<o;z+=15){const x=s*(10.5+Math.random()*3),rot=Math.random()*Math.PI*2;if(!c("prop_tree_m",x,0,z,1,rot))continue;for(let k=0;k<14;k++){const f=k/13,a=f*Math.PI*5+rot,r=1.45*(1-f*.82)+.14;put(k%2?L.dotB:L.dotA,x+Math.cos(a)*r,.9+f*4.4,z+Math.sin(a)*r,.5,pal[k%5])}put(L.dotA,x,5.95,z,1.5,16764006),put(L.pool,x,.04,z,.85)}}if(this.map==="forest"&&!(t&&/night$/.test(t.id)))for(let k=0;k<5;k++){const s=k%2?1:-1,n=L.ray.count;if(n>=L.ray.instanceMatrix.count)break;Pl.set(s*(5+Math.random()*9),8.5,-o+Math.random()*o*2),Il.set(0,0,s*-.36,"YXZ"),Cl.setFromEuler(Il),Ll.set(1+Math.random()*.7,1,1),Rl.compose(Pl,Cl,Ll),L.ray.setMatrixAt(n,Rl),L.ray.count=n+1}for(const k in L){const q=L[k];q.instanceMatrix.needsUpdate=!0,q.instanceColor&&(q.instanceColor.needsUpdate=!0)}}dressSegment(e,t){',
  },
  {
    id: 'night-preview-param',
    why: 'Preview helper for developers: open index.html?night=1 to dress every track segment as night (lamps visible immediately). The app never adds this parameter, so normal play is unaffected.',
    find: '{const n=e.userData.pools;if(!n)return;',
    replace: '{/[?&]night=1/.test(location.search)&&(t=zt[2]);const n=e.userData.pools;if(!n)return;',
  },
  {
    id: 'night-lamps-dress',
    why: 'Place the night lamps whenever a track segment is dressed for its biome.',
    find: ',h=-13.5;',
    replace: ',h=-13.5;this.dressLamps(e,t,c,o);',
  },
  {
    id: 'remove-snowman-skin-model',
    why: 'The snowman skin was removed from the game. Stop loading its model (an FBX plus the FBX loader), which also makes start-up faster.',
    find: 'character_olaf:["/assets/models/Olaf_char/OLAF_Model.fbx","./assets/models/Olaf_char/OLAF_Model.fbx","assets/models/Olaf_char/OLAF_Model.fbx","/models/OLAF_Model.fbx","./models/OLAF_Model.fbx","/public/models/OLAF_Model.fbx","./public/models/OLAF_Model.fbx","public/models/OLAF_Model.fbx"],',
    replace: '',
    removedMarker: 'OLAF_Model.fbx',
  },
  {
    id: 'remove-snowman-saved-choice',
    why: 'Players who had the snowman equipped get a penguin instead of a placeholder shape.',
    find: 'const e=localStorage.getItem("twin_penguin_left_skin")||"character_classic",t=localStorage.getItem("twin_penguin_right_skin")||"character_scarf";',
    replace: 'const e=(x=>x&&x!=="character_olaf"?x:"character_classic")(localStorage.getItem("twin_penguin_left_skin")),t=(x=>x&&x!=="character_olaf"?x:"character_scarf")(localStorage.getItem("twin_penguin_right_skin"));',
  },
  {
    id: 'night-darker-for-lamps',
    why: 'The night palette was lit almost like day (ambient .92, moon 1.25) with a pale fog, so lamps could not stand out. Darker night lighting and a deep navy fog make the lanterns glow.',
    find: 'skyHorizon:1720412,fog:11847902,fogDensity:.0062,ambient:5405340,ambientIntensity:.92,sun:12904703,sunIntensity:1.25,hemiSky:6333946,hemiGround:2374485,hemiIntensity:.65',
    replace: 'skyHorizon:1720412,fog:2899536,fogDensity:.0062,ambient:5405340,ambientIntensity:.6,sun:12904703,sunIntensity:.75,hemiSky:6333946,hemiGround:2374485,hemiIntensity:.5',
  },
  {
    id: 'camera-far-mountains',
    why: 'The camera only saw 240 m, which would cut off a distant mountain range. 420 m keeps the peaks whole (depth precision is fine with a 0.1 m near plane).',
    find: 'new It(60,window.innerWidth/window.innerHeight,.1,240)',
    replace: 'new It(60,window.innerWidth/window.innerHeight,.1,420)',
  },
  {
    id: 'camera-far-mountains-resize',
    why: 'Same far distance after resizes.',
    find: 'this.camera.far=240',
    replace: 'this.camera.far=420',
  },
  {
    id: 'mountain-range',
    why: 'createSkyline() only created an empty group, so there were no mountains although every biome defines mountain colours. Builds a low-poly range: a far ridge of tall snow-capped peaks, a nearer ridge that leaves the track centre open, and flanking peaks on both sides. Three merged meshes (3 draw calls), flat shaded, not fogged, and they follow the player so the horizon never runs out. Colours blend per biome (day blue, sunset violet, night navy).',
    find: 'createSkyline(){this.mountainGroup=new tt,this.mountainGroup.name="Skyline",this.scene.add(this.mountainGroup)}',
    replace: 'createSkyline(){this.mountainGroup=new tt,this.mountainGroup.name="Skyline",this.scene.add(this.mountainGroup),this.mountainFarMat=new nn({color:6064821,flatShading:!0,fog:!1}),this.mountainCliffMat=new nn({color:8562120,flatShading:!0,fog:!1}),this.mountainSnowMat=new nn({color:15792383,flatShading:!0,fog:!1});const far=[],cliff=[],snow=[],peak=(list,x,z,h,r,i)=>{const seg=6+i%3,rot=Ae(i,7)*Math.PI*2,g=new Vn(r,h,seg,1);g.translate(0,h/2,0),g.rotateY(rot),g.translate(x,-1,z),list.push(g);const ch=h*(.3+Ae(i,11)*.12),c=new Vn(r*ch/h*1.06,ch,seg,1);c.translate(0,h-ch/2+.05,0),c.rotateY(rot),c.translate(x,-1,z),snow.push(c)};let i=0;for(let x=-200;x<=200;x+=34)peak(far,x+(Ae(i,3)-.5)*18,-175-Ae(i,5)*25,58+Ae(i,9)*42,30+Ae(i,13)*16,i++);for(let x=-150;x<=150;x+=26)Math.abs(x)<38||peak(cliff,x+(Ae(i,3)-.5)*12,-118-Ae(i,5)*22,30+Ae(i,9)*26,20+Ae(i,13)*10,i++);for(const s of[-1,1])for(let k=0;k<4;k++)peak(cliff,s*(62+k*14+Ae(i,3)*10),-35-k*24,34+Ae(i,9)*22,18+Ae(i,13)*8,i++);const add=(list,mat)=>{if(!list.length)return;const m=new pe(io(list),mat);m.frustumCulled=!1,this.mountainGroup.add(m)};add(far,this.mountainFarMat),add(cliff,this.mountainCliffMat),add(snow,this.mountainSnowMat)}',
  },
  {
    id: 'mountain-snow-colour',
    why: 'Snow caps follow the biome: bright by day, pale moonlit blue at night.',
    find: 'this.mountainCliffMat&&n.mountainCliff&&this.mountainCliffMat.color.copy(n.mountainCliff)',
    replace: 'this.mountainCliffMat&&n.mountainCliff&&this.mountainCliffMat.color.copy(n.mountainCliff),this.mountainSnowMat&&n.mountainFar&&this.mountainSnowMat.color.copy(n.mountainFar).lerp(this._snowW||(this._snowW=new te(16251903)),this.map==="forest"?.12:.8)',
  },
  {
    id: 'night-fairy-lights-twinkle',
    why: 'Fairy lights twinkle: two alternating sets fade in and out.',
    find: 'update(e,t=0){this.elapsed+=t,',
    replace: 'update(e,t=0){if(this.elapsed+=t,this.lampFx&&this.lampFx.dotA){const w=Math.sin(this.elapsed*3.2);this.lampFx.dotA.opacity=.62+.38*w,this.lampFx.dotB.opacity=.62-.38*w}',
  },
  {
    id: 'aurora-skin-model',
    why: 'New penguin skin "Aurora Glow" (replaces the removed snowman slot): deep violet feathers with a glowing mint beak and feet. Its body material is named Mat_Penguin_Body_Aurora so the black-blob fix does not repaint it.',
    find: 'character_king:e("King_Penguin.glb"),',
    replace: 'character_king:e("King_Penguin.glb"),character_aurora:e("Aurora_Penguin.glb"),',
  },
  {
    id: 'aurora-skin-label',
    why: 'Loading-screen label for the new skin.',
    find: 'character_king:"polishing the crown",',
    replace: 'character_king:"polishing the crown",character_aurora:"catching the northern lights",',
  },
  {
    id: 'food-collectibles-class',
    why: 'Penguin food collectibles (like coins in other runners): sardine, anchovy, cod and mullet fish, krill, crab, squid, jellyfish and a rare golden fish. Low-poly models built in code with vertex colours, one instanced draw call per food type (5 total). Items float, bob and spin; on pickup they pop with a rising chime, add points, and report their screen position so Flutter can fly an icon into the food counter.',
    find: 'class Ax{',
    replace: `/*tpr-food: penguin food collectibles*/const FOODS=[{t:"fish",tint:0x9cc6e6,v:5,w:30},{t:"fish",tint:0xc6d6e2,v:5,w:14},{t:"fish",tint:0xb0a86a,v:8,w:10},{t:"fish",tint:0xe58a6a,v:6,w:8},{t:"krill",tint:0xffffff,v:3,w:18},{t:"crab",tint:0xffffff,v:10,w:8},{t:"squid",tint:0xffffff,v:12,w:7},{t:"jelly",tint:0xffffff,v:6,w:5}],FOOD_GOLD={t:"fish",tint:0xffc93c,v:30,w:0,gold:!0};
class TprFood{constructor(e,t,n,i,r){this.scene=e,this.left=t,this.right=n,this.score=i,this.audio=r,this.items=[],this.count=0,this.chain=0,this.lastT=0,this.time=0,this.m=new Re,this.q=new Kt,this.eu=new Vt(0,0,0,"YXZ"),this.p=new P,this.sv=new P,this.c=new te,this.total=FOODS.reduce((a,b)=>a+b.w,0),this.types=this.buildTypes()}
part(g,hex){g.deleteAttribute("uv");const n=g.getAttribute("position").count,a=new Float32Array(n*3),c=new te(hex);for(let i=0;i<n;i++)a[i*3]=c.r,a[i*3+1]=c.g,a[i*3+2]=c.b;return g.setAttribute("color",new pt(a,3)),g}
buildTypes(){const T={},S=(r,w,h)=>new ft(r,w,h),lam=new nn({vertexColors:!0,emissive:0x202020,emissiveIntensity:.5}),jel=new Rt({vertexColors:!0,transparent:!0,opacity:.8,roughness:.2,emissive:0x2aa6c8,emissiveIntensity:.7}),mk=(k,parts,cap,mat)=>{const g=io(parts),m=new bo(g,mat,cap);m.count=0,m.frustumCulled=!1,m.instanceMatrix.setUsage(Tu),m.renderOrder=4,this.scene.add(m),T[k]=m},
body=this.part(S(.5,16,10),0xffffff);body.scale(.78,.32,.17);const tail=this.part(new Vn(.17,.3,4),0xdcdcdc);tail.rotateZ(Math.PI/2),tail.scale(1,1,.28),tail.translate(-.48,0,0);const fin=this.part(new Vn(.07,.16,3),0xdcdcdc);fin.translate(.02,.17,0);const e1=this.part(S(.045,8,6),0x101010);e1.translate(.27,.04,.075);const e2=this.part(S(.045,8,6),0x101010);e2.translate(.27,.04,-.075);mk("fish",[body,tail,fin,e1,e2],64,lam);
const kr=[];for(let i=0;i<7;i++){const a=-.5+i*.38,g=this.part(S(.13-i*.012,10,8),i%2?0xff7a5c:0xff9e7a);g.translate(Math.cos(a)*.3,Math.sin(a)*.3*.55,0),kr.push(g)}for(const z of[-.04,.04]){const an=this.part(new jn(.008,.008,.5,4),0xff7a5c);an.rotateZ(1.1),an.translate(.34,.2,z),kr.push(an)}const ke=this.part(S(.03,6,5),0x101010);ke.translate(.33,0,.07),kr.push(ke),mk("krill",kr,40,lam);
const cb=[],bd=this.part(S(.5,16,10),0xe8553a);bd.scale(.8,.34,.6),cb.push(bd);for(const sx of[-1,1]){const cl=this.part(S(.12,10,8),0xf06a45);cl.scale(1.2,.8,1),cl.translate(sx*.44,.06,.2),cb.push(cl);const st=this.part(new jn(.015,.015,.14,4),0xffffff);st.translate(sx*.08,.2,.18),cb.push(st);const ey=this.part(S(.035,6,5),0x101010);ey.translate(sx*.08,.28,.18),cb.push(ey);for(let k=0;k<3;k++){const lg=this.part(new jn(.02,.015,.3,4),0xcc4a2b);lg.rotateZ(sx),lg.translate(sx*.42,-.08,-.1+k*.12),cb.push(lg)}}mk("crab",cb,30,lam);
const sq=[],mt=this.part(new Vn(.17,.55,10),0xd98ad6);mt.translate(0,.42,0),sq.push(mt);const hd=this.part(S(.15,10,8),0xe9a6e6);hd.scale(1,.8,1),hd.translate(0,.12,0),sq.push(hd);for(const sx of[-1,1]){const fn=this.part(new Vn(.09,.2,3),0xd98ad6);fn.rotateZ(sx*1.2),fn.translate(sx*.16,.58,0),sq.push(fn);const ey=this.part(S(.04,6,5),0x101010);ey.translate(sx*.1,.15,.11),sq.push(ey)}for(let k=0;k<6;k++){const a=k/6*Math.PI*2,tn=this.part(new jn(.022,.01,.34,4),0xe9a6e6);tn.translate(Math.cos(a)*.08,-.12,Math.sin(a)*.08),sq.push(tn)}mk("squid",sq,30,lam);
const jf=[],dm=this.part(new ft(.3,16,8,0,Math.PI*2,0,Math.PI/2),0x9de1ff);jf.push(dm);const rim=this.part(new jn(.3,.27,.06,16,1,!0),0xc2ecff);rim.translate(0,-.03,0),jf.push(rim);for(let k=0;k<6;k++){const a=k/6*Math.PI*2,tn=this.part(new jn(.012,.006,.42,4),0xd0f4ff);tn.translate(Math.cos(a)*.17,-.24,Math.sin(a)*.17),jf.push(tn)}mk("jelly",jf,30,jel);
return T}
pick(){let r=TPR_RNG.r()*this.total;for(const f of FOODS)if((r-=f.w)<=0)return f;return FOODS[0]}
spawnTrail(z){for(const side of["left","right"]){if(TPR_RNG.r()<.3)continue;const pl=side==="left"?this.left:this.right,lane=[-1,0,1][TPR_RNG.r()*3|0],kind=this.pick(),n=5+(TPR_RNG.r()*3|0);for(let i=0;i<n;i++){const k=i===n-1&&TPR_RNG.r()<.14?FOOD_GOLD:kind;this.items.push({side,x:pl.getLaneX(lane),z:z-9-i*2.3,k,ph:Math.random()*6.28,taken:0})}}}
chime(gold){const a=this.audio;if(!a||a.isMuted||(a.initContext&&a.initContext(),!a.ctx))return;const c=a.ctx,now=c.currentTime;this.chain=now-this.lastT<.5?Math.min(this.chain+1,8):0,this.lastT=now;const f=(gold?1320:880)*Math.pow(2,[0,2,4,7,9,12,14,16,19][this.chain]/12),o=c.createOscillator(),g=c.createGain();o.type="sine",o.frequency.setValueAtTime(f,now),o.frequency.exponentialRampToValueAtTime(f*1.5,now+.08),g.gain.setValueAtTime(1e-4,now),g.gain.exponentialRampToValueAtTime(gold?.22:.14,now+.01),g.gain.exponentialRampToValueAtTime(1e-4,now+.24),o.connect(g).connect(c.destination),o.start(now),o.stop(now+.26)}
clear(){this.items.length=0;for(const k in this.types)this.types[k].count=0}
update(e,t){this.time+=e;const lp=this.left.penguin,rp=this.right.penguin,lb=lp.getHitbox(),rb=rp.getHitbox();for(let i=this.items.length-1;i>=0;i--){const it=this.items[i];if(it.z>t+8){this.items.splice(i,1);continue}if(it.taken){it.taken+=e/.16,it.taken>=1&&this.items.splice(i,1);continue}const pg=it.side==="left"?lp:rp,b=it.side==="left"?lb:rb;if(!pg.isCrashed&&b.max.x>it.x-.42&&b.min.x<it.x+.42&&b.max.y>.3&&b.min.y<1.2&&b.max.z>it.z-.45&&b.min.z<it.z+.45){it.taken=.001,this.count++,this.camera&&this.post&&(this.p.set(it.x,.9,it.z).project(this.camera),this.post("foodCollected",{x:(this.p.x+1)/2,y:(1-this.p.y)/2,kind:it.k.t,tint:it.k.tint,gold:!!it.k.gold,value:it.k.v,count:this.count})),this.score.bonusPoints+=it.k.v,this.score.triggerUpdates(),this.chime(it.k.gold)}}}
draw(){for(const k in this.types)this.types[k].count=0;for(const it of this.items){const m=this.types[it.k.t];if(m.count>=m.instanceMatrix.count)continue;let y=.78+Math.sin(this.time*3+it.ph)*.1,sc=it.k.gold?1.25:1;if(it.taken){const k=it.taken;y+=k*.5,sc*=Math.max(0,1+k*.4-k*k*1.4)}this.p.set(it.x,y,it.z),this.eu.set(it.k.t==="fish"||it.k.t==="krill"?.15:0,this.time*2.4+it.ph,0),this.q.setFromEuler(this.eu),this.sv.setScalar(sc*1.25),this.m.compose(this.p,this.q,this.sv);const n=m.count;m.setMatrixAt(n,this.m),m.setColorAt(n,this.c.setHex(it.k.tint)),m.count=n+1}for(const k in this.types){const m=this.types[k];m.instanceMatrix.needsUpdate=!0,m.instanceColor&&(m.instanceColor.needsUpdate=!0)}}}
class Ax{`,
  },
  {
    id: 'food-manager-create',
    why: 'Create the food manager with the obstacle manager.',
    find: 'this.spawnDistanceAhead=85,this.tutorialManager=null,',
    replace: 'this.spawnDistanceAhead=85,this.tutorialManager=null,this.food=new TprFood(e,t,n,r,a),',
  },
  {
    id: 'food-spawn-trails',
    why: 'Each obstacle row is followed by a food trail on each side (70% chance), in a random lane, in the gap before the next row.',
    find: 'r&&this.activePairs.push(r)}',
    replace: 'r&&this.activePairs.push(r),this.food.spawnTrail(i)}',
  },
  {
    id: 'food-update',
    why: 'Move, animate and collect food every simulation step.',
    find: 'update(e,t){this.tutorialManager?.isActive||',
    replace: 'update(e,t){this.food.update(e,t),this.tutorialManager?.isActive||',
  },
  {
    id: 'food-clear',
    why: 'Clear food with the obstacles (new run, revive).',
    find: 'clearAll(){for(let e=0;e<this.activeObstacles.length;e++)this.activeObstacles[e].recycle();',
    replace: 'clearAll(){this.food&&this.food.clear();for(let e=0;e<this.activeObstacles.length;e++)this.activeObstacles[e].recycle();',
  },
  {
    id: 'food-reset-count',
    why: 'The food counter restarts with each new run (but survives a revive).',
    find: 'reset(){this.clearAll(),this.spawnTimer=1.2}',
    replace: 'reset(){this.clearAll(),this.food.count=0,this.spawnTimer=1.2}',
  },
  {
    id: 'food-in-game-over',
    why: 'Report food eaten to Flutter for the Game Over card.',
    find: 'this.postToBridge("gameOver",{score:n,',
    replace: 'this.postToBridge("gameOver",{food:this.obstacleManager.food.count,score:n,',
  },
  {
    id: 'food-fly-to-counter-hook',
    why: 'Give the food manager the camera and the Flutter bridge so each pickup reports its screen position; Flutter flies a food icon from there into the HUD counter.',
    find: 'this.collisionManager=new Cx(',
    replace: 'this.obstacleManager.food.camera=this.camera,this.obstacleManager.food.post=this.postToBridge,this.collisionManager=new Cx(',
  },
  {
    id: 'forest-map-biomes',
    why: 'Second map, "Enchanted Forest": its own three worlds (sunny forest, golden-hour woods, firefly night) with green skies, fog, light and hills. The alpine list is kept and swapped in place when the map changes.',
    find: 'class mx{',
    replace: `const TPR_ALPINE=[],TPR_FOREST=[{id:"forest_day",name:"Emerald Jungle",banner:"Emerald Jungle!",emoji:"🌴",palette:{skyTop:0x5fb7f0,skyHorizon:0xddf2c8,fog:0xc9e3b8,fogDensity:.0062,ambient:0xf2f0d8,ambientIntensity:.95,sun:0xfff1c9,sunIntensity:1.45,hemiSky:0xd8f0c0,hemiGround:0x3d5a28,hemiIntensity:.85,accent:0x7bd389,accentIntensity:18,mountainFar:0x5e8f6e,mountainCliff:0x7faf7a,cloud:0xffffff,groundSnow:0x4f7f35,groundIce:0x5f8f3e}},{id:"forest_dusk",name:"Golden Jungle",banner:"Golden Jungle!",emoji:"🌅",palette:{skyTop:0x3b3a78,skyHorizon:0xffb774,fog:0xe8b07e,fogDensity:.0062,ambient:0xffd7a8,ambientIntensity:.85,sun:0xffb266,sunIntensity:1.3,hemiSky:0xffd2a0,hemiGround:0x3a3a22,hemiIntensity:.75,accent:0xffb24d,accentIntensity:20,mountainFar:0x5e5a7a,mountainCliff:0x86766a,cloud:0xffd6b0,groundSnow:0x5e6e2e,groundIce:0x6a7a34}},{id:"forest_night",name:"Firefly Jungle",banner:"Firefly Jungle!",emoji:"✨",palette:{skyTop:0x050c1f,skyHorizon:0x163a44,fog:0x0e2a2e,fogDensity:.0062,ambient:0x4a6a8a,ambientIntensity:.55,sun:0x9fb8ff,sunIntensity:.7,hemiSky:0x4e7a8a,hemiGround:0x101c14,hemiIntensity:.5,accent:0x7cffb0,accentIntensity:22,mountainFar:0x0f2a2a,mountainCliff:0x173a34,cloud:0x2e4458,groundSnow:0x1e3a22,groundIce:0x234428}}];class mx{`,
  },
  {
    id: 'forest-map-assets',
    why: 'Forest asset pack modelled in Blender (tools/blender_forest_pack.py): oak, fir, birch, bush, fern, grass, toadstools, glowing mushrooms, mossy rock, log, stump, flowers.',
    find: 'alpine_ibex:e("alpine/alpine-ibex-2a288a.glb")}',
    replace: 'alpine_ibex:e("alpine/alpine-ibex-2a288a.glb"),forest_oak:e("forest/forest_oak.glb"),forest_fir:e("forest/forest_fir.glb"),forest_birch:e("forest/forest_birch.glb"),forest_bush:e("forest/forest_bush.glb"),forest_fern:e("forest/forest_fern.glb"),forest_grass:e("forest/forest_grass.glb"),forest_mushroom:e("forest/forest_mushroom.glb"),forest_glowshroom:e("forest/forest_glowshroom.glb"),forest_rock:e("forest/forest_rock.glb"),forest_log:e("forest/forest_log.glb"),forest_stump:e("forest/forest_stump.glb"),forest_flowers:e("forest/forest_flowers.glb"),jungle_palm:e("forest/jungle_palm.glb"),jungle_tree:e("forest/jungle_tree.glb"),jungle_banana:e("forest/jungle_banana.glb"),jungle_monstera:e("forest/jungle_monstera.glb"),jungle_bamboo:e("forest/jungle_bamboo.glb")}',
  },
  {
    id: 'forest-map-dressing',
    why: 'Forest dressing per track segment: a dirt path (grass fringe, pebbles, leaf litter) instead of the piste, two rows of trees framing the path plus deep forest behind, bushes, ferns and grass at the path edge, flowers, toadstools (glowing mushrooms at night), rocks, stumps and logs. All instanced; frustum bounds refreshed like the alpine dressing.',
    find: 'makeLampFx(){',
    replace: `tprHills(c){const g=this.mountainGroup;if(!g)return;let h=this.hills;if(!h){h=this.hills=g.clone(!0);const mp=new Map;h.traverse(o=>{if(o.isMesh&&!Array.isArray(o.material)){let m=mp.get(o.material);m||(m=o.material.clone(),mp.set(o.material,m)),o.material=m,o.layers.set(1)}}),g.traverse(o=>{o.isMesh&&o.layers.set(2)}),this.hillMats=[...mp.entries()],this.scene.add(h)}h.visible=!0,h.position.copy(g.position),h.quaternion.copy(g.quaternion),h.scale.copy(g.scale);for(const[o,m]of this.hillMats)o===this.mountainFarMat?m.color.copy(c.mountainFar):o===this.mountainCliffMat?m.color.copy(c.mountainCliff):o===this.mountainSnowMat&&m.color.copy(c.mountainFar).lerp(this._snowW||(this._snowW=new te(16251903)),.12)}makeForestFx(){const cv=document.createElement("canvas");cv.width=256,cv.height=256;const g=cv.getContext("2d"),h=g.createLinearGradient(0,0,256,0);h.addColorStop(0,"#4f7f35"),h.addColorStop(.07,"#6b7a3a"),h.addColorStop(.12,"#8a6a45"),h.addColorStop(.88,"#8a6a45"),h.addColorStop(.93,"#6b7a3a"),h.addColorStop(1,"#4f7f35"),g.fillStyle=h,g.fillRect(0,0,256,256);const dirt=["rgba(110,80,50,.35)","rgba(160,125,85,.35)","rgba(70,55,40,.3)","rgba(150,150,140,.45)","rgba(200,120,50,.35)"];for(let i=0;i<1400;i++){const x=Math.random()*256,y=Math.random()*256,edge=x<34||x>222;g.fillStyle=edge?(i%2?"rgba(70,120,45,.55)":"rgba(95,140,55,.5)"):dirt[i%5],g.beginPath(),g.arc(x,y,edge?1+Math.random()*2.2:.6+Math.random()*1.8,0,6.283),g.fill()}const t=new u_(cv);t.colorSpace=yt,t.wrapS=t.wrapT=1e3,t.repeat.set(1,6),t.anisotropy=4;const geo=new Hn(13.2,60),geo2=new Hn(6.9,60);return geo.rotateX(-Math.PI/2),geo2.rotateX(-Math.PI/2),geo2.translate(-3.3,0,0),{pathG:geo,pathG2:geo2,pathM:new nn({map:t})}}forestTrack(e,on){const sp=this.map==="split",P=e.userData.pisteMesh,F=this.forestFx||(this.forestFx=this.makeForestFx());P&&(P.visible=!on||sp,TPRS.piste(P,sp));let T=e.userData.forestPath,U=e.userData.forestPathS;on&&!sp&&!T&&(T=new pe(F.pathG,F.pathM),T.position.y=.003,T.layers.set(1),e.add(T),e.userData.forestPath=T),on&&sp&&!U&&(U=new pe(F.pathG2,F.pathM),U.position.y=.003,U.layers.set(1),e.add(U),e.userData.forestPathS=U),T&&(T.visible=on&&!sp),U&&(U.visible=on&&sp)}dressForest(e,t,c,o){this.forestTrack(e,!0),e.userData.portalGate&&(e.userData.portalGate.visible=!1);const R=Math.random,night=!!(t&&/night$/.test(t.id)),tree=(x,z)=>{const r=R();c(r<.2?"forest_oak":r<.44?"jungle_tree":r<.68?"jungle_palm":r<.86?"jungle_banana":"forest_birch",x,0,z,.85+R()*.45,R()*6.283)};for(const s of[-1,1]){for(let z=-o+2+R()*3;z<o;z+=5.2+R()*2)tree(s*(9+R()*4),z);for(let z=-o+R()*2;z<o;z+=3.2+R()*1.6)tree(s*(14+R()*24),z);for(let z=-o+R()*2;z<o;z+=3.6+R()*1.5){const m=R()<.55;c(m?"jungle_monstera":"forest_bush",s*(7.4+R()*1.4),0,z,m?1.25+R()*.5:.8+R()*.5,R()*6.283)}for(let z=-o+R()*8;z<o;z+=13+R()*8)c("jungle_bamboo",s*(10.5+R()*3),0,z,.9+R()*.3,R()*6.283);for(let z=-o+R();z<o;z+=2.2+R()*1.2)c(R()<.5?"forest_fern":"forest_grass",s*(6.9+R()*1.1),0,z,1+R()*.6,R()*6.283);for(let z=-o+R()*4;z<o;z+=6+R()*4)c("forest_flowers",s*(8+R()*8),0,z,1.3+R()*.5,R()*6.283);for(let z=-o+R()*6;z<o;z+=9+R()*6)c(night?"forest_glowshroom":"forest_mushroom",s*(7.6+R()*3),0,z,1.5+R()*.6,R()*6.283);for(let z=-o+R()*10;z<o;z+=16+R()*10){const q=R();c(q<.4?"forest_rock":q<.7?"forest_stump":"forest_log",s*(9+R()*6),0,z,.9+R()*.5,R()*6.283)}if(night)for(let z=-o+R()*5;z<o;z+=7+R()*5)c("forest_glowshroom",s*(9.5+R()*6),0,z,1.3+R()*.6,R()*6.283)}const i=e.userData.poolsList||Object.values(e.userData.pools);for(const q of i)for(const m of q.meshes)m.boundingBox=null,m.boundingSphere=null}makeLampFx(){`,
  },
  {
    id: 'forest-map-dress-hook',
    why: 'Dress forest segments with the forest set; alpine segments get their piste back.',
    find: ',h=-13.5;this.dressLamps(e,t,c,o);',
    replace: ',h=-13.5;this.dressLamps(e,t,c,o);if(this.map==="forest"){this.dressForest(e,t,c,o);return}this.map==="split"?this.dressForest(e,t,c,o):this.forestTrack(e,!1);',
  },
  {
    id: 'forest-map-switch',
    why: 'Switch maps: swap the world list, re-dress the track, rebuild obstacles in the matching style, remember the choice.',
    find: 'adaptRes(e){',
    replace: `setMap(m,quiet){m=m==="forest"||m==="split"?m:"alpine",TPR_ALPINE.length||TPR_ALPINE.push(...zt),zt.splice(0,zt.length,...(m==="forest"?TPR_FOREST:TPR_ALPINE)),this.mapId=m,Nl.map=m,this.environmentManager.map=m;try{localStorage.setItem("twin_penguin_map",m)}catch(_){}return quiet||(this.environmentManager.biomeManager.reset(),this.environmentManager.reset(),this.obstacleManager.clearAll(),this.obstacleManager.rebuildVisuals(),this.postToBridge("mapChanged",{map:m})),m}adaptRes(e){`,
  },
  {
    id: 'forest-map-restore',
    why: 'Restore the saved map before the track is built at start-up.',
    find: 'typeof this.environmentManager.reloadAssets=="function"&&this.environmentManager.reloadAssets()',
    replace: 'this.setMap(localStorage.getItem("twin_penguin_map")||"alpine",!0),typeof this.environmentManager.reloadAssets=="function"&&this.environmentManager.reloadAssets()',
  },
  {
    id: 'forest-map-api',
    why: 'Flutter can change the map from the home screen (only while on the menu).',
    find: 'window.goToMainMenu=',
    replace: 'window.setGameMap=m=>s?s.state===je.MAIN_MENU?s.setMap(m):s.mapId:null,window.goToMainMenu=',
  },
  {
    id: 'engine-ready-skins',
    why: 'Tell Flutter which skins and mute setting the engine restored, so the menu badges and the speaker button match reality (the speaker button used to start as "sound on" even when the saved setting was muted, so every tap showed the opposite).',
    find: 'this.postToBridge("engineReady",{bestScore:this.scoreManager.bestScore})',
    replace: 'this.postToBridge("engineReady",{bestScore:this.scoreManager.bestScore,leftSkin:this.leftPenguin.currentSkinKey,rightSkin:this.rightPenguin.currentSkinKey,muted:!!this.audioManager.isMuted,map:this.mapId||"alpine"})',
  },
  {
    id: 'sections-core',
    why: `Temple-Run style set pieces: every few hundred metres the run hits a river (swim) or a canyon (rope swing). Planner, ground cut-out (clipping), river and canyon scenery, splash particles.`,
    find: `const TPR_ALPINE=[],`,
    replace: `const TPRS={list:[],next:0,seq:0,R:11,G:8,LR:150,t:0,ready:!1,warm:0,clip:null,rr:[],cr:[],env:null,onAnnounce:null,
clipify(m){if(!m)return m;this.clip||(this.clip=[new ni(new P(0,0,-1),1e6),new ni(new P(0,0,1),-1e6),new ni(new P(1,0,0),-1),new ni(new P(-1,0,0),-1)]);m.clippingPlanes=this.clip,m.clipIntersection=!0,m.needsUpdate=!0;return m},
setClip(s){const c=this.clip;if(!c)return;if(!s){c[0].constant=1e6;return}const W=s.type==="rope"?1e5:9.2;c[0].constant=s.z1,c[1].constant=-s.z0,c[2].constant=-W,c[3].constant=-W},
reset(){for(const s of this.list)this.free(s);const q=/[?&]sec=(\\d)/.exec(location.search);q&&(window.__tprs=this),this.noObs=!!q&&/[?&]noobs=1/.test(location.search),this.list.length=0,this.next=q?-70:-330-TPR_RNG.r()*70,this.seq=q&&q[1]==="2"?1:0,this.setClip(null)},
plan(z){this.next||(this.next=-330-TPR_RNG.r()*70);for(;this.next>z-760;){const rope=this.seq%2===1,len=rope?this.G*2:this.LR,z0=Math.round(this.next/2)*2,s={type:rope?"rope":"river",z0,z1:z0-len,id:this.seq};rope&&(s.zm=z0-this.G,s.g=this.G,s.Ay=Math.sqrt(this.R*this.R-this.G*this.G)+1.25,s.th=Math.asin(this.G/this.R)),this.list.push(s),this.seq++,this.next=s.z1-(340+TPR_RNG.r()*200)}for(;this.list.length&&this.list[0].z1>z+40;)this.free(this.list.shift())},
at(z){for(const s of this.list)if(z<=s.z0&&z>=s.z1)return s;return null},
river(z){const s=this.at(z);return s&&s.type==="river"?s:null},
block(x,z){for(const s of this.list)if(s.type==="rope"?z<=s.z0+4&&z>=s.z1-4:Math.abs(x)<10.8&&z<=s.z0+2.5&&z>=s.z1-2.5)return!0;return!1},
blockSpawn(z){if(this.noObs)return!0;for(const s of this.list)if(s.type==="rope"?z<=s.z0+14&&z>=s.z1-12:z<=s.z0+6&&z>=s.z0-18||z<=s.z1+14&&z>=s.z1-6)return!0;return!1},
noFood(z){for(const s of this.list)if(s.type==="rope"&&z<=s.z0+2&&z>=s.z1-2)return!0;return!1},
ot(t,z){return t==="overhead"&&this.river(z)?"ground":t},
ropeY(s,z){const d=z-s.zm;return s.Ay-Math.sqrt(Math.max(0,this.R*this.R-d*d))-1.25},
arcs(food,z){for(const s of this.list)s.type!=="rope"||s.food||s.z0<z-110||(s.food=1,food.spawnArc&&food.spawnArc(s))},
split:null,cam(s){const S=this.split;return S?s==="left"?S.L:S.R:null},sx(s,x){return this.split?s==="left"?x*.5:.5+x*.5:x},piste(q,on){if(!q||q.userData.sp===on)return;q.userData.sp=on;const o=this._o||(this._o=new rt);let i=0;for(let h=0;h<30;h++)for(let d=0;d<7;d++){const f=-6+d*2;o.position.set(f,0,-29+h*2),o.rotation.set(0,Math.PI*.5,0),o.scale.setScalar(on&&f<0?0:1),o.updateMatrix(),q.setMatrixAt(i++,o.matrix)}q.instanceMatrix.needsUpdate=!0},pp(ps,x,y,z,vx,vy,vz,g,l,b){const p=ps.obtainParticle();p&&(p.mesh.geometry=b?ps.sphereGeo:ps.smallSphereGeo,p.mesh.material=ps.snowMaterial,p.mesh.position.set(x,y,z),p.velocity.set(vx,vy,vz),p.gravity=g,p.life=l,p.maxLife=l,p.hasRotation=!1,p.active=!0,p.mesh.visible=!0,p.mesh.scale.set(1,1,1))},
splash(ps,q,k){const n=(ps.isMobile?8:12)*k|0;for(let i=0;i<n;i++){const a=Math.random()*6.283,v=1.2+Math.random()*2.6;this.pp(ps,q.x+Math.cos(a)*.3,-.28,q.z+Math.sin(a)*.3,Math.cos(a)*v,3+Math.random()*3.5,Math.sin(a)*v,-14,.55,i%3===0)}},
wake(ps,q){for(const s of[-1,1])this.pp(ps,q.x+s*.3,-.3,q.z+.5,s*(.5+Math.random()*.5),.3+Math.random()*.4,1.5,-3,.3,!1)},
bubble(ps,q){this.pp(ps,q.x+(Math.random()-.5)*.4,-.75,q.z+.3,0,1.3,.6,1.2,.35,!1)},
cv(n){const c=document.createElement("canvas");return c.width=c.height=n,c},
mkTex(){const T={};let c=this.cv(256),g=c.getContext("2d");g.fillStyle="#d6ecf2",g.fillRect(0,0,256,256);for(let i=0;i<240;i++){const x=Math.random()*256,y=Math.random()*256,w=5+Math.random()*24,h=1+Math.random()*2.4;g.strokeStyle=Math.random()<.55?"rgba(255,255,255,.8)":"rgba(60,120,150,.42)",g.lineWidth=1+Math.random()*1.5;for(const ox of[-256,0,256])for(const oy of[-256,0,256])g.beginPath(),g.ellipse(x+ox,y+oy,w,h,0,Math.PI*1.08,Math.PI*1.92),g.stroke()}T.rip=new u_(c);
c=this.cv(128),g=c.getContext("2d"),g.fillStyle="#000",g.fillRect(0,0,128,128);for(let i=0;i<60;i++)g.fillStyle="rgba(255,255,255,"+(.35+Math.random()*.65)+")",g.fillRect(Math.random()*128,Math.random()*128,1+Math.random()*3,1);T.spk=new u_(c);
c=this.cv(256),g=c.getContext("2d");for(let y=0;y<256;){const h=3+Math.random()*10|0,v=140+Math.random()*90|0;g.fillStyle="rgb("+v+","+(v*.95|0)+","+(v*.9|0)+")",g.fillRect(0,y,256,h),y+=h}for(let i=0;i<90;i++)g.fillStyle="rgba(30,22,18,"+(.12+Math.random()*.2)+")",g.fillRect(Math.random()*256,Math.random()*256,1+Math.random()*2,8+Math.random()*40);T.rock=new u_(c);
for(const k in T){const t=T[k];t.colorSpace=yt,t.wrapS=t.wrapT=1e3,t.anisotropy=4}T.rip2=T.rip.clone(),T.rip2.needsUpdate=!0,T.rock2=T.rock.clone(),T.rock2.needsUpdate=!0,T.rip.repeat.set(2,17),T.rip2.repeat.set(36,1.6),T.spk.repeat.set(3,24),T.rock.repeat.set(12,1),T.rock2.repeat.set(18,1.5);return T},
mkMat(){const T=this.T=this.mkTex();this.M={water:new nn({color:4633558,map:T.rip,transparent:!0,opacity:.88,emissive:734020}),spark:new Et({map:T.spk,transparent:!0,opacity:.4,blending:2,depthWrite:!1}),foam:new Et({color:16777215,transparent:!0,opacity:.55,depthWrite:!1}),bed:new nn({color:2047301}),bank:new nn({color:8019016,map:T.rock}),buoyA:new nn({color:3135231,emissive:873830}),buoyB:new nn({color:16762955,emissive:6703629}),line:new nn({color:15922936}),reed:new nn({color:7313978}),pad:new nn({color:5216826}),ice:new nn({color:15136511,emissive:2111560}),wall:new nn({color:10122838,map:T.rock2}),lip:new nn({color:5212725}),floor:new nn({color:2851225,map:T.rip2,emissive:666163}),mist:new Et({color:16777215,transparent:!0,opacity:.2,depthWrite:!1}),stone:new nn({color:9211786,flatShading:!0}),wood:new nn({color:5913894}),rope:new nn({color:10517062})};const M=this.M,F=(k,h,e)=>{const f=M[k].clone();f.color.setHex(h),e!=null&&f.emissive.setHex(e),M[k].userData.F=f};M.water.color.setHex(5027558),M.bed.color.setHex(2377308),M.bank.color.setHex(11847896),M.wall.color.setHex(11188681),M.lip.color.setHex(16054783),M.stone.color.setHex(10135216),F("water",4173468,668456),F("bed",2244652),F("bank",8019016),F("wall",10122838),F("lip",5212725),F("floor",3116924),F("stone",8223340)},
mkRiver(){const L=this.LR,H=L/2,W=18.4,M=this.M,G=new tt,R=Math.random,add=(g,m,x=0,y=0,z=0)=>{const o=new pe(g,m);o.position.set(x,y,z),G.add(o);const f=m.userData.F;if(f){const q=new pe(g,f);q.position.set(x,y,z),q.layers.set(1),o.layers.set(2),G.add(q),TW.push([o,q])}return o},TW=G.userData.tw=[];G.visible=!1,G.name="TprRiver";
let g=new Hn(W+1.2,L);g.rotateX(-Math.PI/2),add(g,M.bed,0,-1.72,0);g=new Hn(L,1.8),g.rotateY(Math.PI/2),add(g,M.bank,-9.2,-.86,0);g=new Hn(L,1.8),g.rotateY(-Math.PI/2),add(g,M.bank,9.2,-.86,0);g=new Hn(W,1.8),add(g,M.bank,0,-.86,-H);g=new Hn(W,1.8),g.rotateY(Math.PI),add(g,M.bank,0,-.86,H);
g=new Hn(W,L),g.rotateX(-Math.PI/2),add(g,M.water,0,-.32,0).renderOrder=1,add(g,M.spark,0,-.305,0).renderOrder=2;g=new Hn(.9,L),g.rotateX(-Math.PI/2);for(const s of[-1,1])add(g,M.foam,s*8.8,-.3,0).renderOrder=2;g=new Hn(W,1.8),g.rotateX(-Math.PI/2),add(g,M.foam,0,-.3,H-.9).renderOrder=2;g=new Hn(W,1.2),g.rotateX(-Math.PI/2),add(g,M.foam,0,-.3,-H+.6).renderOrder=2;
const B=new tt;G.add(B);const xs=[-5.65,-3.95,-2.25,-.55,.55,2.25,3.95,5.65],n=Math.floor((L-4)/1.6),sg=new ft(.11,8,6),m4=new Re;for(let h=0;h<2;h++){const im=new bo(sg,h?M.buoyB:M.buoyA,4*n);let k=0;for(let j=0;j<4;j++)for(let q=0;q<n;q++)m4.makeTranslation(xs[h*4+j],-.28,-H+2+q*1.6),im.setMatrixAt(k++,m4);im.instanceMatrix.needsUpdate=!0,im.layers.set(h+1),B.add(im)}for(let h=0;h<2;h++){const q=new pe(io(xs.slice(h*4,h*4+4).map(x=>new bt(.035,.035,L-4).translate(x,-.3,0))),M.line);q.layers.set(h+1),B.add(q)}
const deco=(geo,mat,cnt,f)=>{const im=new bo(geo,mat,cnt),o=new rt;for(let i=0;i<cnt;i++)f(o,i),o.updateMatrix(),im.setMatrixAt(i,o.matrix);return im.instanceMatrix.needsUpdate=!0,G.add(im),im};
G.userData.forest=[deco(new Vn(.05,1.2,4).translate(0,.6,0),M.reed,240,(o,i)=>{o.position.set((i%2?1:-1)*(9.35+R()*1.6),-.25,-H+R()*L),o.rotation.set((R()-.5)*.4,R()*6,(R()-.5)*.4),o.scale.setScalar(.7+R()*.7)}),deco(new mr(.45,9).rotateX(-Math.PI/2),M.pad,46,(o,i)=>{o.position.set((i%2?1:-1)*(6.9+R()*1.3),-.295,-H+3+R()*(L-6)),o.rotation.set(0,R()*6,0),o.scale.setScalar(.7+R()*.6)})];
G.userData.alpine=[deco(new To(.55,0),M.ice,110,(o,i)=>{o.position.set((i%2?1:-1)*(9.4+R()*1.6),-.15,-H+R()*L),o.rotation.set(R()*3,R()*3,R()*3),o.scale.set(.8+R()*.9,.5+R()*.5,.8+R()*.9)}),deco(new mr(.7,6).rotateX(-Math.PI/2),M.ice,40,(o,i)=>{o.position.set((i%2?1:-1)*(6.9+R()*1.3),-.295,-H+3+R()*(L-6)),o.rotation.set(0,R()*6,0),o.scale.setScalar(.6+R()*.7)})];
for(const o of G.userData.forest)o.layers.set(1);for(const o of G.userData.alpine)o.layers.set(2);for(const[o,q]of TW)q.rotation.copy(o.rotation),q.renderOrder=o.renderOrder;return this.env.scene.add(G),{G,B,type:"river",s:null}},
mkCanyon(){const g=this.G,D=34,Wd=440,M=this.M,G=new tt,R=Math.random,add=(g,m,x=0,y=0,z=0)=>{const o=new pe(g,m);o.position.set(x,y,z),G.add(o);const f=m.userData.F;if(f){const q=new pe(g,f);q.position.set(x,y,z),q.layers.set(1),o.layers.set(2),G.add(q),TW.push([o,q])}return o},TW=G.userData.tw=[];G.visible=!1,G.name="TprCanyon";
let q=new Hn(Wd,D);q.translate(0,-D/2,0),add(q,M.wall,0,0,-g),add(q,M.wall,0,0,g).rotation.y=Math.PI;q=new Hn(Wd,2*g+.5),q.rotateX(-Math.PI/2),add(q,M.floor,0,-D+1.5,0);for(const y of[-6,-13,-21])add(q,M.mist,0,y,0).renderOrder=3;
q=new bt(Wd,.36,1);for(const s of[-1,1])add(q,M.lip,0,-.16,s*(g-.45));
const im=new bo(new To(1,0),M.stone,90),o=new rt;for(let i=0;i<90;i++){const s=i%2?1:-1;i<36?(o.position.set((7.6+R()*50)*(R()<.5?-1:1),-.2,s*(g+.6+R()*2.5)),o.scale.set(.6+R()*1.4,.4+R()*.8,.6+R()*1.2)):i<70?(o.position.set((R()-.5)*160,-2-R()*28,s*(g-.3)),o.scale.set(.8+R()*2,.5+R()*1.2,.6+R()*.8)):(o.position.set((R()-.5)*120,-D+1.5,(R()-.5)*1.6*g),o.scale.set(1+R()*2.5,.6+R()*1.2,1+R()*2)),o.rotation.set(R()*3,R()*3,R()*3),o.updateMatrix(),im.setMatrixAt(i,o.matrix)}im.instanceMatrix.needsUpdate=!0,G.add(im);
const Ay=Math.sqrt(this.R*this.R-g*g)+1.25,ph=Ay+.6+D;q=new jn(.4,.5,ph,8),q.translate(0,ph/2-D,0);for(const s of[-1,1])add(q,M.wood,s*10.6,0,0);q=new jn(.34,.34,22.6,8),q.rotateZ(Math.PI/2),add(q,M.wood,0,Ay+.3,0);q=new jn(.16,.16,5,6);for(const s of[-1,1])add(q,M.wood,s*9,Ay-1.2,0).rotation.z=s*.8;
const rg=new jn(.06,.06,1,6);rg.translate(0,-.5,0);const kg=new ft(.16,8,6),ropes=[];for(const x0 of[-3.1,3.1])ropes.push({m:add(rg,M.rope),k:add(kg,M.rope),x0,x:x0,phi:0,w:0,grab:!1,used:!1});for(const q of ropes)q.m.layers.set(q.x0<0?1:2),q.k.layers.set(q.x0<0?1:2);
{const q=new bo(im.geometry,M.stone.userData.F,90);q.instanceMatrix.array.set(im.instanceMatrix.array),q.instanceMatrix.needsUpdate=!0,q.layers.set(1),im.layers.set(2),G.add(q),TW.push([im,q])}for(const[o,q]of TW)q.rotation.copy(o.rotation),q.renderOrder=o.renderOrder;return this.env.scene.add(G),{G,ropes,type:"rope",s:null,Ay}},
setRope(p,Ay){const R=this.R;p.m.position.set(p.x,Ay,0),p.m.rotation.set(-p.phi,0,0),p.m.scale.set(1,R,1),p.k.position.set(p.x,Ay-R*Math.cos(p.phi),R*Math.sin(p.phi))},
tint(){const mp=this.env&&this.env.map,f=mp==="forest",sp=mp==="split";for(const r of[...this.rr,...this.cr]){for(const[o,q]of r.G.userData.tw||[])o.visible=!f,q.visible=f||sp;if(r.G.userData.forest){for(const o of r.G.userData.forest)o.visible=f||sp;for(const o of r.G.userData.alpine)o.visible=!f}}},
take(s){const P0=s.type==="rope"?this.cr:this.rr;let r=P0.find(x=>!x.s);r||(r=s.type==="rope"?this.mkCanyon():this.mkRiver(),P0.push(r)),r.s=s,s.rig=r,r.G.visible=!0,r.G.position.z=s.type==="rope"?s.zm:(s.z0+s.z1)/2,this.tint();if(r.ropes)for(const p of r.ropes)p.grab=!1,p.used=!1,p.w=0,p.x=p.x0,p.phi=s.th*.93},
free(s){s.rig&&(s.rig.s=null,s.rig.G.visible=!1,s.rig=null)},
anim(s,dt){const r=s.rig;if(s.type==="river")r.B.position.y=Math.sin(this.t*2.2)*.035;else for(const p of r.ropes)p.grab||(p.used?(p.w+=(-9.8/this.R*Math.sin(p.phi)-.5*p.w)*dt,p.phi+=p.w*dt):p.phi=s.th*.93+Math.sin(this.t*1.6+p.x0)*.04),this.setRope(p,r.Ay)},
update(z,dt,env){if(this.z=z,!this.ready){this.ready=!0,this.env=env,this.mkMat(),this.rr.push(this.mkRiver()),this.cr.push(this.mkCanyon())}this.t+=dt;const T=this.T;T.rip.offset.y+=dt*.35,T.spk.offset.y+=dt*.6,T.spk.offset.x=Math.sin(this.t*.3)*.05,T.rip2.offset.x+=dt*.12,this.plan(z);const cz=z+10.5;let act=null;for(const s of this.list)!s.rig&&s.z0>z-600&&this.take(s),s.rig&&this.anim(s,dt),act||s.z1<cz+1&&(act=s),!s.ann&&z>s.z0&&z-s.z0<95&&(s.ann=1,this.onAnnounce&&this.onAnnounce(s.type));this.setClip(act);if(this.warm<40){this.warm++;const r=this.cr[0];r.s||(r.G.visible=this.warm<40,r.G.position.z=z-400)}}};
const TPR_ALPINE=[],`,
  },
  {
    id: 'sections-clipping-on',
    why: `Ground is cut away where the river / canyon is.`,
    find: `stencil:!1}),this.renderer.setSize(window.innerWidth,window.innerHeight);`,
    replace: `stencil:!1}),this.renderer.localClippingEnabled=!0,this.renderer.setSize(window.innerWidth,window.innerHeight);`,
  },
  {
    id: 'sections-clip-ground',
    why: `Snow ground and fallback track can be cut.`,
    find: `this.fallbackLaneMat=new Rt({color:14741500,roughness:.5,metalness:.05})}`,
    replace: `this.fallbackLaneMat=new Rt({color:14741500,roughness:.5,metalness:.05}),TPRS.clipify(this.snowGroundMat),TPRS.clipify(this.iceGroundMat),TPRS.clipify(this.fallbackTrackMat),this.baseSnowPlane.layers.set(2),this.forestGroundMat=TPRS.clipify(new Rt({color:5209909,roughness:.92,metalness:0})),this.forestGround=new pe(this.baseSnowPlane.geometry,this.forestGroundMat),this.forestGround.position.set(0,-.05,0),this.forestGround.layers.set(1),this.forestGround.visible=!1,this.scene.add(this.forestGround)}`,
  },
  {
    id: 'sections-clip-piste',
    why: `Piste tiles can be cut.`,
    find: `a=this.propBaker.materials.matte,o=new bo(r,a,210)`,
    replace: `a=TPRS.clipify(this.propBaker.materials.matte),o=new bo(r,a,210)`,
  },
  {
    id: 'sections-clip-lanes',
    why: `Lane lines can be cut.`,
    find: `polygonOffsetUnits:-1}),i=Math.floor(e/5)`,
    replace: `polygonOffsetUnits:-1}),_tc=TPRS.clipify(n),i=Math.floor(e/5)`,
  },
  {
    id: 'sections-clip-forest-path',
    why: `Forest path can be cut.`,
    find: `pathM:new nn({map:t})}`,
    replace: `pathM:TPRS.clipify(new nn({map:t}))}`,
  },
  {
    id: 'sections-env-update',
    why: `Drive the set pieces from the environment update.`,
    find: `update(e,t=0){if(this.elapsed+=t,`,
    replace: `update(e,t=0){TPRS.update(e,t,this);if(this.elapsed+=t,`,
  },
  {
    id: 'sections-env-reset',
    why: `New run = new set-piece plan.`,
    find: `}reset(){this.elapsed=0,this.biomeManager.reset();`,
    replace: `}reset(){TPRS.reset(),this.elapsed=0,this.biomeManager.reset();`,
  },
  {
    id: 'sections-no-props-in-gap',
    why: `No trees or lamps inside the river or canyon.`,
    find: `=>{const A=n[_];if(!A)return!1;`,
    replace: `=>{if(TPRS.block(m,e.position.z+b)||this.map==="split"&&(/^(forest|jungle)_/.test(_)?m>.6:!/^prop_/.test(_)&&m<-.6))return!1;const A=n[_];if(!A)return!1;`,
  },
  {
    id: 'sections-no-gate-in-gap',
    why: `No world gate floating in the canyon.`,
    find: `e.userData.portalGate.position.set(0,0,0)):`,
    replace: `e.userData.portalGate.position.set(0,0,0),TPRS.block(0,e.position.z)&&(e.userData.portalGate.visible=!1),e.userData.portalGate.traverse(q=>q.layers.set(2)),this.map==="split"&&(e.userData.portalGate.visible=!1)):`,
  },
  {
    id: 'sections-spawn-gaps',
    why: `No obstacles on the rope swing or at river entry / exit.`,
    find: `spawnPairedPattern(e){const t=this.difficultyManager.getDifficultyTier()`,
    replace: `spawnPairedPattern(e){if(TPRS.blockSpawn(e-this.spawnDistanceAhead))return;const t=this.difficultyManager.getDifficultyTier()`,
  },
  {
    id: 'sections-river-types-left',
    why: `In the river, arches become floating logs (jump or dive).`,
    find: `this.getObstacleFromPool(n.left.type)`,
    replace: `this.getObstacleFromPool(TPRS.ot(n.left.type,i))`,
  },
  {
    id: 'sections-river-types-right',
    why: `Same for the right penguin.`,
    find: `this.getObstacleFromPool(n.right.type)`,
    replace: `this.getObstacleFromPool(TPRS.ot(n.right.type,i))`,
  },
  {
    id: 'sections-food-arc',
    why: `Food arc along the rope swing.`,
    find: `update(e,t){this.food.update(e,t),`,
    replace: `update(e,t){TPRS.arcs(this.food,t),this.food.update(e,t),`,
  },
  {
    id: 'sections-food-arc-method',
    why: `Food arc along the rope swing.`,
    find: `chime(gold){`,
    replace: `spawnArc(s){for(const side of["left","right"]){const pl=side==="left"?this.left:this.right,kind=this.pick();let i=0;for(let z=s.z0-1.4;z>s.z1+1;z-=1.9,i++)this.items.push({id:this.nid=(this.nid|0)+1,side,x:pl.getLaneX(0),z,y:TPRS.ropeY(s,z)+.6,k:i===4?FOOD_GOLD:kind,ph:Math.random()*6.28,taken:0})}}
chime(gold){`,
  },
  {
    id: 'sections-food-trail',
    why: `Food floats on the river; none over the canyon.`,
    find: `this.items.push({side,x:pl.getLaneX(lane),z:z-9-i*2.3,k,ph:Math.random()*6.28,taken:0})`,
    replace: `{const zz=z-9-i*2.3;TPRS.noFood(zz)||this.items.push({id:this.nid=(this.nid|0)+1,side,x:pl.getLaneX(lane),z:zz,y:TPRS.river(zz)?.3:.78,k,ph:Math.random()*6.28,taken:0})}`,
  },
  {
    id: 'sections-food-height',
    why: `Food drawn at its own height.`,
    find: `let y=.78+Math.sin`,
    replace: `let y=(it.y??.78)+Math.sin`,
  },
  {
    id: 'sections-food-pickup',
    why: `Food picked up at its own height.`,
    find: `b.max.y>.3&&b.min.y<1.2`,
    replace: `b.max.y>(it.y??.78)-.48&&b.min.y<(it.y??.78)+.42`,
  },
  {
    id: 'sections-river-obstacle-spawn',
    why: `Pick the river look when spawned in water.`,
    find: `spawn(e,t,n,i){this.lane=n,this.side=i,this.group.position.set(e,0,t),`,
    replace: `spawn(e,t,n,i){this.lane=n,this.side=i;const W=!!TPRS.river(t),V=this.vA?(this.vA.visible=i==="left",this.vB.visible=i!=="left",i==="left"?this.vA:this.vB):this.group;this.group.position.set(e,W&&this.type==="ground"?-.3:0,t),this.type==="lane"&&V.children.forEach(c=>{c.visible=!!c.userData.alt===W}),this.group.traverse(c=>c.layers.set(i==="left"?1:2)),`,
  },
  {
    id: 'sections-player-move',
    why: `Player: swim (dive in, dolphin jump, dive under, hop out) and rope swing (pendulum arc over the canyon).`,
    find: `,this.isJumping&&(this.penguin.position.y+=this.jumpVelocity*e,this.jumpVelocity+=this.gravity*e,this.penguin.position.y<=0&&(this.penguin.position.y=0,this.isJumping=!1,this.jumpVelocity=0,this.audioManager.playLand(),this.particleSystem.emitLandingPuff(this.penguin.position),this.isSliding||this.penguin.setAnimation("run"))),this.isSliding&&(this.slideTimer-=e,this.slideTrailTimer+=e,this.slideTrailTimer>=this.slideTrailInterval&&(this.slideTrailTimer=0,this.particleSystem.emitSlideTrail(this.penguin.position)),this.slideTimer<=0&&(this.isSliding=!1,this.isJumping||this.penguin.setAnimation("run"))),this.penguin.updateAnimation(e,t)}}class wx{`,
    replace: `;this.tprMove(e,t)}tprMove(e,t){const P0=this.penguin,pz=P0.position.z,S=TPRS.at(pz),rope=S&&S.type==="rope"?S:null,riv=S&&S.type==="river"?S:null,side=this.side==="left"?0:1;
if(rope){if(this.rope!==rope){this.rope=rope,this.isJumping=!1,this.jumpVelocity=0,this.isSliding=!1,this.slideTimer=0,P0.swimY=0,P0.ropeMode=!0,P0.setAnimation("jump"),side||this.audioManager.playWhoosh&&this.audioManager.playWhoosh()}const y=TPRS.ropeY(rope,pz),R=rope.rig&&rope.rig.ropes[side];P0.position.y=y,P0.ropeTilt=(pz-rope.zm)/rope.g,R&&(R.grab=!0,R.used=!0,R.x=P0.position.x,R.phi=Math.atan2(pz-rope.zm,rope.Ay-(y+1.25)));P0.updateAnimation(e,t);return}
if(this.rope){const R=this.rope.rig&&this.rope.rig.ropes[side];R&&(R.grab=!1,R.w=0),this.rope=null,P0.ropeMode=!1,P0.position.y=0,this.audioManager.playLand(),this.particleSystem.emitLandingPuff(P0.position),P0.setAnimation("run")}
const G=riv&&pz>riv.z1+Math.max(3,t*.16)?-.55:0;
if(G!==(P0.swimY||0))P0.swimY=G,G<0?this.isJumping||(this.isJumping=!0,this.jumpVelocity=2.6):P0.position.y<0&&(this.isJumping=!0,this.jumpVelocity=7.4,this.isSliding=!1,this.slideTimer=0,P0.setAnimation("jump"),TPRS.splash(this.particleSystem,P0.position,.8),side||this.audioManager.playSplash&&this.audioManager.playSplash(.6));
this.isJumping&&(P0.position.y+=this.jumpVelocity*e,this.jumpVelocity+=this.gravity*e,this.jumpVelocity<=0&&P0.position.y<=G&&(P0.position.y=G,this.isJumping=!1,this.jumpVelocity=0,G<0?(TPRS.splash(this.particleSystem,P0.position,1.3),this.audioManager.playSplash?this.audioManager.playSplash(side?.7:1):this.audioManager.playLand()):(this.audioManager.playLand(),this.particleSystem.emitLandingPuff(P0.position)),this.isSliding||P0.setAnimation("run")));
this.isJumping||G<0&&(P0.position.y=G);
this.isSliding&&(this.slideTimer-=e,this.slideTrailTimer+=e,this.slideTrailTimer>=this.slideTrailInterval&&(this.slideTrailTimer=0,G<0?TPRS.bubble(this.particleSystem,P0.position):this.particleSystem.emitSlideTrail(P0.position)),this.slideTimer<=0&&(this.isSliding=!1,this.isJumping||P0.setAnimation("run")));
G<0&&!this.isJumping&&!this.isSliding&&(this.wakeT=(this.wakeT||0)+e)>.08&&(this.wakeT=0,TPRS.wake(this.particleSystem,P0.position));
P0.updateAnimation(e,t)}}class wx{`,
  },
  {
    id: 'sections-player-no-jump-on-rope',
    why: `No jump while on the rope.`,
    find: `jump(){this.penguin.isCrashed||this.isJumping||(`,
    replace: `jump(){this.penguin.isCrashed||this.penguin.ropeMode||this.isJumping||(`,
  },
  {
    id: 'sections-player-no-slide-on-rope',
    why: `No slide while on the rope.`,
    find: `slide(){this.penguin.isCrashed||(`,
    replace: `slide(){this.penguin.isCrashed||this.penguin.ropeMode||(`,
  },
  {
    id: 'sections-player-reset',
    why: `Fresh run drops the rope.`,
    find: `reset(e=0){this.currentLane=0,`,
    replace: `reset(e=0){this.rope=null,this.currentLane=0,`,
  },
  {
    id: 'sections-penguin-pose',
    why: `Swim / dive / hanging poses; hitbox stays fair in water.`,
    find: `break}}this.updateHitbox()}updateHitbox(){const e=this.group.position;let t=1.1,n=.75,i=.75,r=e.y+.55;this.animationState==="slide"?(t=.45,r=e.y+.22,i=1.1):this.animationState==="jump"&&(t=.9,r=e.y+.55),`,
    replace: `break}}this.tprPose(n),this.updateHitbox()}tprPose(n){this.shadowMesh&&(this.shadowMesh.visible=!this.ropeMode&&!this.swimY);const R=this.rigRoot,lw=this.leftWing,rw=this.rightWing,lf=this.leftFoot,rf=this.rightFoot;if(!R||this.animationState==="hit")return;if(this.ropeMode){const k=this.ropeTilt||0;R.rotation.set(-.2+k*.3,0,Math.sin(n*5)*.05),R.position.y=.5,lw&&rw&&(lw.rotation.set(0,0,2.7),rw.rotation.set(0,0,-2.7)),lf&&rf&&(lf.rotation.x=.5+Math.sin(n*9)*.35,rf.rotation.x=.5-Math.sin(n*9)*.35);return}if(this.swimY&&this.animationState!=="jump"){const d=this.animationState==="slide",s=Math.sin(n*(d?10:7.5));R.rotation.set(d?1.45:.95,0,s*.08),R.position.y=(d?-.3:.42)+Math.sin(n*4.2)*.04,lw&&rw&&(lw.rotation.set(Math.cos(n*7.5)*.5,0,1+s*.75),rw.rotation.set(-Math.cos(n*7.5)*.5,0,-1-s*.75)),lf&&rf&&(lf.rotation.x=1.2+s*.3,rf.rotation.x=1.2-s*.3)}}updateHitbox(){const e=this.group.position,ey=e.y-(this.swimY||0)-(this.swimY&&this.animationState==="slide"?.6:0);let t=1.1,n=.75,i=.75,r=ey+.55;this.animationState==="slide"?(t=.45,r=ey+.22,i=1.1):this.animationState==="jump"&&(t=.9,r=ey+.55),`,
  },
  {
    id: 'sections-sounds',
    why: `Splash and rope whoosh sounds.`,
    find: `playLand(){`,
    replace: `tprNoise(){if(!this._nb){const c=this.ctx,b=c.createBuffer(1,c.sampleRate*.9|0,c.sampleRate),d=b.getChannelData(0);for(let i=0;i<d.length;i++)d[i]=Math.random()*2-1;this._nb=b}return this._nb}playSplash(k=1){if(this.isMuted||(this.initContext(),!this.ctx))return;const c=this.ctx,n=c.currentTime,s=c.createBufferSource(),f=c.createBiquadFilter(),g=c.createGain();s.buffer=this.tprNoise(),f.type="lowpass",f.frequency.setValueAtTime(2600,n),f.frequency.exponentialRampToValueAtTime(360,n+.38),g.gain.setValueAtTime(1e-4,n),g.gain.exponentialRampToValueAtTime(.3*k,n+.012),g.gain.exponentialRampToValueAtTime(1e-4,n+.45),s.connect(f),f.connect(g),g.connect(c.destination),s.start(n),s.stop(n+.5);const o=c.createOscillator(),h=c.createGain();o.type="sine",o.frequency.setValueAtTime(560,n+.02),o.frequency.exponentialRampToValueAtTime(170,n+.17),h.gain.setValueAtTime(1e-4,n),h.gain.exponentialRampToValueAtTime(.1*k,n+.03),h.gain.exponentialRampToValueAtTime(1e-4,n+.2),o.connect(h),h.connect(c.destination),o.start(n),o.stop(n+.22)}playWhoosh(){if(this.isMuted||(this.initContext(),!this.ctx))return;const c=this.ctx,n=c.currentTime,s=c.createBufferSource(),f=c.createBiquadFilter(),g=c.createGain();s.buffer=this.tprNoise(),f.type="bandpass",f.Q.value=1.6,f.frequency.setValueAtTime(320,n),f.frequency.exponentialRampToValueAtTime(1700,n+.45),f.frequency.exponentialRampToValueAtTime(420,n+.88),g.gain.setValueAtTime(1e-4,n),g.gain.exponentialRampToValueAtTime(.32,n+.25),g.gain.exponentialRampToValueAtTime(1e-4,n+.88),s.connect(f),f.connect(g),g.connect(c.destination),s.start(n),s.stop(n+.9)}playLand(){`,
  },
  {
    id: 'sections-announce',
    why: `Tell Flutter a set piece is coming (banner).`,
    find: `this.postToBridge("biomeChange",{biome:e}))}}setState(e){`,
    replace: `this.postToBridge("biomeChange",{biome:e}))},TPRS.onAnnounce=e=>{this.state===je.PLAYING&&this.postToBridge("section",{kind:e})}}setState(e){`,
  },
  {
    id: 'sections-camera-follows-swing',
    why: 'On the rope swing the camera rises and tilts down into the canyon so the penguins stay in view over the cliff edge.',
    find: `const i=(t.position.z+n.position.z)*.5,r=Math.max(0,(t.position.y+n.position.y)*.5);if(this._desiredPos.set(0,this.targetOffset.y+r*.4,i+this.targetOffset.z),this._desiredLook.set(0,this.lookAtOffset.y+r*.2-(this.menuLift||0),i+this.lookAtOffset.z)`,
    replace: `const i=(t.position.z+n.position.z)*.5,dy=(t.position.y+n.position.y)*.5,r=Math.max(0,dy),d=t.ropeMode||n.ropeMode?Math.min(0,dy):0;if(this._desiredPos.set(0,this.targetOffset.y+r*.4-d*.6,i+this.targetOffset.z),this._desiredLook.set(0,this.lookAtOffset.y+r*.2+d*2.6-(this.menuLift||0),i+this.lookAtOffset.z)`,
  },
  {
    id: 'split-render',
    why: `SPLIT map: the normal single camera view (everything normal size), but the left half of the screen is drawn with the jungle world (sky, light, hills, plants) and the right half with the snow world. Two passes of the same view (setViewOffset) with layers.`,
    find: `this.renderer.render(this.scene,this.camera)}}function Fl(){`,
    replace: `this.tprRender()}tprRender(){const r=this.renderer,c=this.camera,E=this.environmentManager,sf=this.particleSystem&&this.particleSystem.snowfield;c.layers.enableAll(),sf&&(sf.visible=this.mapId!=="forest",sf.layers.set(this.mapId==="split"?2:0));if(this.mapId!=="split"){TPRS.split=null,E.hills&&(E.hills.visible=!1),r.render(this.scene,c);return}this.camL||(this.camL=c.clone(),this.camR=c.clone(),this.camL.layers.set(0),this.camL.layers.enable(1),this.camR.layers.set(0),this.camR.layers.enable(2));const L=this.camL,R=this.camR,v=this._sv||(this._sv=new Le);r.getSize(v);const w=Math.floor(v.x/2),h=v.y;for(const[q,ox]of[[L,0],[R,w]])q.position.copy(c.position),q.quaternion.copy(c.quaternion),q.fov=c.fov,q.aspect=c.aspect,q.near=c.near,q.far=c.far,q.setViewOffset(v.x,h,ox,0,ox?v.x-w:w,h),q.updateMatrixWorld();this.leftPenguin.group.traverse(o=>o.layers.set(1)),this.rightPenguin.group.traverse(o=>o.layers.set(2)),TPRS.split=null;const PP=this.particleSystem&&this.particleSystem.pool;if(PP)for(const p of PP)p.active&&p.mesh.layers.set(p.mesh.position.x<0?1:2);const B=E.biomeManager,z=this.leftPenguin.position.z,fc=B.applyPalette(B.sampleWith(z,TPR_FOREST)).colors;E.forestGroundMat&&E.forestGroundMat.color.copy(fc.groundSnow),E.tprHills(fc);r.setScissorTest(!0),r.setViewport(0,0,w,h),r.setScissor(0,0,w,h),r.render(this.scene,L),B.applyPalette(B.sampleWith(z,TPR_ALPINE)),r.setViewport(w,0,v.x-w,h),r.setScissor(w,0,v.x-w,h),r.render(this.scene,R),r.setScissorTest(!1),r.setViewport(0,0,v.x,v.y)}}function Fl(){`,
  },
  {
    id: 'split-pools',
    why: `More alpine props so the split worlds stay dense.`,
    find: `Sx={alpine_spruce:18,alpine_larch:12,alpine_rock_outcrop:10,alpine_boulder_cluster:10,alpine_waterfall:2,alpine_piste_marker:14,`,
    replace: `Sx={alpine_spruce:26,alpine_larch:12,alpine_rock_outcrop:14,alpine_boulder_cluster:14,alpine_waterfall:2,alpine_piste_marker:20,`,
  },
  {
    id: 'split-prop-layers',
    why: `Forest props belong to the forest world, alpine props to the snow world, lamps to both.`,
    find: `c.matrixAutoUpdate=!1,c.updateMatrix(),t.add(c)`,
    replace: `c.matrixAutoUpdate=!1,c.updateMatrix(),c.layers.set(/^(forest|jungle)_/.test(r)?1:r==="prop_lantern"||r==="prop_tree_m"?0:2),t.add(c)`,
  },
  {
    id: 'split-piste-layer',
    why: `Snow piste belongs to the snow world.`,
    find: `o.name="GroomedPisteTrack",`,
    replace: `o.name="GroomedPisteTrack",o.layers.set(2),`,
  },
  {
    id: 'split-lane-lines',
    why: `Lane lines split per side so each half only shows its own lanes.`,
    find: `if(c.length>0){const l=io(c),h=new pe(l,n);t.add(h)}return t}`,
    replace: `if(c.length>0)for(const s of[-1,1]){const q=c.filter(g=>(g.boundingBox||g.computeBoundingBox(),s<0?g.boundingBox.max.x<0:g.boundingBox.min.x>0));if(q.length){const h=new pe(io(q),n);h.layers.set(s<0?1:2),t.add(h)}}return t}`,
  },
  {
    id: 'split-forest-ground',
    why: `Green forest ground under the forest half.`,
    find: `this.baseSnowPlane&&(this.baseSnowPlane.position.z=e);`,
    replace: `this.baseSnowPlane&&(this.baseSnowPlane.position.z=e),this.forestGround&&(this.forestGround.position.z=e,this.forestGround.visible=this.map==="split");`,
  },
  {
    id: 'split-obstacle-variants',
    why: `In SPLIT each obstacle carries a forest look and a snow look; the side it spawns on picks one.`,
    find: `buildMesh(){/*tpr-obstacles-v2`,
    replace: `buildMesh(){if(Nl.map==="split"&&!this._bm){const g=this.group,a=new tt,b=new tt;this._bm=1,this.group=a,Nl.map="forest",this.buildMesh(),this.group=b,Nl.map="alpine",this.buildMesh(),Nl.map="split",this.group=g,g.add(a,b),this.vA=a,this.vB=b,this._bm=0;return}this._bm||(this.vA=this.vB=null);/*tpr-obstacles-v2`,
  },
  {
    id: 'split-food-sides',
    why: `Food drawn per side so each half only shows its own penguin food.`,
    find: `this.total=FOODS.reduce((a,b)=>a+b.w,0),this.types=this.buildTypes()}`,
    replace: `this.total=FOODS.reduce((a,b)=>a+b.w,0),this.types=this.buildTypes(),this.typesR={};for(const k in this.types){const a=this.types[k],b=new bo(a.geometry,a.material,a.instanceMatrix.count);b.count=0,b.frustumCulled=!1,b.instanceMatrix.setUsage(Tu),b.renderOrder=4,a.layers.set(1),b.layers.set(2),this.scene.add(b),this.typesR[k]=b}}`,
  },
  {
    id: 'split-food-clear',
    why: `Clear both sides.`,
    find: `clear(){this.items.length=0;for(const k in this.types)this.types[k].count=0}`,
    replace: `clear(){this.items.length=0,this.nid=0;for(const k in this.types)this.types[k].count=0,this.typesR[k].count=0}`,
  },
  {
    id: 'split-food-draw-reset',
    why: `Reset both sides each frame.`,
    find: `draw(){for(const k in this.types)this.types[k].count=0;`,
    replace: `draw(){for(const k in this.types)this.types[k].count=0,this.typesR[k].count=0;`,
  },
  {
    id: 'split-food-draw-pick',
    why: `Draw each item on its side.`,
    find: `const m=this.types[it.k.t];if(m.count>=m.instanceMatrix.count)continue;`,
    replace: `const m=(it.side==="left"?this.types:this.typesR)[it.k.t];if(m.count>=m.instanceMatrix.count)continue;`,
  },
  {
    id: 'split-food-draw-upload',
    why: `Upload both sides.`,
    find: `for(const k in this.types){const m=this.types[k];m.instanceMatrix.needsUpdate=!0,m.instanceColor&&(m.instanceColor.needsUpdate=!0)}`,
    replace: `for(const k in this.types)for(const m of[this.types[k],this.typesR[k]])m.instanceMatrix.needsUpdate=!0,m.instanceColor&&(m.instanceColor.needsUpdate=!0);`,
  },
  {
    id: 'split-food-fly-start',
    why: `Food flies to the counter from the right spot in split screen.`,
    find: `this.p.set(it.x,.9,it.z).project(this.camera),this.post("foodCollected",{x:(this.p.x+1)/2,`,
    replace: `this.p.set(it.x,.9,it.z).project(TPRS.cam(it.side)||this.camera),this.post("foodCollected",{x:TPRS.sx(it.side,(this.p.x+1)/2),`,
  },
  {
    id: 'jungle-split-biome-sample',
    why: `Sample any world list at a distance (the jungle half has its own day / dusk / night).`,
    find: `dominantAt(e){const t=this.sample(e);return t.t<.5?t.from:t.to}`,
    replace: `sampleWith(e,L){const t=Math.max(0,-e),n=Math.floor(t/this.spanLength),i=t-n*this.spanLength,o=this.spanLength-this.blendLength,s=this._sw||(this._sw={});let c=0;if(i>o){const l=(i-o)/this.blendLength;c=l*l*(3-2*l)}return s.from=L[n%L.length],s.to=L[(n+1)%L.length],s.t=c,s.index=n,s}dominantAt(e){const t=this.sample(e);return t.t<.5?t.from:t.to}`,
  },
  {
    id: 'mp-core',
    why: `Online rooms: shared-seed random numbers and the multiplayer session (WebSocket to the room relay, clock sync, synced start / pause / resume, remote moves, crash and food messages).`,
    find: `const TPRS={`,
    replace: `const TPR_RNG={s:1,seed(v){this.s=v>>>0||1},r(){const a=this.s=this.s+1831565813|0;let t=Math.imul(a^a>>>15,1|a);return t=t+Math.imul(t^t>>>7,61|t)^t,((t^t>>>14)>>>0)/4294967296}};
const TPMP={on:!1,ws:null,role:"",side:"left",code:"",peer:!1,off:0,smp:[],step:0,t0:0,goAt:0,go:!1,DT:1/120,MS:1e3/120,q:[],g:null,fromNet:!1,pingT:0,peerStep:-1,
ev(e,d){const o=Object.assign({ev:e},d||{});(window.__mpEv||(window.__mpEv=[])).push(o),this.g&&this.g.postToBridge("mp",o)},
send(o){const w=this.ws;w&&w.readyState===1&&w.send(JSON.stringify(o))},
ctl(s){return s==="left"?this.g.leftController:this.g.rightController},
other(){return this.side==="left"?"right":"left"},
serverNow(){return performance.now()+this.off},
toLocal(t){return t-this.off},
skinOf(s){try{return localStorage.getItem("twin_penguin_"+s+"_skin")||(s==="left"?"character_classic":"character_scarf")}catch(e){return"character_classic"}},
open(url,hello,role,side){this.close(),this.role=role,this.side=side,this.ev("connecting");let w,opened=!1;try{w=new WebSocket(url)}catch(e){this.ev("error",{msg:"That server address is not valid."});return}this.ws=w;const slow=setTimeout(()=>{this.ws===w&&!opened&&this.ev("slow")},5e3),to=setTimeout(()=>{this.ws===w&&!opened&&(this.close(),this.ev("error",{msg:"Can't reach the game server. Check your internet and try again."}))},75e3);
w.onopen=()=>{if(this.ws!==w)return;opened=!0,clearTimeout(to),clearTimeout(slow),this.smp=[];for(let i=0;i<6;i++)setTimeout(()=>this.ping(),i*120);this.pingT=setInterval(()=>this.ping(),3e3),this.send(hello)};
w.onmessage=m=>{if(this.ws!==w)return;let d;try{d=JSON.parse(m.data)}catch(e){return}d&&typeof d=="object"&&this.recv(d)};
w.onclose=()=>{if(this.ws!==w)return;clearTimeout(to),clearTimeout(slow);const g=this.g,mid=g&&(g.state===je.PLAYING||g.state===je.PAUSED||g.state===je.COUNTDOWN)&&this.on;this.close(),mid&&g.setState(je.MAIN_MENU),this.ev(opened?"closed":"error",{msg:opened?"Connection to the game server was lost.":"Can't reach the game server. Check your internet and try again."})}},
create(url){this.open(url,{t:"create",skin:this.skinOf("left")},"host","left")},
join(url,code){this.open(url,{t:"join",code:String(code||"").toUpperCase().trim(),skin:this.skinOf("right")},"guest","right")},
ping(){this.send({t:"ping",c:performance.now()})},
recv(d){const g=this.g;switch(d.t){
case"pong":{const rtt=performance.now()-d.c;if(!(rtt>=0)||typeof d.s!="number")break;this.smp.push({rtt,off:d.s-(d.c+rtt/2)}),this.smp.length>12&&this.smp.shift();let b=this.smp[0];for(const x of this.smp)x.rtt<b.rtt&&(b=x);this.off=b.off,this.ev("ping",{ms:Math.round(rtt)});break}
case"created":this.code=String(d.code||""),this.ev("created",{code:this.code});break;
case"joined":this.code=String(d.code||""),this.peer=!0,this.peerSkin(d.skin),this.ev("joined",{code:this.code});break;
case"peer":this.peer=!0,this.peerSkin(d.skin),this.ev("peerJoined");break;
case"peerLeft":this.peer=!1,this.peerGone(!!d.host);break;
case"error":this.role==="guest"&&!this.code?(this.close(),this.ev("error",{msg:d.msg||"Server error."})):this.ev("error",{msg:d.msg||"Server error."});break;
case"start":this.role==="guest"&&typeof d.seed=="number"&&typeof d.at=="number"&&this.begin(d.seed,String(d.map||"alpine"),d.at);break;
case"in":this.on&&typeof d.s=="number"&&typeof d.a=="string"&&this.q.push(d);break;
case"crash":this.netCrash(d);break;
case"food":this.on&&g&&g.obstacleManager.food.netTake(d);break;
case"pause":this.peerStep=d.s|0,this.netPause();break;
case"pauseAck":this.peerStep=d.s|0;break;
case"resume":typeof d.at=="number"&&this.resumeAt(d.at);break;
case"rematch":this.ev("rematchRequest"),this.role==="host"&&this.start();break}},
peerSkin(k){const g=this.g;if(!g||typeof k!="string"||!k)return;(this.other()==="left"?g.leftPenguin:g.rightPenguin).applySkin(k)},
restoreSkins(){const g=this.g;g&&(g.leftPenguin.applySkin(this.skinOf("left")),g.rightPenguin.applySkin(this.skinOf("right")))},
busy(){const g=this.g;return!!g&&(g.state===je.PLAYING||g.state===je.COUNTDOWN||g.state===je.PAUSED)},
start(map){const g=this.g;if(this.role!=="host"||!this.peer||!g||this.busy())return!1;const seed=Math.random()*4294967296>>>0,m=map||g.mapId||"alpine",at=this.serverNow()+3600;return this.send({t:"start",seed,map:m,at}),this.begin(seed,m,at),!0},
begin(seed,map,at){const g=this.g;if(!g||this.busy())return;this.on=!0,this.q.length=0,this.step=0,this.peerStep=-1,g.mapId!==map&&g.setMap(map),TPR_RNG.seed(seed),g.resetGameScene(),g.hasRevivedThisRun=!0,this.t0=this.goAt=this.toLocal(at),this.go=!0,g.setState(je.COUNTDOWN),this.ev("started",{side:this.side,map:g.mapId})},
due(){return Math.max(0,Math.min(40,Math.floor((performance.now()-this.t0)/this.MS)-this.step))},
tick(){this.step++;const q=this.q;for(let i=0;i<q.length;){const d=q[i];d.s<this.step?(q.splice(i,1),this.act(d.a,this.step-1-d.s)):i++}if(window.__mpTrace&&this.step%120===0){const g=this.g;window.__mpTrace.push(this.step+"|"+g.obstacleManager.getActiveObstacles().map(b=>b.type[0]+b.side[0]+b.lane+":"+b.group.position.z.toFixed(2)).join(",")+"|"+g.obstacleManager.food.items.map(f=>f.id+f.side[0]+f.k.t[0]).join("")+"|"+TPRS.list.map(x=>x.type[0]+x.z0).join(","))}},
act(a,late){const c=this.ctl(this.other());if(!c)return;this.net=!0;try{a==="jump"?c.jump():a==="slide"?c.slide():a==="left"?c.moveLeft():a==="right"&&c.moveRight()}finally{this.net=!1}late>0&&c.tprCatch(Math.min(late,60),this.DT)},gate(c,a){if(!this.on||this.net)return!0;if(c.side!==this.side||!this.g||this.g.state!==je.PLAYING)return!1;return this.send({t:"in",s:this.step,a}),!0},
local(a){this.send({t:"in",s:this.step,a})},
netCrash(d){const g=this.g;if(!g||!this.on||!this.busy())return;const side=this.other(),c=this.ctl(side);c.penguin.isCrashed||c.triggerCrash(),g.cameraManager.triggerShake(.8),this.fromNet=!0;try{g.handleGameOver(side,typeof d.reason=="string"?d.reason:"Your friend crashed!")}finally{this.fromNet=!1}},
netPause(){const g=this.g;if(!g||!this.on)return;this.send({t:"pauseAck",s:this.step}),this.fromNet=!0;try{g.state===je.COUNTDOWN?(this.go=!1,g.setState(je.PAUSED)):g.pauseGame()}finally{this.fromNet=!1}},
resumeAt(at){const g=this.g;if(!g||!this.on||g.state!==je.PAUSED)return;const s=Math.max(this.step,this.peerStep);this.goAt=this.toLocal(at),this.t0=this.goAt-s*this.MS,this.go=!0,g.setState(je.COUNTDOWN)},
rematch(){return this.role==="host"?this.start():(this.peer&&this.send({t:"rematch"}),!0)},
peerGone(hostLeft){const g=this.g,mid=this.busy()&&this.on;this.on=!1,this.go=!1,this.q.length=0,hostLeft?this.close():this.restoreSkins(),mid&&g.setState(je.MAIN_MENU),this.ev("peerLeft",{host:hostLeft})},
leave(){this.send({t:"leave"});const g=this.g;this.close(),g&&g.state!==je.MAIN_MENU&&g.setState(je.MAIN_MENU),this.ev("left")},
close(){clearInterval(this.pingT);const w=this.ws;if(this.ws=null,w)try{w.onopen=w.onmessage=w.onclose=null,w.close()}catch(e){}const had=this.role;this.on=!1,this.go=!1,this.code="",this.peer=!1,this.role="",this.q.length=0,had&&this.restoreSkins()},
info(){return{on:this.on,role:this.role,side:this.side,code:this.code,peer:this.peer,step:this.step}}};
const TPRS={`,
  },
  {
    id: 'mp-game-ref',
    why: `Multiplayer session knows the game.`,
    find: `function Fl(){try{const s=new Ix;window.gameManager=s;s.init(),`,
    replace: `function Fl(){try{const s=new Ix;TPMP.g=s,window.gameManager=s;s.init(),`,
  },
  {
    id: 'mp-api',
    why: `Flutter controls rooms: create, join, start, rematch, leave.`,
    find: `window.goToMainMenu=()=>{s&&s.setState(je.MAIN_MENU)}`,
    replace: `window.goToMainMenu=()=>{s&&s.setState(je.MAIN_MENU)},window.mpCreate=u=>TPMP.create(u),window.mpJoin=(u,c)=>TPMP.join(u,c),window.mpStart=m=>TPMP.start(m),window.mpRematch=()=>TPMP.rematch(),window.mpLeave=()=>TPMP.leave(),window.mpInfo=()=>JSON.stringify(TPMP.info()),window.mpState=()=>{const o=s.obstacleManager,f=o.food;return JSON.stringify({step:TPMP.step,state:s.state,on:TPMP.on,side:TPMP.side,score:s.scoreManager.getTotalScore(),food:f.count,obs:o.getActiveObstacles().length,lz:+s.leftPenguin.position.z.toFixed(2),ly:+s.leftPenguin.position.y.toFixed(2),ry:+s.rightPenguin.position.y.toFixed(2),lx:+s.leftPenguin.position.x.toFixed(2),rx:+s.rightPenguin.position.x.toFixed(2),lc:s.leftPenguin.isCrashed,rc:s.rightPenguin.isCrashed,ob:o.getActiveObstacles().filter(b=>b.isActive).map(b=>[b.side[0],b.lane,b.type[0],+b.group.position.z.toFixed(1)])})}`,
  },
  {
    id: 'mp-seed-solo',
    why: `Single player: a fresh random seed every run (same feel as before).`,
    find: `resetGameScene(){`,
    replace: `resetGameScene(){TPMP.on||TPR_RNG.seed(Math.random()*4294967296);`,
  },
  {
    id: 'mp-patterns-seeded-lane',
    why: `Obstacle lanes from the shared seed.`,
    find: `const e=()=>{const t=[-1,0,1];return t[Math.floor(Math.random()*t.length)]}`,
    replace: `const e=()=>{const t=[-1,0,1];return t[Math.floor(TPR_RNG.r()*t.length)]}`,
  },
  {
    id: 'mp-patterns-seeded-pick',
    why: `Obstacle patterns from the shared seed.`,
    find: `return t[Math.floor(Math.random()*t.length)].spawn()}`,
    replace: `return t[Math.floor(TPR_RNG.r()*t.length)].spawn()}`,
  },
  {
    id: 'mp-go',
    why: `Synced start: both phones go from countdown to running at the same moment.`,
    find: `loop(){requestAnimationFrame(this.boundLoop);`,
    replace: `loop(){requestAnimationFrame(this.boundLoop);TPMP.go&&this.state===je.COUNTDOWN&&performance.now()>=TPMP.goAt&&(TPMP.go=!1,this.setState(je.PLAYING));`,
  },
  {
    id: 'mp-fixed-steps',
    why: `Online: the world advances in fixed 1/120 s steps counted from the shared start time, so both phones see exactly the same run.`,
    find: `if(this.state===je.PLAYING){const S=Math.max(1,Math.ceil(e*60)),E=e/S;for(let k=0;k<S&&this.state===je.PLAYING;k++){`,
    replace: `if(this.state===je.PLAYING){const MP=TPMP.on,S=MP?TPMP.due():Math.max(1,Math.ceil(e*60)),E=MP?TPMP.DT:e/S;for(let k=0;k<S&&this.state===je.PLAYING;k++){MP&&TPMP.tick();`,
  },
  {
    id: 'mp-input',
    why: `Online: your swipes move your penguin and are sent to your friend.`,
    find: `window.dispatchGameAction=(e,t)=>{if(!s)return;`,
    replace: `window.dispatchGameAction=(e,t)=>{if(!s)return;if(TPMP.on){if(s.state!==je.PLAYING)return;e=TPMP.side}`,
  },
  {
    id: 'mp-catch-up',
    why: `A friend move that arrives late is fast-forwarded, so their penguin stays in place.`,
    find: `}tprMove(e,t){`,
    replace: `}tprCatch(n,dt){const P=this.penguin;if(P.isCrashed||P.ropeMode)return;for(let k=0;k<n;k++){P.position.x=Sr.lerp(P.position.x,this.targetX,1-Math.exp(-16*dt));const G=P.swimY||0;this.isJumping&&(P.position.y+=this.jumpVelocity*dt,this.jumpVelocity+=this.gravity*dt,this.jumpVelocity<=0&&P.position.y<=G&&(P.position.y=G,this.isJumping=!1,this.jumpVelocity=0,this.isSliding||P.setAnimation("run"))),this.isSliding&&(this.slideTimer-=dt,this.slideTimer<=0&&(this.isSliding=!1,this.isJumping||P.setAnimation("run")))}}tprMove(e,t){`,
  },
  {
    id: 'mp-collide-left',
    why: `Online: each phone judges crashes only for its own penguin (fair with lag).`,
    find: `if(r.side==="left"&&!this.leftPlayer.penguin.isCrashed&&e.intersectsBox(a))`,
    replace: `if(r.side==="left"&&(!TPMP.on||TPMP.side==="left")&&!this.leftPlayer.penguin.isCrashed&&e.intersectsBox(a))`,
  },
  {
    id: 'mp-collide-right',
    why: `Same for the right penguin.`,
    find: `if(r.side==="right"&&!this.rightPlayer.penguin.isCrashed&&t.intersectsBox(a))`,
    replace: `if(r.side==="right"&&(!TPMP.on||TPMP.side==="right")&&!this.rightPlayer.penguin.isCrashed&&t.intersectsBox(a))`,
  },
  {
    id: 'mp-crash',
    why: `Your crash ends the run on both phones.`,
    find: `handleGameOver(e,t){this.setState(je.GAME_OVER);`,
    replace: `handleGameOver(e,t){if(this.state===je.GAME_OVER)return;TPMP.on&&!TPMP.fromNet&&TPMP.send({t:"crash",side:e,reason:t,s:TPMP.step});this.setState(je.GAME_OVER);`,
  },
  {
    id: 'mp-pause',
    why: `Pausing pauses both phones.`,
    find: `pauseGame(){this.state===je.PLAYING&&this.setState(je.PAUSED)}`,
    replace: `pauseGame(){this.state===je.PLAYING&&(this.setState(je.PAUSED),TPMP.on&&!TPMP.fromNet&&TPMP.send({t:"pause",s:TPMP.step}))}`,
  },
  {
    id: 'mp-resume',
    why: `Resuming restarts both phones together after a short countdown.`,
    find: `resumeGame(){this.state===je.PAUSED&&this.setState(je.PLAYING)}`,
    replace: `resumeGame(){if(this.state!==je.PAUSED)return;if(TPMP.on){const at=TPMP.serverNow()+3200;TPMP.send({t:"resume",at}),TPMP.resumeAt(at);return}this.setState(je.PLAYING)}`,
  },
  {
    id: 'mp-no-revive',
    why: `No revive in online runs.`,
    find: `reviveRun(){`,
    replace: `reviveRun(){if(TPMP.on)return;`,
  },
  {
    id: 'mp-no-solo-start',
    why: `Solo start is blocked while in an online run.`,
    find: `async startCountdownAndPlay(e=!1,t=!1){`,
    replace: `async startCountdownAndPlay(e=!1,t=!1){if(TPMP.on)return;`,
  },
  {
    id: 'mp-food-own',
    why: `Online: each phone picks up food only for its own penguin.`,
    find: `if(!pg.isCrashed&&b.max.x>it.x-.42`,
    replace: `if((!TPMP.on||it.side===TPMP.side)&&!pg.isCrashed&&b.max.x>it.x-.42`,
  },
  {
    id: 'mp-food-send',
    why: `Your food pickups are sent to your friend.`,
    find: `it.taken=.001,this.count++,`,
    replace: `it.taken=.001,this.count++,TPMP.on&&TPMP.send({t:"food",id:it.id,v:it.k.v}),`,
  },
  {
    id: 'mp-food-net',
    why: `Food your friend picked up counts on your phone too.`,
    find: `chime(gold){`,
    replace: `netTake(d){if(typeof d.id!="number")return;const it=this.items.find(x=>x.id===d.id);it&&!it.taken&&(it.taken=.001),this.count++,this.score.bonusPoints+=+d.v||0,this.score.triggerUpdates(),it&&this.camera&&this.post&&(this.p.set(it.x,.9,it.z).project(this.camera),this.post("foodCollected",{x:(this.p.x+1)/2,y:(1-this.p.y)/2,kind:it.k.t,tint:it.k.tint,gold:!!it.k.gold,value:it.k.v,count:this.count}))}
chime(gold){`,
  },
  {
    id: 'mp-gate-jump',
    why: `Online: a jump can only come from this phone for its own penguin (and is sent), or from the friend over the network.`,
    find: `jump(){this.penguin.isCrashed||this.penguin.ropeMode||this.isJumping||(`,
    replace: `jump(){if(!TPMP.gate(this,"jump"))return;this.penguin.isCrashed||this.penguin.ropeMode||this.isJumping||(`,
  },
  {
    id: 'mp-gate-slide',
    why: `Same for slide.`,
    find: `slide(){this.penguin.isCrashed||this.penguin.ropeMode||(`,
    replace: `slide(){if(!TPMP.gate(this,"slide"))return;this.penguin.isCrashed||this.penguin.ropeMode||(`,
  },
  {
    id: 'mp-gate-left',
    why: `Same for moving left.`,
    find: `moveLeft(){this.penguin.isCrashed||this.currentLane>-1&&(`,
    replace: `moveLeft(){if(!TPMP.gate(this,"left"))return;this.penguin.isCrashed||this.currentLane>-1&&(`,
  },
  {
    id: 'mp-gate-right',
    why: `Same for moving right.`,
    find: `moveRight(){this.penguin.isCrashed||this.currentLane<1&&(`,
    replace: `moveRight(){if(!TPMP.gate(this,"right"))return;this.penguin.isCrashed||this.currentLane<1&&(`,
  },
  {
    id: 'flutter-own-input-only',
    why: `In the app, Flutter handles every touch; the page's own swipe/keyboard handler stays off (it used to double a swipe now that touches reach the page).`,
    find: `setEnabled(e){this.enabled=e,e||this.activeTouches.clear()}`,
    replace: `setEnabled(e){this.enabled=e&&!window.FlutterBridge,this.enabled||this.activeTouches.clear()}`,
  },
  {
    id: 'perf-probe',
    why: `Measuring: draw calls, triangles and frame time per frame (summed over split-screen passes), readable with window.tprPerf().`,
    find: `tprRender(){const r=this.renderer,c=this.camera,`,
    replace: `tprRender(){const r=this.renderer;r.info.autoReset=!1,this._pf&&(this._pf.calls=r.info.render.calls,this._pf.tris=r.info.render.triangles),r.info.reset();this._pf=this._pf||{calls:0,tris:0,ms:16};const c=this.camera,`,
  },
  {
    id: 'perf-probe-api',
    why: `window.tprPerf(): what the last frame cost.`,
    find: `window.goToMainMenu=()=>{s&&s.setState(je.MAIN_MENU)},`,
    replace: `window.goToMainMenu=()=>{s&&s.setState(je.MAIN_MENU)},window.tprPerfTop=(n=18)=>{const m={},cam=s.camera,fr=new _o,mt=new Re;cam.updateMatrixWorld(),mt.multiplyMatrices(cam.projectionMatrix,cam.matrixWorldInverse),fr.setFromProjectionMatrix(mt);s.scene.traverseVisible(o=>{if(!o.isMesh&&!o.isPoints)return;const g=o.geometry;if(!g)return;let inView=!0;try{o.frustumCulled&&(g.boundingSphere||g.computeBoundingSphere(),inView=o.isInstancedMesh?!0:fr.intersectsObject(o))}catch(e){}if(!inView)return;const t=(g.index?g.index.count:g.attributes.position.count)/3*(o.isInstancedMesh?o.count:1);let k=o.name||"";let q=o.parent;for(let i=0;!k&&q&&i<4;i++)k=q.name||"",q=q.parent;k=(k||o.type)+(o.isInstancedMesh?"[inst]":"");m[k]=m[k]||{tris:0,objs:0},m[k].tris+=t,m[k].objs++});return Object.entries(m).sort((x,y)=>y[1].tris-x[1].tris).slice(0,n).map(([k,v])=>k+": "+Math.round(v.tris)+" tris, "+v.objs+" objs")},window.tprPerf=()=>{const r=s.renderer,v=r.getDrawingBufferSize(new Le);return{calls:s._pf&&s._pf.calls,tris:s._pf&&s._pf.tris,pr:+s.pr.toFixed(2),buffer:v.x+"x"+v.y,ms:+(s._pfMs||0).toFixed(1),programs:r.info.programs.length,geometries:r.info.memory.geometries,textures:r.info.memory.textures,map:s.mapId,state:s.state}},`,
  },
  {
    id: 'perf-probe-frametime',
    why: `Smoothed frame time for the probe.`,
    find: `const e=Math.min(this.clock.getDelta(),.1);this.adaptRes(e);`,
    replace: `const e=Math.min(this.clock.getDelta(),.1);this._pfMs=(this._pfMs||16)*.95+e*1e3*.05;this.adaptRes(e);`,
  },
  {
    id: 'perf-quality-core',
    why: `Smooth on every phone. TPRQ picks the resolution from the screen's real refresh rate (measured at start, cross-checked with the rate the app passes in ?hz=), lowers it on slow phones down to a sensible floor, and if that is still too slow switches to a steady half rate (45 fps on 90 Hz, 60 on 120 Hz, 30 on 60 Hz) instead of stuttering. Fast phones climb back up to full sharpness. Weak GPUs (Mali-G57 and older, PowerVR, low Adrenos, <=3 GB RAM or <=4 cores; force with ?lowq=1/0) also get closer fog and a shorter draw distance. Reports fps to the app every 5 s.`,
    find: `const TPR_RNG={s:1,`,
    replace: `const TPRQ={low:!1,gpu:"",fogK:1,ahead:240,vs:16.67,hz:0,half:0,skip:0,cool:0,ceil:2,floor:.8,qf:1.2,cap:0,capT:0,up:0,upNeed:10,buf:[],frames:0,lastRep:0,probe:[],
init(g){const sp=location.search;let r="";try{const gl=g.renderer.getContext(),x=gl.getExtension("WEBGL_debug_renderer_info");r=String(x?gl.getParameter(x.UNMASKED_RENDERER_WEBGL):gl.getParameter(gl.RENDERER)||"")}catch(e){}this.gpu=r;const mem=navigator.deviceMemory||8,cores=navigator.hardwareConcurrency||8,q=/[?&]lowq=([01])/.exec(sp),hz=/[?&]hz=([0-9.]+)/.exec(sp);let low=/Mali-(G31|G51|G52|G57|T[0-9]|4[0-9]{2}|MP)|PowerVR|Imagination|Adreno[^0-9]*(3[0-9]{2}|4[0-9]{2}|50[0-9]|51[0-9]|60[0-9]|61[0-2])([^0-9]|$)|SGX|Vivante|VideoCore/i.test(r)||mem<=3||cores<=4;q&&(low=q[1]==="1");this.low=low;low&&(this.fogK=.76,this.ahead=196);hz&&+hz[1]>=30&&(this.hz=+hz[1],this.vs=1e3/this.hz);const dpr=window.devicePixelRatio||1,h=Math.max(240,Math.min(window.innerHeight||400,window.innerWidth||400));this.ceil=Math.min(dpr,low?1.5:2);this.floor=Math.min(this.ceil,Math.max(low?.62:.72,(low?270:320)/h));this.qf=low?this.floor:Math.min(this.ceil,Math.max(this.floor,1.15));g.prMax=this.ceil;g.pr=this.r2(Math.max(this.floor,Math.min(this.ceil,g.isMobile?low?1:1.35:1.5)));g.renderer.setPixelRatio(g.pr);/[?&]perfdbg=1/.test(sp)&&(window.__tprq=this);this.startProbe()},
startProbe(){let last=0;const f=t=>{last&&this.probe.push(t-last),last=t,this.probe.length>=120&&(this.estVs(),this.probe=[]),requestAnimationFrame(f)};requestAnimationFrame(f)},estVs(){const P=this.probe,n=P.length;for(const s of[6.94,8.33,11.11,13.89,16.67]){let c=0;for(const d of P)Math.abs(d-s)<s*.12&&c++;if(c>=n*.3){this.vs!==s&&(this.vs=s,this.half=0,this.skip=0,this.cool=2,this.cap=0);return}}},

r2(p){return Math.round(p*20)/20},
adapt(g,e){const ms=Math.min(e*1e3,100);if(!(ms>0))return;this.buf.push(ms),this.frames++;const now=performance.now();if(now-this.lastRep>5e3){if(this.lastRep&&window.FlutterBridge&&g.state===je.PLAYING){const pf=g._pf||{};g.postToBridge("perf",{fps:Math.round(this.frames*1e4/(now-this.lastRep))/10,pr:g.pr,half:this.half,low:this.low,vsync:Math.round(this.vs*100)/100,calls:pf.calls,tris:pf.tris,clip:!!g.renderer.localClippingEnabled,gpu:this.gpu.slice(0,48)})}this.lastRep=now,this.frames=0}const L=this.buf.length;if(L<36&&!(L>=8&&this.buf.reduce((x,y)=>x+y,0)>1500))return;const B=this.buf.sort((x,y)=>x-y),m=Math.max(1,Math.floor(L*.89));let a=0;for(let i=0;i<m;i++)a+=B[i];a/=m,this.buf=[];if(g.state===je.PAUSED)return;const step=this.half?2:1,budget=this.vs*step*1.18;let p=g.pr;this.cool>0&&this.cool--;if(a>budget){this.cap=Math.max(this.floor,p-.05),this.capT=0,this.cool=3;if(!this.half&&p<=this.qf+.01&&this.vs<13.5)this.half=1,this.skip=0,p=Math.min(this.ceil,p*1.25);else if(p>this.floor+.01)p=Math.max(this.floor,p*(a>budget*1.4?.85:.92));else if(!this.half&&a>this.vs*1.65)this.half=1,this.skip=0;else this.half&&p>this.floor*.85&&(p=Math.max(this.floor*.85,p*.92))}else if(!this.cool&&a<this.vs*step*1.07){++this.capT>2&&(this.cap=Math.min(this.ceil,(this.cap||this.ceil)+.05),this.capT=0);const top=Math.min(this.ceil,this.cap||this.ceil);p<top?(p=Math.min(top,p+.05)):this.half&&p>=this.ceil-.01&&++this.up>this.upNeed&&(this.half=0,this.up=0,this.upNeed*=2,this.cool=3)}else this.up=0;p=this.r2(p);p!==g.pr&&(g.pr=p,g.renderer.setPixelRatio(p))},
clip(act,z,w){const g=TPMP.g;if(!g)return;const on=!!act&&z-act.z0<330||w<40&&w%2===1;g.renderer.localClippingEnabled!==on&&(g.renderer.localClippingEnabled=on)}};
const TPR_RNG={s:1,`,
  },
  {
    id: 'perf-quality-init',
    why: `Use TPRQ for the starting and maximum resolution.`,
    find: `this.prMax=Math.min(window.devicePixelRatio||1,2),this.pr=Math.min(this.prMax,this.isMobile?1.5:2),this.renderer.setPixelRatio(this.pr),`,
    replace: `TPRQ.init(this),`,
  },
  {
    id: 'perf-quality-adapt',
    why: `The old resolution control compared frame time with the best ever seen, so a phone that was always slow never lowered it.`,
    find: `adaptRes(e){if(this._ft=(this._ft||0)+e,this._fn=(this._fn||0)+1,this._fn<90)return;const a=this._ft/this._fn;this._ft=0,this._fn=0;this._best=Math.min((this._best||a)*1.003,a),this._cool=Math.max(0,(this._cool||0)-1),this._ceil=Math.min(this.prMax,(this._ceil||this.prMax)+(this._cool===0?.01:0));let p=this.pr;a>this._best*1.12&&p>1?(this._ceil=Math.max(1,p-.05),p=Math.max(1,p-.15),this._cool=6):this._cool===0&&a<this._best*1.04&&p<this._ceil&&(p=Math.min(this._ceil,p+.1)),p!==this.pr&&(this.pr=p,this.renderer.setPixelRatio(p))}`,
    replace: `adaptRes(e){TPRQ.adapt(this,e)}`,
  },
  {
    id: 'perf-half-rate',
    why: `Half-rate mode: run (and draw) every other display frame for a steady frame rate.`,
    find: `loop(){requestAnimationFrame(this.boundLoop);`,
    replace: `loop(){requestAnimationFrame(this.boundLoop);if(TPRQ.half&&(TPRQ.skip^=1))return;`,
  },
  {
    id: 'perf-fog-lowend',
    why: `Weak GPUs: slightly closer fog (fewer far objects drawn).`,
    find: `this.scene.fog.near=35,this.scene.fog.far=230`,
    replace: `this.scene.fog.near=35*TPRQ.fogK,this.scene.fog.far=230*TPRQ.fogK`,
  },
  {
    id: 'perf-view-ahead',
    why: `Track sections fully inside the fog are not drawn (shorter on weak GPUs, same as before elsewhere).`,
    find: `c=a<-240;r.visible=!o&&!c`,
    replace: `c=a<-TPRQ.ahead;r.visible=!o&&!c`,
  },
  {
    id: 'perf-clip-on-demand',
    why: `Ground clipping (river / canyon cut-out) puts a discard in every ground and prop shader, which turns off the GPU's hidden-surface removal on Mali/PowerVR. Now it is only on while a river or canyon is close enough to see (both shader versions are compiled during warm-up).`,
    find: `this.setClip(act);if(this.warm<40)`,
    replace: `this.setClip(act);TPRQ.clip(act,z,this.warm);if(this.warm<40)`,
  },
  {
    id: 'perf-piste-plane',
    why: `The groomed track was 210 copies of a 714-triangle tile per section (~750k triangles on screen). One flat surface per section with the same colour and faint groomed stripes looks the same.`,
    find: `const r=n.geometries.matte,a=TPRS.clipify(this.propBaker.materials.matte),o=new bo(r,a,210);o.name="GroomedPisteTrack",o.layers.set(2),o.receiveShadow=!0,o.castShadow=!1;const c=new rt;let l=0;for(let h=0;h<30;h++){const u=-29+h*2;for(let d=0;d<7;d++){const f=-6+d*2;c.position.set(f,0,u),c.rotation.y=Math.PI*.5,c.scale.set(1,1,1),c.updateMatrix(),o.setMatrixAt(l++,c.matrix)}}o.instanceMatrix.needsUpdate=!0,o.matrixAutoUpdate=!1,o.updateMatrix(),t.add(o),t.userData.pisteMesh=o`,
    replace: `const a=TPRS.clipify(this.propBaker.materials.matte),mk=(w,x0)=>{const G=new Hn(w,60,w*2,1);G.rotateX(-Math.PI/2),G.translate(x0+w/2,.045,0);const P=G.attributes.position,C=new Float32Array(P.count*3);for(let i=0;i<P.count;i++){const k=Math.round((P.getX(i)-x0)*2)%2?.965:1;C[i*3]=.905*k,C[i*3+1]=.939*k,C[i*3+2]=.973*k}return G.setAttribute("color",new pt(C,3)),G},G=this._pisteG||(this._pisteG=mk(14,-7)),H=this._pisteH||(this._pisteH=mk(8,-1)),o=new pe(G,a);o.name="GroomedPisteTrack",o.layers.set(2),o.receiveShadow=!0,o.castShadow=!1,o.userData.gFull=G,o.userData.gHalf=H,o.matrixAutoUpdate=!1,o.updateMatrix(),t.add(o),t.userData.pisteMesh=o`,
  },
  {
    id: 'perf-piste-split',
    why: `Split map: the single-surface track swaps to its half-width version.`,
    find: `piste(q,on){if(!q||q.userData.sp===on)return;q.userData.sp=on;const o=`,
    replace: `piste(q,on){if(!q||q.userData.sp===on)return;q.userData.sp=on;if(q.userData.gFull){q.geometry=on?q.userData.gHalf:q.userData.gFull;return}const o=`,
  },
  {
    id: 'perf-matte-lambert',
    why: `The shared scenery material (205 objects) used full PBR lighting; Lambert looks identical for this matte, vertex-coloured art at a fraction of the per-pixel cost.`,
    find: `matte:new Rt({vertexColors:!0,metalness:0,roughness:.62,flatShading:!1})`,
    replace: `matte:new nn({vertexColors:!0,flatShading:!1})`,
  },
  {
    id: 'perf-snow-lambert',
    why: `Same for the big snow ground.`,
    find: `this.snowGroundMat=new Rt({color:16054783,roughness:.82,metalness:.02})`,
    replace: `this.snowGroundMat=new nn({color:16054783})`,
  },
  {
    id: 'perf-forest-ground-lambert',
    why: `Same for the jungle ground.`,
    find: `this.forestGroundMat=TPRS.clipify(new Rt({color:5209909,roughness:.92,metalness:0})`,
    replace: `this.forestGroundMat=TPRS.clipify(new nn({color:5209909})`,
  },
  {
    id: 'perf-river-buoys',
    why: `~730 lane buoys per river at 80 triangles each; 36 look the same at that size.`,
    find: `sg=new ft(.11,8,6)`,
    replace: `sg=new ft(.11,6,4)`,
  },
  {
    id: 'perf-score-throttle',
    why: `The score went to the app on every metre (20-30 messages a second, each rebuilding the HUD). Now at most ~12 a second; combo and best still go at once.`,
    find: `(this._ps!==e||this._pb!==t||this._pc!==this.scoreManager.combo)&&(this._ps=e,`,
    replace: `(this._ps!==e||this._pb!==t||this._pc!==this.scoreManager.combo)&&(this._pc!==this.scoreManager.combo||this._pb!==t||performance.now()-(this._pst||0)>80)&&(this._pst=performance.now(),this._ps=e,`,
  },
];

const checkOnly = process.argv.includes('--check');
let src = fs.readFileSync(bundle, 'utf8');
let applied = 0;
let already = 0;
const count = (s, needle) => s.split(needle).length - 1;

for (const p of PATCHES) {
  // Some replacements contain their own search text, so look for the
  // replacement first to decide whether a patch is already in.
  if (p.supersededBy && src.includes(p.supersededBy)) {
    console.log(`  superseded ${p.id}`);
    continue;
  }
  // Pure removals have an empty replacement: applied once the text is gone.
  const r = p.replace === '' ? (count(src, p.find) === 0 ? 1 : 0) : count(src, p.replace);
  let f = count(src, p.find);
  if (f === 0 && p.findAlt && count(src, p.findAlt) === 1) {
    p.find = p.findAlt;
    f = 1;
  }
  if (r >= 1) {
    already++;
    console.log(`  already  ${p.id}`);
    continue;
  }
  // Applied earlier, then edited by a later patch (whose search text sits
  // inside this replacement and whose own replacement is in the bundle).
  if (p.replace) {
    const later = PATCHES.slice(PATCHES.indexOf(p) + 1).find(
      (q) => q.replace && (p.replace.includes(q.find) || q.find.includes(p.replace)) && src.includes(q.replace));
    if (later) {
      already++;
      console.log(`  already  ${p.id} (edited by ${later.id})`);
      continue;
    }
  }
  if (f !== 1) {
    console.error(`  FAILED   ${p.id}: expected 1 match, found ${f}`);
    process.exit(1);
  }
  if (!checkOnly) src = src.replace(p.find, p.replace);
  applied++;
  console.log(`  ${checkOnly ? 'pending ' : 'applied '} ${p.id}`);
}

if (!checkOnly && applied) fs.writeFileSync(bundle, src);
console.log(`${applied} ${checkOnly ? 'pending' : 'applied'}, ${already} already applied`);
