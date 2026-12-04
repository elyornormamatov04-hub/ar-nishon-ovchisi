// AR Nishon Ovchisi – web version (three.js + WebXR).
// • AR mode: WebXR "immersive-ar" with hit-test (real horizontal surface detection, ARCore on Android Chrome),
//   DOM overlay for the Uzbek UI, the arena is anchored on the detected floor/table.
// • 3D mode (no AR on the device / desktop): the same game on a virtual floor, camera controlled by
//   dragging or by the phone's gyroscope ("Telefon harakati").
import * as THREE from '../lib/three.module.js';
import * as M from './models.js';
import { play, setAudio, unlockAudio } from './audio.js';

// ======================================================================= storage
const LS = {
  get(k, d) { try { const v = localStorage.getItem('ano.' + k); return v === null ? d : JSON.parse(v); } catch { return d; } },
  set(k, v) { try { localStorage.setItem('ano.' + k, JSON.stringify(v)); } catch { /* private mode */ } },
};
const settings = Object.assign({ sound: true, volume: 0.8, vibration: true, hints: true, aim: 0, size: 1, mode: 0, unlock: false }, LS.get('settings', {}));
const freshProgress = () => ({ best: [0, 0, 0], stars: [0, 0, 0], done: [false, false, false], board: [[], [], []] });
let progress = Object.assign(freshProgress(), LS.get('progress', {}));
const saveSettings = () => { LS.set('settings', settings); setAudio(settings.sound, settings.volume); };
const saveProgress = () => LS.set('progress', progress);
setAudio(settings.sound, settings.volume);

// ======================================================================= levels (same design as the Android/Unity version)
const LEVELS = [
  { n: 1, title: 'MASHQ MAYDONI', tag: 'Turg‘un nishonlar va sekin jonzotlar', color: '#33d98c', time: 60, lives: 3,
    staticT: 4, movingT: 0, tSpeed: 0, tAmp: 0, walkers: 2, armored: 0, cSpeed: 0.07, castles: 0,
    drones: 0, maxDrones: 0, dSpeed: 0, dInterval: 0, bombs: 2, coins: 3, hearts: 0, crates: 2, walls: 0 },
  { n: 2, title: 'JONZOTLAR HUJUMI', tag: 'Harakatlanuvchi nishonlar, qal’a va dronlar', color: '#ffa626', time: 75, lives: 3,
    staticT: 2, movingT: 3, tSpeed: 0.35, tAmp: 0.28, walkers: 3, armored: 0, cSpeed: 0.12, castles: 1,
    drones: 3, maxDrones: 2, dSpeed: 0.11, dInterval: 5, bombs: 3, coins: 3, hearts: 1, crates: 2, walls: 0 },
  { n: 3, title: 'QAL’A JANGI', tag: 'Tez va zirhli jonzotlar, ikki qal’a, devorlar', color: '#ff4066', time: 90, lives: 3,
    staticT: 2, movingT: 4, tSpeed: 0.6, tAmp: 0.33, walkers: 4, armored: 2, cSpeed: 0.2, castles: 2,
    drones: 5, maxDrones: 3, dSpeed: 0.17, dInterval: 3.5, bombs: 4, coins: 4, hearts: 1, crates: 2, walls: 3 },
];
const objectiveText = L => `${L.staticT + L.movingT} ta nishon, ${L.walkers + L.castles} ta jonzot` +
  (L.drones ? ` va ${L.drones} ta dronni` : 'ni') + ` ${L.time} soniyada yo‘q qiling.`;
function rulesText(L) {
  let s = '• Ekranga teging – energiya shari otiladi.\n• Yashil jonzotlar yuradi – ularni quvib uring.\n';
  if (L.armored) s += '• Dubulg‘ali jonzotga 2 marta tegish kerak.\n';
  if (L.castles) s += '• Qal’ani buzing – tepadagi jonzot yiqilsa ham hisoblanadi.\n';
  if (L.bombs) s += '• Qora bombaga TEGMANG: −1 hayot.\n';
  if (L.drones) s += '• Dronlar ko‘k kristallga yetsa: −1 hayot.\n';
  if (L.coins) s += '• Oltin tanga: +50 ball va +3 soniya.\n';
  if (L.hearts) s += '• Yurak: +1 hayot.';
  return s.trim();
}
const ARENA_SIZES = [0.35, 0.6, 1.0]; // arena radius in metres (stol / xona / pol)

// ======================================================================= DOM helpers
const $ = id => document.getElementById(id);
function show(id) {
  document.querySelectorAll('.screen').forEach(s => s.classList.toggle('active', s.id === id));
  if (id === 'levels') renderLevels();
  if (id === 'board') renderBoard();
  if (id === 'settings') renderSettings();
  showcase.visible = id !== 'game';
}
let toastTimer = 0;
function toast(msg, ms = 2400) {
  const t = $('toast'); t.textContent = msg; t.classList.add('show');
  clearTimeout(toastTimer); toastTimer = setTimeout(() => t.classList.remove('show'), ms);
}
const vibrate = ms => { if (settings.vibration && navigator.vibrate) navigator.vibrate(ms); };
function flash() { const f = $('flash'); f.style.transition = 'none'; f.style.opacity = '0.45'; requestAnimationFrame(() => { f.style.transition = 'opacity .45s'; f.style.opacity = '0'; }); }

// ======================================================================= three.js setup
const canvas = $('scene');
const renderer = new THREE.WebGLRenderer({ canvas, antialias: true, alpha: true });
renderer.setPixelRatio(Math.min(window.devicePixelRatio || 1, 2));
renderer.setSize(window.innerWidth, window.innerHeight);
renderer.xr.enabled = true;
renderer.shadowMap.enabled = true;
renderer.shadowMap.type = THREE.PCFShadowMap;

const scene = new THREE.Scene();
const camera = new THREE.PerspectiveCamera(55, window.innerWidth / window.innerHeight, 0.02, 60);
const BG = new THREE.Color(0x120c24);
scene.background = BG;

scene.add(new THREE.HemisphereLight(0xffffff, 0x3a2d55, 1.25));
const sun = new THREE.DirectionalLight(0xffffff, 1.7);
sun.position.set(1.2, 3, 1.5);
sun.castShadow = true;
sun.shadow.mapSize.set(1024, 1024);
Object.assign(sun.shadow.camera, { left: -1.5, right: 1.5, top: 1.5, bottom: -1.5, near: 0.1, far: 8 });
scene.add(sun, sun.target);

// Virtual room for 3D mode
const world3D = new THREE.Group();
{
  const tex = (() => {
    const c = document.createElement('canvas'); c.width = c.height = 64;
    const g = c.getContext('2d'); g.fillStyle = '#2a2142'; g.fillRect(0, 0, 64, 64);
    g.fillStyle = '#31274d'; g.fillRect(0, 0, 32, 32); g.fillRect(32, 32, 32, 32);
    const t = new THREE.CanvasTexture(c); t.wrapS = t.wrapT = THREE.RepeatWrapping; t.repeat.set(40, 40); t.colorSpace = THREE.SRGBColorSpace; return t;
  })();
  const floor = new THREE.Mesh(new THREE.PlaneGeometry(40, 40), new THREE.MeshStandardMaterial({ map: tex, roughness: 0.95 }));
  floor.rotation.x = -Math.PI / 2; floor.receiveShadow = true; world3D.add(floor);
}
world3D.visible = false;
scene.add(world3D);

// Menu showcase (rotating diorama)
const showcase = new THREE.Group();
{
  showcase.add(M.platform());
  const add = (obj, x, y, z, s = 1, yaw = 0) => { obj.position.set(x, y, z); obj.scale.setScalar(s); obj.rotation.y = THREE.MathUtils.degToRad(yaw); showcase.add(obj); return obj; };
  add(M.energyCore(), 0, 0.04, 0, 1.3);
  const c1 = add(M.creature(false), -0.35, 0.04, 0.45, 1.6, -20);
  const c2 = add(M.creature(true), 0.4, 0.04, 0.35, 1.6, 25);
  add(M.target(), -0.65, 0.04, -0.1, 1.2); add(M.target(), 0.65, 0.04, -0.25, 1.2);
  add(M.crate(), 0.12, 0.04, -0.55, 1.2); add(M.crate(), 0.32, 0.04, -0.55, 1.2);
  add(M.plank(), 0.22, 0.208, -0.55, 1.2);
  const c3 = add(M.creature(false), 0.22, 0.244, -0.55, 1.2);
  add(M.bomb(), -0.2, 0.04, -0.65, 1.2);
  const dr = add(M.drone(), 0.1, 0.55, 0.1, 1.4);
  add(M.coin(), -0.7, 0.2, 0.3, 1.5);
  showcase.userData.creatures = [c1, c2, c3];
  showcase.userData.drone = dr;
}
scene.add(showcase);

// Arena (game content lives in arena-local units: radius 1)
const arena = new THREE.Group();
arena.add(M.platform());
const content = new THREE.Group();
const fxGroup = new THREE.Group();
arena.add(content, fxGroup);
arena.visible = false;
scene.add(arena);

const reticle = M.reticle();
reticle.matrixAutoUpdate = false;
reticle.visible = false;
scene.add(reticle);

// ======================================================================= runtime state
let mode = 'menu';            // 'menu' | '3d' | 'ar'
let state = 'idle';           // scan | place | brief | countdown | play | pause | won | lost
let arSupported = false;
let xrSession = null, hitSource = null, viewerSpace = null;
let levelIdx = 0, L = LEVELS[0], attempt = 0;
let entities = [], projectiles = [], particles = [], floaters = [];
let score = 0, lives = 3, timeLeft = 60, combo = 0, shots = 0, hits = 0, coins = 0;
let targetsDone = 0, targetsNeed = 0, charsDone = 0, charsNeed = 0, dronesDone = 0;
let droneTimer = 0, lastFire = 0, wantShot = false, hintTimer = 0;
let result = null;
const tmpV = new THREE.Vector3(), tmpV2 = new THREE.Vector3(), tmpQ = new THREE.Quaternion(), tmpM = new THREE.Matrix4();
const CORE = new THREE.Vector3(0, 0.23, 0);
const FLOOR_Y = 0.04;

// seeded random (layouts are varied but reproducible per attempt)
let seed = 1;
const rnd = () => { seed |= 0; seed = seed + 0x6D2B79F5 | 0; let t = Math.imul(seed ^ seed >>> 15, 1 | seed); t = t + Math.imul(t ^ t >>> 7, 61 | t) ^ t; return ((t ^ t >>> 14) >>> 0) / 4294967296; };

// ======================================================================= menu screens
function renderLevels() {
  const list = $('levelList'); list.innerHTML = '';
  LEVELS.forEach((lv, i) => {
    const unlocked = i === 0 || settings.unlock || progress.done[i - 1];
    const st = progress.stars[i] || 0;
    const el = document.createElement('div');
    el.className = 'level' + (unlocked ? '' : ' locked');
    el.style.setProperty('--c', lv.color);
    el.style.animationDelay = (i * 0.08) + 's';
    el.innerHTML = `<div class="num">${unlocked ? lv.n : '?'}</div><h3>${lv.title}</h3>
      <p>${unlocked ? lv.tag : `YOPIQ – avval ${i}-darajani yuting`}</p>
      <div class="foot"><span class="stars-s">${'★'.repeat(st)}<span class="off">${'★'.repeat(3 - st)}</span></span>
      <span style="color:var(--muted);font-size:13px">${lv.time} s · rekord ${progress.best[i] || 0}</span>
      <button class="btn ${unlocked ? 'green' : 'dark'}" ${unlocked ? '' : 'disabled'}>${unlocked ? 'O‘YNASH' : 'YOPIQ'}</button></div>`;
    el.querySelector('button').addEventListener('click', () => { play('click'); startLevel(i); });
    list.appendChild(el);
  });
}
function renderBoard() {
  const box = $('boardList'); box.innerHTML = '';
  LEVELS.forEach((lv, i) => {
    box.insertAdjacentHTML('beforeend', `<div class="board-level" style="--c:${lv.color};color:${lv.color}">${lv.n}-DARAJA: ${lv.title}</div>`);
    const rows = progress.board[i] || [];
    if (!rows.length) { box.insertAdjacentHTML('beforeend', '<div class="board-empty">Hali natija yo‘q</div>'); return; }
    rows.forEach((r, k) => box.insertAdjacentHTML('beforeend',
      `<div class="board-row ${k === 0 ? 'first' : ''}"><span>${k + 1}. ${r.score} ball ${'★'.repeat(r.stars)}</span><span style="color:var(--muted)">${r.date}</span></div>`));
  });
}
function bindSeg(id, key, after) {
  const seg = $(id);
  seg.querySelectorAll('button').forEach(b => b.addEventListener('click', () => {
    settings[key] = +b.dataset.v; saveSettings(); play('click'); markSeg(id, settings[key]); after && after();
  }));
}
const markSeg = (id, v) => $(id).querySelectorAll('button').forEach(b => b.classList.toggle('on', +b.dataset.v === v));
function renderSettings() {
  $('setSound').checked = settings.sound; $('setVolume').value = settings.volume; $('setVibration').checked = settings.vibration;
  $('setHints').checked = settings.hints; $('setUnlock').checked = settings.unlock;
  markSeg('setAim', settings.aim); markSeg('setSize', settings.size); markSeg('setMode', settings.mode);
}
function initMenus() {
  document.querySelectorAll('[data-go]').forEach(b => b.addEventListener('click', () => { unlockAudio(); play('click'); show(b.dataset.go); }));
  $('settingsBack').addEventListener('click', () => { play('click'); show(mode === 'menu' ? 'menu' : 'game'); if (mode !== 'menu') $('pausePanel').classList.remove('hidden'); });
  const bindCheck = (id, key) => $(id).addEventListener('change', e => { settings[key] = e.target.checked; saveSettings(); play('click'); });
  bindCheck('setSound', 'sound'); bindCheck('setVibration', 'vibration'); bindCheck('setHints', 'hints'); bindCheck('setUnlock', 'unlock');
  $('setVolume').addEventListener('input', e => { settings.volume = +e.target.value; saveSettings(); });
  bindSeg('setAim', 'aim', updateCrosshair); bindSeg('setSize', 'size'); bindSeg('setMode', 'mode');
  bindSeg('placeSize', 'size', () => { reticle.userData.size = ARENA_SIZES[settings.size]; });
  $('resetBtn').addEventListener('click', () => { progress = freshProgress(); saveProgress(); toast('Natijalar tozalandi'); });
  document.querySelectorAll('[data-exit]').forEach(b => b.addEventListener('click', () => { play('click'); exitToMenu(); }));
  $('placeBtn').addEventListener('click', () => { if (mode === 'ar') placeArenaAR(); });
  $('startBtn').addEventListener('click', () => { play('click'); startGame(); });
  $('moveBtn').addEventListener('click', () => { play('click'); reposition(); });
  $('moveBtn2').addEventListener('click', () => { play('click'); reposition(); });
  $('pauseBtn').addEventListener('click', () => { play('click'); pause(); });
  $('resumeBtn').addEventListener('click', () => { play('click'); resume(); });
  $('restartBtn').addEventListener('click', () => { play('click'); startGame(); });
  $('restartBtn2').addEventListener('click', () => { play('click'); startGame(); });
  $('retryBtn').addEventListener('click', () => { play('click'); startGame(); });
  $('nextBtn').addEventListener('click', () => { play('click'); nextLevel(); });
  $('photoBtn').addEventListener('click', () => { wantShot = true; });
  $('photoBtn2').addEventListener('click', () => { wantShot = true; });
  // Taps on UI panels must not count as AR "select" (shots/placement).
  document.querySelectorAll('.xr-block, .overlay').forEach(el => el.addEventListener('beforexrselect', e => e.preventDefault()));
}

// ======================================================================= modes: AR and 3D
async function detectAR() {
  const badge = $('arBadge');
  try {
    arSupported = !!(navigator.xr && await navigator.xr.isSessionSupported('immersive-ar'));
  } catch { arSupported = false; }
  badge.className = 'badge ' + (arSupported ? 'ok' : 'no');
  badge.textContent = arSupported ? '✓ AR qo‘llab-quvvatlanadi (kamera rejimi)' : 'Bu qurilmada AR yo‘q – o‘yin 3D rejimda ishlaydi';
}

function startLevel(i) {
  unlockAudio();
  levelIdx = i; L = LEVELS[i];
  if (settings.mode === 0 && arSupported) startAR();   // requestSession must run inside the click gesture
  else start3D();
}

function startAR() {
  const overlay = $('app');
  navigator.xr.requestSession('immersive-ar', {
    requiredFeatures: ['hit-test'],
    optionalFeatures: ['dom-overlay', 'local-floor'],
    domOverlay: { root: overlay },
  }).then(async session => {
    xrSession = session;
    mode = 'ar';
    renderer.xr.setReferenceSpaceType('local');
    await renderer.xr.setSession(session);
    viewerSpace = await session.requestReferenceSpace('viewer');
    hitSource = await session.requestHitTestSource({ space: viewerSpace });
    session.addEventListener('select', onXRSelect);
    session.addEventListener('end', onXREnd);
    scene.background = null;
    world3D.visible = false;
    show('game');
    arena.visible = false;
    clearLevel();
    reticle.userData.size = ARENA_SIZES[settings.size];
    setState('scan');
  }).catch(err => {
    console.warn('AR session failed', err);
    toast('AR ishga tushmadi – 3D rejimda davom etamiz');
    start3D();
  });
}

function onXREnd() {
  hitSource = null; viewerSpace = null; xrSession = null;
  reticle.visible = false;
  if (mode === 'ar') { mode = 'menu'; finishExit(); }
}

let orbit = { yaw: 0, pitch: 0.55, dist: 2.3 }, gyroBase = null, gyro = null;
function start3D() {
  mode = '3d';
  scene.background = BG;
  world3D.visible = true;
  show('game');
  arena.visible = true;
  arena.position.set(0, 0, 0); arena.quaternion.identity(); arena.scale.setScalar(1);
  orbit = { yaw: 0, pitch: 0.55, dist: 2.3 };
  enableGyro();
  clearLevel();
  setState('brief');
  $('modeBanner').textContent = arSupported ? '3D rejim (sozlamalarda AR rejimini tanlash mumkin)' : '3D rejim: bu qurilmada AR yo‘q. Haqiqiy AR uchun ARCore’li Android telefonda Chrome’da oching.';
  $('modeBanner').classList.remove('hidden');
}

function enableGyro() {
  gyroBase = null;
  const attach = () => window.addEventListener('deviceorientation', e => {
    if (e.alpha === null) return;
    if (!gyroBase) gyroBase = { a: e.alpha, b: e.beta };
    gyro = { a: e.alpha - gyroBase.a, b: e.beta - gyroBase.b };
  });
  if (typeof DeviceOrientationEvent !== 'undefined' && typeof DeviceOrientationEvent.requestPermission === 'function')
    DeviceOrientationEvent.requestPermission().then(r => { if (r === 'granted') attach(); }).catch(() => {});
  else attach();
}

function exitToMenu() {
  if (xrSession) { xrSession.end(); return; } // onXREnd finishes
  mode = 'menu';
  finishExit();
}
function finishExit() {
  clearLevel();
  arena.visible = false; world3D.visible = false; reticle.visible = false;
  scene.background = BG;
  state = 'idle';
  hideGamePanels();
  $('modeBanner').classList.add('hidden');
  camera.position.set(0, 1.25, 2.5); camera.lookAt(0, 0.15, 0);
  show('menu');
}

// ======================================================================= state machine
function hideGamePanels() {
  ['hud', 'scanPanel', 'placePanel', 'briefPanel', 'pausePanel', 'resultPanel', 'countdown'].forEach(id => $(id).classList.add('hidden'));
}
function setState(s) {
  state = s;
  hideGamePanels();
  if (s === 'scan') $('scanPanel').classList.remove('hidden');
  if (s === 'place') { $('placePanel').classList.remove('hidden'); markSeg('placeSize', settings.size); }
  if (s === 'brief') showBrief();
  if (s === 'countdown' || s === 'play' || s === 'pause') $('hud').classList.remove('hidden');
  if (s === 'pause') $('pausePanel').classList.remove('hidden');
  if (s === 'won' || s === 'lost') { $('hud').classList.remove('hidden'); showResult(); }
  updateCrosshair();
}
function showBrief() {
  $('briefPanel').classList.remove('hidden');
  $('briefLevel').textContent = `DARAJA ${L.n} / ${LEVELS.length}`;
  $('briefTitle').textContent = L.title; $('briefTitle').style.color = L.color;
  $('briefTag').textContent = L.tag;
  $('briefStats').textContent = `VAQT ${L.time} s  |  HAYOT ${L.lives}  |  REKORD ${progress.best[levelIdx] || 0}`;
  $('briefObj').textContent = 'MAQSAD: ' + objectiveText(L);
  $('briefRules').textContent = rulesText(L);
}
function updateCrosshair() { $('crosshair').classList.toggle('hidden', !(state === 'play' || state === 'countdown')); }

function placeArenaAR() {
  if (state !== 'place' || !reticle.visible) return;
  const pos = new THREE.Vector3().setFromMatrixPosition(reticle.matrix);
  const xrCam = renderer.xr.getCamera();
  const camPos = new THREE.Vector3().setFromMatrixPosition(xrCam.matrixWorld);
  arena.position.copy(pos);
  arena.rotation.set(0, Math.atan2(camPos.x - pos.x, camPos.z - pos.z), 0); // arena front (+Z) faces the player
  arena.scale.setScalar(ARENA_SIZES[settings.size]);
  arena.visible = true;
  reticle.visible = false;
  popIn(arena.children[0], 0);
  play('place'); vibrate(40);
  setState('brief');
}
function reposition() {
  if (mode === 'ar') { clearLevel(); arena.visible = false; setState('scan'); }
  else { clearLevel(); setState('brief'); }
}
function pause() { if (state === 'play') setState('pause'); }
function resume() { if (state === 'pause') setState('play'); }
document.addEventListener('visibilitychange', () => { if (document.hidden) pause(); });
function nextLevel() {
  if (levelIdx + 1 >= LEVELS.length) { exitToMenu(); return; }
  levelIdx++; L = LEVELS[levelIdx];
  clearLevel();
  setState('brief');
}

// ======================================================================= level content
function clearLevel() {
  for (const e of entities) content.remove(e.obj);
  for (const p of projectiles) fxGroup.remove(p.mesh);
  for (const p of particles) fxGroup.remove(p.mesh);
  for (const f of floaters) fxGroup.remove(f.sprite);
  entities = []; projectiles = []; particles = []; floaters = [];
}

function addEntity(kind, obj, x, y, z, yawDeg = 0, scale = 1, extra = {}) {
  obj.position.set(x, y, z);
  obj.rotation.y = THREE.MathUtils.degToRad(yawDeg);
  obj.scale.setScalar(scale);
  content.add(obj);
  const e = Object.assign({ kind, obj, alive: true, armor: 0, body: null, supportedBy: [], baseScale: scale }, extra);
  entities.push(e);
  return e;
}

function spawnLevel() {
  clearLevel();
  attempt++;
  seed = L.n * 7919 + attempt * 104729;
  const occupied = [[0, 0]];
  const spot = (rMin, rMax, minD) => {
    for (let k = 0; k < 60; k++) {
      const a = rnd() * Math.PI * 2, r = rMin + (rMax - rMin) * Math.sqrt(rnd());
      const p = [Math.cos(a) * r, Math.sin(a) * r];
      if (occupied.every(o => (o[0] - p[0]) ** 2 + (o[1] - p[1]) ** 2 >= minD * minD)) { occupied.push(p); return p; }
    }
    return null;
  };
  const jitter = d => (rnd() * 2 - 1) * d;
  let delay = 0;
  const pop = e => { popIn(e.obj, delay); delay += 0.04; return e; };

  pop(addEntity('core', M.energyCore(), 0, FLOOR_Y, 0, 0, 1.2));
  for (let i = 0; i < L.walls; i++) {
    const a = THREE.MathUtils.degToRad(60 + i * 30), x = Math.cos(a) * 0.5, z = Math.sin(a) * 0.5;
    pop(addEntity('wall', M.wall(), x, FLOOR_Y, z, THREE.MathUtils.radToDeg(Math.atan2(x, z))));
    occupied.push([x, z]);
  }
  for (let i = 0; i < L.castles; i++) { const p = spot(0.5, 0.8, 0.3); if (p) buildCastle(p[0], p[1], jitter(25), L.n >= 3 ? 2 : 1); }
  for (let i = 0; i < L.staticT; i++) { const p = spot(0.35, 0.88, 0.2); if (p) pop(addEntity('target', M.target(), p[0], FLOOR_Y, p[1], jitter(35))); }
  for (let i = 0; i < L.movingT; i++) {
    const p = spot(0.3, 0.6, 0.2); if (!p) continue;
    const axis = rnd() < 0.5 ? new THREE.Vector3(1, 0, 0) : new THREE.Vector3(0.6, 0, 0.8);
    pop(addEntity('target', M.target(), p[0], FLOOR_Y, p[1], jitter(10), 1,
      { moving: true, mover: { origin: new THREE.Vector3(p[0], FLOOR_Y, p[1]), axis, amp: L.tAmp, freq: L.tSpeed * (0.8 + rnd() * 0.4), phase: rnd() * 6 } }));
  }
  for (let i = 0; i < L.walkers; i++) {
    const p = spot(0.35, 0.85, 0.18); if (!p) continue;
    const armored = i < L.armored;
    const e = pop(addEntity('creature', M.creature(armored), p[0], FLOOR_Y, p[1], jitter(40), 1.1, { armor: armored ? 1 : 0 }));
    e.walker = { speed: L.cSpeed, goal: null, idle: rnd() * 1.5, phase: rnd() * 6 };
  }
  for (let i = 0; i < L.bombs; i++) { const p = spot(0.3, 0.88, 0.18); if (p) pop(addEntity('bomb', M.bomb(), p[0], FLOOR_Y, p[1], jitter(180))); }
  for (let i = 0; i < L.coins; i++) { const p = spot(0.25, 0.9, 0.15); if (p) pop(addEntity('coin', M.coin(), p[0], FLOOR_Y + 0.12, p[1], 0, 1, { hitBoost: 1.5 })); }
  for (let i = 0; i < L.hearts; i++) { const p = spot(0.25, 0.9, 0.15); if (p) pop(addEntity('heart', M.heart(), p[0], FLOOR_Y + 0.15, p[1], 0, 1, { hitBoost: 1.5 })); }
  for (let i = 0; i < L.crates; i++) {
    const p = spot(0.3, 0.85, 0.2); if (!p) continue;
    const h = rnd() < 0.4 ? 2 : 1, yaw = jitter(25);
    let below = null;
    for (let k = 0; k < h; k++) {
      const e = addEntity('crate', M.crate(), p[0], FLOOR_Y + k * 0.142, p[1], yaw);
      e.body = newBody(); if (below) e.supportedBy = [below]; below = e;
    }
  }
  targetsNeed = entities.filter(e => e.kind === 'target').length;
  charsNeed = entities.filter(e => e.kind === 'creature').length;
}

function newBody() { return { dynamic: false, vel: new THREE.Vector3(), ang: new THREE.Vector3(), rest: 0 }; }

/** Angry Birds-style castle: two crate pillars, a plank and a creature standing on top. */
function buildCastle(x, z, yawDeg, height) {
  const yaw = THREE.MathUtils.degToRad(yawDeg);
  const rx = Math.cos(yaw), rz = -Math.sin(yaw); // local +X of the castle
  const pillarTops = [];
  for (const side of [-1, 1]) {
    let below = null;
    for (let k = 0; k < height; k++) {
      const e = addEntity('crate', M.crate(), x + rx * 0.1 * side, FLOOR_Y + k * 0.142, z + rz * 0.1 * side, yawDeg);
      e.body = newBody(); if (below) e.supportedBy = [below]; below = e;
    }
    pillarTops.push(below);
  }
  const plankY = FLOOR_Y + height * 0.142 + 0.002;
  const plank = addEntity('crate', M.plank(), x, plankY, z, yawDeg);
  plank.body = newBody(); plank.supportedBy = pillarTops;
  const c = addEntity('creature', M.creature(false), x, plankY + 0.031, z, yawDeg);
  c.body = newBody(); c.supportedBy = [plank]; c.castle = true; c.startY = c.obj.position.y;
}

function spawnDrone() {
  const a = rnd() * Math.PI * 2, h = 0.32 + rnd() * 0.2;
  const e = addEntity('drone', M.drone(), Math.cos(a) * 1.15, h, Math.sin(a) * 1.15, 0, 1.25, { hitBoost: 1.3, wobble: rnd() * 10 });
  popIn(e.obj, 0);
}

// ======================================================================= game flow
function startGame() {
  score = 0; shots = 0; hits = 0; combo = 0; coins = 0; targetsDone = 0; charsDone = 0; dronesDone = 0;
  lives = L.lives; timeLeft = L.time; droneTimer = 2.5; result = null;
  spawnLevel();
  setState('countdown');
  let n = 3;
  const cd = $('countdown');
  const tick = () => {
    if (state !== 'countdown') return;
    cd.classList.remove('hidden', 'go'); void cd.offsetWidth; cd.classList.add('go');
    if (n > 0) { cd.textContent = n; play('countdown'); n--; setTimeout(tick, 800); }
    else {
      cd.textContent = 'OLG‘A!'; play('go');
      setState('play'); hintTimer = settings.hints ? 4 : 0;
      cd.classList.remove('hidden'); setTimeout(() => cd.classList.add('hidden'), 600);
    }
  };
  tick();
}

function win() {
  const timeBonus = Math.round(timeLeft) * 10, livesBonus = lives * 100;
  score += timeBonus + livesBonus;
  const stars = 1 + (lives >= L.lives ? 1 : 0) + (timeLeft >= L.time * 0.3 ? 1 : 0);
  finish(true, 'Barcha vazifalar bajarildi!', stars, timeBonus, livesBonus);
  play('victory'); vibrate(80);
}
function lose(reason) { finish(false, reason, 0, 0, 0); play('defeat'); vibrate(300); }
function finish(won, reason, stars, timeBonus, livesBonus) {
  const newBest = score > (progress.best[levelIdx] || 0);
  if (newBest) progress.best[levelIdx] = score;
  if (won) { progress.done[levelIdx] = true; progress.stars[levelIdx] = Math.max(progress.stars[levelIdx] || 0, stars); }
  let rank = 0;
  if (score > 0) {
    const board = progress.board[levelIdx] || (progress.board[levelIdx] = []);
    const d = new Date(); const date = `${String(d.getDate()).padStart(2, '0')}.${String(d.getMonth() + 1).padStart(2, '0')}.${d.getFullYear()}`;
    let idx = board.findIndex(r => score > r.score); if (idx < 0) idx = board.length;
    if (idx < 5) { board.splice(idx, 0, { score, stars, date }); board.length = Math.min(board.length, 5); rank = idx + 1; }
  }
  saveProgress();
  result = { won, reason, stars, timeBonus, livesBonus, newBest, rank };
  combo = 0; hudTimer = 0; hintTimer = 0; updateHud();
  setState(won ? 'won' : 'lost');
}
function showResult() {
  const r = result; if (!r) return;
  $('resultPanel').classList.remove('hidden');
  $('resTitle').textContent = r.won ? 'G‘ALABA!' : 'O‘YIN TUGADI';
  $('resTitle').style.color = r.won ? 'var(--yellow)' : 'var(--red)';
  $('resReason').textContent = r.won && levelIdx === LEVELS.length - 1 ? 'Siz barcha darajalarni yutdingiz!' : r.reason;
  $('resStars').querySelectorAll('i').forEach((s, k) => { s.classList.toggle('on', k < r.stars); s.style.animationDelay = (0.2 + k * 0.25) + 's'; });
  const acc = shots ? Math.round(100 * hits / shots) : 0;
  $('resStats').innerHTML = `<b style="font-size:20px">BALL ${score}</b> ${r.newBest ? '<span style="color:var(--green)">YANGI REKORD!</span>' : ''}<br>
    Rekord: ${progress.best[levelIdx]}${r.rank ? ` · Reytingda: ${r.rank}-o‘rin` : ''}<br>
    Nishonlar: ${targetsDone}/${targetsNeed} · Jonzotlar: ${charsDone}/${charsNeed}${L.drones ? ` · Dronlar: ${dronesDone}/${L.drones}` : ''}<br>
    Aniqlik: ${acc}% (${hits}/${shots} o‘q) · Tangalar: ${coins}<br>
    ${r.won ? `Vaqt bonusi: +${r.timeBonus} · Hayot bonusi: +${r.livesBonus}` : `Qolgan hayot: ${Math.max(0, lives)}`}`;
  $('nextBtn').classList.toggle('hidden', !(r.won && levelIdx + 1 < LEVELS.length));
}
function checkWin() { if (targetsDone >= targetsNeed && charsDone >= charsNeed && dronesDone >= L.drones) win(); }
function loseLife(reason) {
  lives--; combo = 0;
  play('lifelost'); vibrate(250); flash(); toast(reason);
  if (lives <= 0) lose('HAYOTLAR TUGADI');
}
const multiplier = () => 1 + Math.min(Math.max(combo - 1, 0), 4) * 0.25;
function addScore(base, at, color) {
  const pts = Math.round(base * multiplier());
  score += pts;
  floatText(at, `+${pts}`, color);
}

// ======================================================================= shooting & collisions
/** Fires from a world-space ray. In crosshair mode the caller passes the camera centre ray. */
function fireWorldRay(origin, dir) {
  if (state !== 'play') return;
  const now = performance.now();
  if (now - lastFire < 200) return;
  lastFire = now; shots++;
  arena.updateMatrixWorld();
  const o = arena.worldToLocal(origin.clone());
  const d = arena.worldToLocal(origin.clone().add(dir)).sub(o).normalize();
  const start = o.clone().addScaledVector(d, 0.06);
  // aim point: first entity or the arena floor along the ray
  let best = Infinity;
  for (const e of entities) {
    if (!e.alive || e.kind === 'fx') continue;
    const c = hitCenter(e, tmpV), r = hitRadius(e);
    const t = raySphere(o, d, c, r); if (t !== null && t < best) best = t;
  }
  if (d.y < -1e-4) { const t = (FLOOR_Y - o.y) / d.y; if (t > 0 && t < best) best = t; }
  const aim = best < Infinity ? o.clone().addScaledVector(d, best) : o.clone().addScaledVector(d, 4);
  const speed = 6, g = 2.5;
  const to = aim.clone().sub(start);
  const t = Math.max(0.05, to.length() / speed);
  const vel = to.divideScalar(t).add(new THREE.Vector3(0, 0.5 * g * t, 0));
  const mesh = M.projectileMesh(); mesh.scale.setScalar(0.05); mesh.position.copy(start);
  fxGroup.add(mesh);
  projectiles.push({ mesh, vel, g, life: 3, r: 0.025 });
  play('shoot'); vibrate(15);
  const ch = $('crosshair'); ch.classList.add('fire'); setTimeout(() => ch.classList.remove('fire'), 110);
}
function hitCenter(e, out) {
  const ud = e.obj.userData;
  return out.copy(ud.hitC).multiplyScalar(e.obj.scale.x).applyQuaternion(e.obj.quaternion).add(e.obj.position);
}
const hitRadius = e => e.obj.userData.hitR * e.obj.scale.x * (e.hitBoost || 1);
function raySphere(o, d, c, r) {
  const ox = o.x - c.x, oy = o.y - c.y, oz = o.z - c.z;
  const b = ox * d.x + oy * d.y + oz * d.z, cc = ox * ox + oy * oy + oz * oz - r * r;
  const disc = b * b - cc; if (disc < 0) return null;
  const t = -b - Math.sqrt(disc); return t >= 0 ? t : (cc < 0 ? 0 : null);
}
/** First intersection of segment p0→p1 with a sphere, as a fraction 0..1, or null. */
function segSphere(p0, p1, c, r) {
  tmpV2.subVectors(p1, p0); const len = tmpV2.length(); if (len < 1e-6) return null;
  const dir = tmpV2.divideScalar(len);
  const t = raySphere(p0, dir, c, r);
  return t !== null && t <= len ? t / len : null;
}

function updateProjectiles(dt) {
  for (let i = projectiles.length - 1; i >= 0; i--) {
    const p = projectiles[i];
    p.vel.y -= p.g * dt;
    const p0 = p.mesh.position.clone();
    const p1 = p0.clone().addScaledVector(p.vel, dt);
    let hitE = null, hitT = 1;
    for (const e of entities) {
      if (!e.alive) continue;
      const t = segSphere(p0, p1, hitCenter(e, tmpV), hitRadius(e) + p.r);
      if (t !== null && t < hitT) { hitT = t; hitE = e; }
    }
    const pos = p0.clone().lerp(p1, hitT);
    let done = false;
    if (hitE) { onHit(hitE, pos, p.vel.clone().normalize()); done = true; }
    else if (p1.y < FLOOR_Y && Math.hypot(p1.x, p1.z) < 1.02) { burst(new THREE.Vector3(p1.x, FLOOR_Y, p1.z), 0xff9e1c, 8, 0.4); missed(); done = true; }
    else { p.mesh.position.copy(p1); p.life -= dt; if (p.life <= 0 || p1.y < -2) { missed(); done = true; } }
    if (done) { fxGroup.remove(p.mesh); projectiles.splice(i, 1); }
  }
}
function missed() { combo = 0; }

function onHit(e, at, dir) {
  switch (e.kind) {
    case 'target':
      kill(e); combo++; hits++; targetsDone++;
      burst(at, e.moving ? 0xffc72e : 0xeb2833, 30, 1);
      addScore(e.moving ? 150 : 100, at, e.moving ? '#ffc72e' : '#40e680');
      play('hit', 1 + Math.min(combo, 6) * 0.05); vibrate(25); checkWin(); break;
    case 'creature':
      if (e.armor > 0) {
        e.armor--; hits++;
        const helmet = e.obj.userData.helmet;
        if (helmet) { const w = new THREE.Vector3(); helmet.getWorldPosition(w); helmet.removeFromParent(); fxGroup.add(helmet); fxGroup.worldToLocal(w); helmet.position.copy(w); helmet.scale.setScalar(e.obj.scale.x); particles.push({ mesh: helmet, vel: dir.clone().multiplyScalar(0.8).add(new THREE.Vector3(0, 1.4, 0)), life: 1.1, spin: true, keepScale: true }); e.obj.userData.helmet = null; }
        burst(at, 0xc8d0e0, 16, 0.8); score += 25; floatText(at, 'ZIRH!', '#d0d8ff'); play('block'); break;
      }
      if (e.body) { e.body.dynamic = true; e.body.vel.addScaledVector(dir, 1.2); }
      hits++; defeatCreature(e, at, false); break;
    case 'drone':
      kill(e, true); combo++; hits++; dronesDone = Math.min(dronesDone + 1, L.drones);
      burst(at, 0xff409e, 40, 1.4); addScore(200, at, '#ff7ac4'); play('explosion'); vibrate(35); checkWin(); break;
    case 'bomb':
      kill(e, true); combo = 0;
      explosion(e.obj.position.clone().add(new THREE.Vector3(0, 0.06, 0)));
      loseLife('BUM! Bombaga tegdingiz'); break;
    case 'coin':
      kill(e); hits++; coins++; timeLeft += 3;
      burst(at, 0xffc72e, 20, 0.8); addScore(50, at, '#ffc72e'); floatText(at.clone().add(new THREE.Vector3(0, 0.12, 0)), '+3s', '#2ec4b6'); play('coin'); break;
    case 'heart':
      kill(e); hits++; lives = Math.min(lives + 1, 5);
      burst(at, 0xff3359, 24, 0.8); floatText(at, '+1 HAYOT', '#ff6680'); play('powerup'); toast('Qo‘shimcha hayot!'); break;
    case 'crate':
      knock(e, dir.clone().multiplyScalar(1.4).add(new THREE.Vector3(0, 0.6, 0)));
      burst(at, 0xa7703b, 12, 0.6); play('block'); combo = 0; break;
    default: // wall, core
      burst(at, 0x2ec4b6, 10, 0.5); play('block'); combo = 0;
  }
}
function defeatCreature(e, at, fell) {
  if (!e.alive) return;
  kill(e); combo++; charsDone++;
  burst(at, 0x54c74d, 36, 1.2);
  addScore(fell ? 200 : 150, at, '#7dff6a');
  play(fell ? 'explosion' : 'creature'); vibrate(30);
  if (fell) toast('Jonzot qal’adan yiqildi!');
  checkWin();
}
function kill(e, instant = false) {
  e.alive = false;
  if (instant) { content.remove(e.obj); return; }
  e.dying = 0.3;
}
function knock(e, impulse) {
  if (!e.body) return;
  e.body.dynamic = true; e.body.rest = 0;
  e.body.vel.add(impulse);
  e.body.ang.set((rnd() - 0.5) * 8, (rnd() - 0.5) * 6, (rnd() - 0.5) * 8);
}
function explosion(p) {
  burst(p, 0xff8c1a, 60, 2.2); burst(p, 0xffe066, 30, 1.2);
  const s = new THREE.Mesh(new THREE.SphereGeometry(0.5, 16, 12), new THREE.MeshBasicMaterial({ color: 0xffb033, transparent: true, opacity: 0.6 }));
  s.position.copy(p); fxGroup.add(s);
  particles.push({ mesh: s, grow: 0.5, life: 0.35, max: 0.35 });
  play('explosion');
  for (const e of entities) {
    if (!e.alive || !e.body) continue;
    const d = e.obj.position.clone().sub(p); const dist = d.length();
    if (dist < 0.45) { d.y = Math.max(d.y, 0.2); knock(e, d.normalize().multiplyScalar(2.2 * (1 - dist / 0.45) + 0.4)); }
  }
}

// ======================================================================= simulation
const clock = new THREE.Timer();
function update(dt, t) {
  // ambient animations (always)
  for (const e of entities) {
    const ud = e.obj.userData;
    if (ud.spin) ud.spin.rotation.y += dt * 3;
    if (ud.rotors) ud.rotors.forEach((r, i) => r.rotation.y += dt * (25 + i));
    if (ud.spark) ud.spark.scale.setScalar(0.024 * (0.7 + Math.random() * 0.6));
    if (ud.crystal) { ud.crystal.rotation.y += dt; ud.crystal.position.y = 0.16 + Math.sin(t * 2) * 0.012; ud.ring.rotation.z += dt * 1.5; }
    if (e.dying !== undefined) {
      e.dying -= dt;
      const k = Math.max(0, e.dying / 0.3);
      e.obj.scale.setScalar(e.baseScale * k); e.obj.rotation.y += dt * 12;
      if (e.dying <= 0) { content.remove(e.obj); e.dying = undefined; }
    }
  }
  if (state === 'play') {
    timeLeft -= dt;
    if (timeLeft <= 0) { timeLeft = 0; lose('VAQT TUGADI!'); }
    if (L.drones) {
      const alive = entities.filter(e => e.kind === 'drone' && e.alive).length;
      droneTimer -= dt;
      if (droneTimer <= 0 && alive < L.maxDrones && alive < L.drones - dronesDone) { spawnDrone(); droneTimer = L.dInterval; }
    }
    for (const e of entities) {
      if (!e.alive) continue;
      if (e.mover) { const m = e.mover; e.obj.position.copy(m.origin).addScaledVector(m.axis, Math.sin(t * m.freq * Math.PI * 2 + m.phase) * m.amp); e.obj.userData.visual.position.y = Math.sin(t * 2.5 + m.phase) * 0.03; }
      if (e.walker) updateWalker(e, dt, t);
      if (e.kind === 'drone') updateDrone(e, dt, t);
    }
    if (hintTimer > 0) hintTimer -= dt;
  } else if (state !== 'pause') {
    for (const e of entities) if (e.walker && e.alive) idlePose(e, t);
  }
  if (state === 'play' || state === 'countdown' || state === 'won' || state === 'lost') updateBodies(dt);
  if (state !== 'pause') { updateProjectiles(dt); updateParticles(dt); }
  if (state === 'play' || state === 'pause' || state === 'countdown') updateHud();
}

function updateWalker(e, dt, t) {
  const w = e.walker, p = e.obj.position;
  if (w.idle > 0) { w.idle -= dt; idlePose(e, t); if (w.idle <= 0) w.goal = null; return; }
  if (!w.goal) { const a = rnd() * Math.PI * 2, r = 0.32 + rnd() * 0.5; w.goal = new THREE.Vector3(Math.cos(a) * r, p.y, Math.sin(a) * r); }
  const to = w.goal.clone().sub(p); to.y = 0;
  const d = to.length();
  if (d < 0.03) { w.idle = 0.6 + rnd() * 1.2; return; }
  to.divideScalar(d);
  p.addScaledVector(to, Math.min(d, w.speed * dt));
  const yaw = Math.atan2(to.x, to.z);
  e.obj.rotation.y += Math.atan2(Math.sin(yaw - e.obj.rotation.y), Math.cos(yaw - e.obj.rotation.y)) * Math.min(1, dt * 8);
  const ph = t * 9 + w.phase, l = e.obj.userData.limbs;
  l.legL.rotation.x = Math.sin(ph) * 0.6; l.legR.rotation.x = -Math.sin(ph) * 0.6;
  l.armL.rotation.x = -Math.sin(ph) * 0.5; l.armR.rotation.x = Math.sin(ph) * 0.5;
  e.obj.userData.visual.position.y = Math.abs(Math.sin(ph)) * 0.012;
}
function idlePose(e, t) {
  const l = e.obj.userData.limbs; if (!l) return;
  l.legL.rotation.x = l.legR.rotation.x = 0;
  l.armR.rotation.x = -1.6 - Math.sin(t * 4) * 0.6;
  l.armL.rotation.x = Math.sin(t * 2) * 0.2;
}
function updateDrone(e, dt, t) {
  const p = e.obj.position;
  const to = CORE.clone().sub(p); const d = to.length();
  if (d < 0.16) {
    kill(e, true); explosion(p.clone()); loseLife('Dron kristallga yetib keldi!');
    return;
  }
  to.divideScalar(d);
  const side = new THREE.Vector3(-to.z, 0, to.x).multiplyScalar(Math.sin((t + e.wobble) * 2.2) * 0.35);
  p.addScaledVector(to.clone().add(side).normalize(), L.dSpeed * dt);
  e.obj.rotation.y = Math.atan2(to.x, to.z);
  e.obj.userData.visual.position.y = Math.sin(t * 4 + e.wobble) * 0.015;
}

function updateBodies(dt) {
  const G = 3;
  for (const e of entities) {
    if (!e.alive || !e.body) continue;
    const b = e.body;
    if (!b.dynamic) {
      // unsupported objects start falling (castle collapse)
      if (e.supportedBy.length && e.supportedBy.some(s => !s.alive || (s.body && s.body.dynamic && s.body.rest < 1))) {
        b.dynamic = true; b.ang.set((rnd() - 0.5) * 3, 0, (rnd() - 0.5) * 3); b.vel.set((rnd() - 0.5) * 0.3, 0, (rnd() - 0.5) * 0.3);
      }
      continue;
    }
    const p = e.obj.position;
    b.vel.y -= G * dt;
    p.addScaledVector(b.vel, dt);
    e.obj.rotation.x += b.ang.x * dt; e.obj.rotation.z += b.ang.z * dt; e.obj.rotation.y += b.ang.y * dt;
    const onPlatform = Math.hypot(p.x, p.z) < 1.0;
    if (onPlatform && p.y < FLOOR_Y) {
      p.y = FLOOR_Y;
      b.vel.y = Math.abs(b.vel.y) > 0.3 ? -b.vel.y * 0.25 : 0;
      b.vel.x *= 0.8; b.vel.z *= 0.8; b.ang.multiplyScalar(0.7);
      if (b.vel.lengthSq() < 0.002) {
        b.rest += dt;
        // settle flat on a face
        const snap = v => Math.round(v / (Math.PI / 2)) * (Math.PI / 2);
        e.obj.rotation.x += (snap(e.obj.rotation.x) - e.obj.rotation.x) * Math.min(1, dt * 6);
        e.obj.rotation.z += (snap(e.obj.rotation.z) - e.obj.rotation.z) * Math.min(1, dt * 6);
      }
    }
    if (p.y < -1.5) { e.alive = false; content.remove(e.obj); }
    if (e.castle && e.alive && state === 'play' && p.y < e.startY - 0.07) defeatCreature(e, p.clone().add(new THREE.Vector3(0, 0.12, 0)), true);
  }
}

// ======================================================================= effects
const fxGeo = new THREE.BoxGeometry(1, 1, 1);
const fxMats = new Map();
function burst(at, color, count, speed) {
  if (!fxMats.has(color)) fxMats.set(color, new THREE.MeshBasicMaterial({ color }));
  const mat = fxMats.get(color);
  for (let i = 0; i < count; i++) {
    const m = new THREE.Mesh(fxGeo, mat);
    m.position.copy(at); m.scale.setScalar(0.015 + Math.random() * 0.02);
    const v = new THREE.Vector3(Math.random() - 0.5, Math.random() * 0.8, Math.random() - 0.5).normalize().multiplyScalar((0.3 + Math.random()) * speed);
    fxGroup.add(m);
    particles.push({ mesh: m, vel: v, life: 0.35 + Math.random() * 0.4, g: 2, s0: m.scale.x });
  }
}
function updateParticles(dt) {
  for (let i = particles.length - 1; i >= 0; i--) {
    const p = particles[i];
    p.life -= dt;
    if (p.grow) { const k = 1 - p.life / p.max; p.mesh.scale.setScalar(p.grow * (0.2 + Math.sqrt(Math.max(0, k)) * 0.8)); p.mesh.material.opacity = 0.6 * (1 - k); }
    else {
      if (p.vel) { p.vel.y -= (p.g || 3) * dt; p.mesh.position.addScaledVector(p.vel, dt); }
      if (p.spin) { p.mesh.rotation.x += dt * 7; p.mesh.rotation.y += dt * 5; }
      if (!p.keepScale && p.s0) p.mesh.scale.setScalar(p.s0 * Math.max(0.1, p.life * 2));
    }
    if (p.life <= 0) { fxGroup.remove(p.mesh); particles.splice(i, 1); }
  }
  for (let i = floaters.length - 1; i >= 0; i--) {
    const f = floaters[i];
    f.life -= dt; f.sprite.position.y += dt * 0.25; f.sprite.material.opacity = Math.min(1, f.life * 1.5);
    if (f.life <= 0) { fxGroup.remove(f.sprite); f.sprite.material.map.dispose(); f.sprite.material.dispose(); floaters.splice(i, 1); }
  }
}
function floatText(at, text, color) {
  const s = M.textSprite(text, color);
  s.position.copy(at).add(new THREE.Vector3(0, 0.1, 0));
  fxGroup.add(s);
  floaters.push({ sprite: s, life: 0.9 });
}
function popIn(obj, delay) { obj.userData.pop = { t: -delay, base: obj.scale.x }; obj.scale.setScalar(0.0001); pops.push(obj); }
const pops = [];
function updatePops(dt) {
  for (let i = pops.length - 1; i >= 0; i--) {
    const o = pops[i], p = o.userData.pop;
    p.t += dt;
    const k = Math.min(1, Math.max(0, p.t / 0.35));
    const s = k < 0.7 ? k / 0.7 * 1.15 : 1.15 - (k - 0.7) / 0.3 * 0.15;
    o.scale.setScalar(Math.max(0.0001, p.base * s));
    if (k >= 1) { o.scale.setScalar(p.base); pops.splice(i, 1); }
  }
}

// ======================================================================= HUD
let hudTimer = 0;
function updateHud() {
  hudTimer -= 1; if (hudTimer > 0) return; hudTimer = 4;
  $('hudScore').textContent = score;
  const tEl = $('hudTime'); tEl.textContent = Math.ceil(Math.max(0, timeLeft)); tEl.classList.toggle('warn', timeLeft <= 10);
  $('hudLives').textContent = lives > 0 ? '♥'.repeat(Math.min(lives, 5)) : '0';
  $('hudObj').textContent = `NISHON ${targetsDone}/${targetsNeed} · JONZOT ${charsDone}/${charsNeed}` + (L.drones ? ` · DRON ${dronesDone}/${L.drones}` : '');
  $('hudCombo').textContent = combo >= 2 ? `KOMBO ×${combo}` : '';
  $('hudHint').textContent = hintTimer > 0 ? (settings.aim === 1 ? 'Telefonni burib mo‘ljalga oling va ekranga teging' : (L.drones ? 'Teging va oting! Kristallni dronlardan himoya qiling' : 'Teging va oting! Qora bombaga tegmang')) : '';
}

// ======================================================================= input
function onXRSelect(ev) {
  if (state === 'place') { placeArenaAR(); return; }
  if (state !== 'play') return;
  const ref = renderer.xr.getReferenceSpace();
  let origin, dir;
  if (settings.aim === 1) {
    const cam = renderer.xr.getCamera();
    origin = new THREE.Vector3().setFromMatrixPosition(cam.matrixWorld);
    dir = new THREE.Vector3(0, 0, -1).applyQuaternion(tmpQ.setFromRotationMatrix(tmpM.extractRotation(cam.matrixWorld)));
  } else {
    const pose = ev.frame.getPose(ev.inputSource.targetRaySpace, ref);
    if (!pose) return;
    const p = pose.transform.position, o = pose.transform.orientation;
    origin = new THREE.Vector3(p.x, p.y, p.z);
    dir = new THREE.Vector3(0, 0, -1).applyQuaternion(new THREE.Quaternion(o.x, o.y, o.z, o.w));
  }
  fireWorldRay(origin, dir);
}

const ptr = { down: false, x: 0, y: 0, t: 0, moved: false };
canvas.addEventListener('pointerdown', e => { ptr.down = true; ptr.x = e.clientX; ptr.y = e.clientY; ptr.t = performance.now(); ptr.moved = false; });
canvas.addEventListener('pointermove', e => {
  if (!ptr.down || mode !== '3d') return;
  const dx = e.clientX - ptr.x, dy = e.clientY - ptr.y;
  if (Math.hypot(dx, dy) > 8) ptr.moved = true;
  if (ptr.moved) { orbit.yaw -= e.movementX * 0.006; orbit.pitch = THREE.MathUtils.clamp(orbit.pitch + e.movementY * 0.004, 0.12, 1.3); }
});
canvas.addEventListener('pointerup', e => {
  if (!ptr.down) return; ptr.down = false;
  if (mode !== '3d' || ptr.moved || performance.now() - ptr.t > 450) return;
  tap3D(e.clientX, e.clientY);
});
canvas.addEventListener('wheel', e => { if (mode === '3d') orbit.dist = THREE.MathUtils.clamp(orbit.dist + e.deltaY * 0.002, 1.2, 4); }, { passive: true });
function tap3D(x, y) {
  if (state !== 'play') return;
  const ndc = settings.aim === 1 ? new THREE.Vector2(0, 0) : new THREE.Vector2((x / window.innerWidth) * 2 - 1, -(y / window.innerHeight) * 2 + 1);
  const ray = new THREE.Raycaster(); ray.setFromCamera(ndc, camera);
  fireWorldRay(ray.ray.origin.clone(), ray.ray.direction.clone());
}
window.addEventListener('keydown', e => { if (e.key === 'Escape') { if (state === 'play') pause(); else if (state === 'pause') resume(); } });
window.addEventListener('resize', () => {
  if (renderer.xr.isPresenting) return;
  camera.aspect = window.innerWidth / window.innerHeight; camera.updateProjectionMatrix();
  renderer.setSize(window.innerWidth, window.innerHeight);
});

// ======================================================================= screenshot
const shotCam = new THREE.PerspectiveCamera();
shotCam.matrixAutoUpdate = false; shotCam.matrixWorldAutoUpdate = false;
function takeScreenshot() {
  const w = renderer.domElement.width, h = renderer.domElement.height;
  try {
    if (renderer.xr.isPresenting) {
      // Render the virtual layer once to the canvas with the current AR camera pose.
      const xrCam = renderer.xr.getCamera(); const c = xrCam.cameras && xrCam.cameras[0] ? xrCam.cameras[0] : xrCam;
      shotCam.projectionMatrix.copy(c.projectionMatrix); shotCam.projectionMatrixInverse.copy(c.projectionMatrixInverse);
      shotCam.matrixWorld.copy(c.matrixWorld); shotCam.matrixWorldInverse.copy(c.matrixWorldInverse);
      renderer.xr.enabled = false; renderer.setRenderTarget(null); renderer.render(scene, shotCam); renderer.xr.enabled = true;
    }
    const out = document.createElement('canvas'); out.width = w; out.height = h;
    const g = out.getContext('2d');
    if (renderer.xr.isPresenting) { const gr = g.createLinearGradient(0, 0, 0, h); gr.addColorStop(0, '#2b2148'); gr.addColorStop(1, '#120c24'); g.fillStyle = gr; g.fillRect(0, 0, w, h); }
    g.drawImage(renderer.domElement, 0, 0);
    g.fillStyle = 'rgba(18,12,36,.75)'; g.fillRect(0, h - h * 0.06, w, h * 0.06);
    g.fillStyle = '#ff9e1c'; g.font = `bold ${Math.round(h * 0.028)}px Arial`; g.textBaseline = 'middle';
    g.fillText(`AR Nishon Ovchisi · ${L.title} · Ball: ${score}`, w * 0.03, h - h * 0.03);
    out.toBlob(blob => {
      if (!blob) return;
      const a = document.createElement('a');
      const d = new Date(), pad = n => String(n).padStart(2, '0');
      a.download = `ar-nishon-ovchisi_${d.getFullYear()}${pad(d.getMonth() + 1)}${pad(d.getDate())}_${pad(d.getHours())}${pad(d.getMinutes())}${pad(d.getSeconds())}.png`;
      a.href = URL.createObjectURL(blob); document.body.appendChild(a); a.click(); a.remove();
      setTimeout(() => URL.revokeObjectURL(a.href), 4000);
    }, 'image/png');
    play('shutter');
    toast(mode === 'ar' ? 'Surat saqlandi (Yuklanmalar). Kamera fonini ham olish uchun telefon skrinshotidan foydalaning.' : 'Surat saqlandi (Yuklanmalar papkasi)', 3200);
  } catch (err) { console.warn(err); toast('Surat saqlanmadi'); renderer.xr.enabled = true; }
}

// ======================================================================= main loop
function loop(t, frame) {
  clock.update(t);
  const dt = Math.min(clock.getDelta(), 0.05);
  const time = t / 1000;
  if (frame && hitSource && (state === 'scan' || state === 'place')) {
    const results = frame.getHitTestResults(hitSource);
    if (results.length) {
      const pose = results[0].getPose(renderer.xr.getReferenceSpace());
      reticle.matrix.fromArray(pose.transform.matrix);
      const s = reticle.userData.size || 0.6;
      reticle.matrix.multiply(tmpM.makeScale(s, s, s));
      reticle.visible = true;
      if (state === 'scan') { setState('place'); play('click'); }
      $('placeHint').textContent = 'Halqani kerakli joyga qarating va ekranga teging';
    } else {
      reticle.visible = false;
      if (state === 'scan') $('scanStatus').textContent = 'Sirt qidirilmoqda… telefonni sekin harakatlantiring';
      else $('placeHint').textContent = 'Sirt yo‘qoldi – halqani polga qarating';
    }
  }
  if (mode === 'menu') {
    showcase.rotation.y += dt * 0.2;
    for (const c of showcase.userData.creatures) { const l = c.userData.limbs; l.armR.rotation.x = -1.6 - Math.sin(time * 4) * 0.6; }
    showcase.userData.drone.userData.rotors.forEach(r => r.rotation.y += dt * 25);
    showcase.userData.drone.position.y = 0.55 + Math.sin(time * 2) * 0.04;
    camera.position.set(0, 1.25, 2.5); camera.lookAt(0, 0.15, 0);
  } else if (mode === '3d') {
    let yaw = orbit.yaw, pitch = orbit.pitch;
    if (gyro && settings.aim === 1) { yaw += THREE.MathUtils.degToRad(gyro.a); pitch = THREE.MathUtils.clamp(pitch + THREE.MathUtils.degToRad(gyro.b) * 0.6, 0.12, 1.3); }
    camera.position.set(Math.sin(yaw) * Math.cos(pitch) * orbit.dist, Math.sin(pitch) * orbit.dist + 0.1, Math.cos(yaw) * Math.cos(pitch) * orbit.dist);
    camera.lookAt(0, 0.12, 0);
  }
  update(dt, time);
  updatePops(dt);
  renderer.render(scene, camera);
  if (wantShot) { wantShot = false; takeScreenshot(); }
}

// ======================================================================= boot
initMenus();
detectAR();
camera.position.set(0, 1.25, 2.5); camera.lookAt(0, 0.15, 0);
show('menu');
renderer.setAnimationLoop(loop);
// test hooks (used by the automated browser test; harmless for players)
let simT = 0;
window.__ano = {
  get state() { return state; }, get score() { return score; }, get lives() { return lives; },
  get counts() { return { targetsDone, targetsNeed, charsDone, charsNeed, dronesDone }; },
  entities: () => entities, arena, camera, fireWorldRay, startLevel, startGame, setTime: v => { timeLeft = v; }, win, lose,
  /** Runs the simulation for `sec` seconds in fixed 20 ms steps (deterministic test of physics, drones, timers). */
  step(sec) { for (let i = 0; i < sec / 0.02; i++) { simT += 0.02; update(0.02, simT); updatePops(0.02); } },
  /** Applies a projectile hit to an entity (as if a shot arrived from direction dir). */
  hit(e, dir) { shots++; onHit(e, e.obj.position.clone().add(new THREE.Vector3(0, 0.07, 0)), new THREE.Vector3(...dir).normalize()); },
};
