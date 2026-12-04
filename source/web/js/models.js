// AR Nishon Ovchisi – web version: procedural low-poly 3D models (three.js).
// Units: "arena units" (arena radius = 1). Origin at the base, +Y up, the front faces +Z (towards the player).
import * as THREE from '../lib/three.module.js';

const matCache = new Map();
const D = THREE.MathUtils.degToRad;

/** Cached lit material. */
export function lit(color, rough = 0.6, metal = 0) {
  const key = `L${color}-${rough}-${metal}`;
  if (!matCache.has(key)) matCache.set(key, new THREE.MeshStandardMaterial({ color, roughness: rough, metalness: metal }));
  return matCache.get(key);
}
/** Cached unlit ("glowing") material. */
export function glow(color, opacity = 1) {
  const key = `G${color}-${opacity}`;
  if (!matCache.has(key)) matCache.set(key, new THREE.MeshBasicMaterial({ color, transparent: opacity < 1, opacity, side: THREE.DoubleSide }));
  return matCache.get(key);
}

const GEO = {
  box: new THREE.BoxGeometry(1, 1, 1),
  sphere: new THREE.SphereGeometry(0.5, 18, 12),
  cyl: new THREE.CylinderGeometry(0.5, 0.5, 1, 24),
  cone: new THREE.ConeGeometry(0.5, 1, 16),
  capsule: new THREE.CapsuleGeometry(0.5, 1, 4, 10),
  octa: new THREE.OctahedronGeometry(0.5, 0),
};

function part(parent, geo, pos, scale, material, rotDeg = [0, 0, 0]) {
  const m = new THREE.Mesh(GEO[geo] || geo, material);
  m.position.set(pos[0], pos[1], pos[2]);
  m.scale.set(scale[0], scale[1], scale[2]);
  m.rotation.set(D(rotDeg[0]), D(rotDeg[1]), D(rotDeg[2]));
  m.castShadow = true;
  m.receiveShadow = true;
  parent.add(m);
  return m;
}

function root(name, hitRadius, hitCenterY) {
  const g = new THREE.Group();
  g.name = name;
  const visual = new THREE.Group();
  visual.name = 'visual';
  g.add(visual);
  g.userData.visual = visual;
  g.userData.hitR = hitRadius;
  g.userData.hitC = new THREE.Vector3(0, hitCenterY, 0);
  return g;
}

// ---------------------------------------------------------------- textures
function canvasTex(w, h, draw) {
  const c = document.createElement('canvas');
  c.width = w; c.height = h;
  draw(c.getContext('2d'), w, h);
  const t = new THREE.CanvasTexture(c);
  t.colorSpace = THREE.SRGBColorSpace;
  return t;
}
let crateMat = null;
function crateMaterial() {
  if (crateMat) return crateMat;
  const tex = canvasTex(128, 128, (g, w, h) => {
    g.fillStyle = '#a7703b'; g.fillRect(0, 0, w, h);
    g.strokeStyle = 'rgba(0,0,0,0.18)'; g.lineWidth = 2;
    for (let y = 22; y < h; y += 22) { g.beginPath(); g.moveTo(0, y); g.lineTo(w, y); g.stroke(); }
    g.strokeStyle = '#5e3a1a'; g.lineWidth = 16; g.strokeRect(8, 8, w - 16, h - 16);
    g.beginPath(); g.moveTo(12, h - 12); g.lineTo(w - 12, 12); g.stroke();
  });
  crateMat = new THREE.MeshStandardMaterial({ map: tex, roughness: 0.85 });
  return crateMat;
}

// ---------------------------------------------------------------- models
export function platform() {
  const g = new THREE.Group();
  g.name = 'platform';
  part(g, 'cyl', [0, 0.02, 0], [2, 0.04, 2], lit(0x33224d, 0.45, 0.2));
  part(g, 'cyl', [0, 0.004, 0], [2.06, 0.008, 2.06], lit(0x120c1e, 0.8));
  const ring = (r0, r1, color, y) => {
    const m = new THREE.Mesh(new THREE.RingGeometry(r0, r1, 72), glow(color));
    m.rotation.x = -Math.PI / 2; m.position.y = y; g.add(m);
  };
  ring(0.95, 1.0, 0xff9e1c, 0.042);
  ring(0.58, 0.61, 0x2ec4b6, 0.043);
  ring(0.26, 0.28, 0xff9e1c, 0.043);
  part(g, 'box', [0, 0.043, 0.9], [0.18, 0.004, 0.05], glow(0xffd23f)); // player-side marker (+Z)
  g.traverse(o => { if (o.isMesh) { o.castShadow = false; o.receiveShadow = true; } });
  return g;
}

export function target() {
  const g = root('target', 0.13, 0.25);
  const v = g.userData.visual;
  const metal = lit(0x4d5466, 0.4, 0.4);
  part(v, 'cyl', [0, 0.01, 0], [0.11, 0.02, 0.11], metal);
  part(v, 'cyl', [0, 0.12, 0], [0.022, 0.22, 0.022], metal);
  const board = new THREE.Group(); board.position.y = 0.25; v.add(board);
  const d = [0.22, 0.176, 0.132, 0.088, 0.044];
  const c = [0xf5f5f5, 0xeb2833, 0xf5f5f5, 0xeb2833, 0xffc72e];
  d.forEach((di, i) => part(board, 'cyl', [0, 0, 0], [di, 0.02 + i * 0.004, di], lit(c[i], 0.5), [90, 0, 0]));
  const rim = new THREE.Mesh(new THREE.TorusGeometry(0.112, 0.006, 6, 40), glow(0xff9e1c));
  board.add(rim);
  g.userData.board = board;
  return g;
}

/** Creature ("jonzot") with limb pivots for walking animation. */
export function creature(armored = false) {
  const g = root(armored ? 'armored' : 'creature', 0.15, 0.15);
  const v = g.userData.visual;
  const skin = lit(0x54c74d, 0.5), dark = lit(0x338c33, 0.5), belly = lit(0xb8f28c, 0.5);
  const white = lit(0xffffff, 0.3), black = lit(0x14141a, 0.2), horn = lit(0xff9a26, 0.5);
  const limb = (name, pivot, size, m) => {
    const p = new THREE.Group(); p.name = name; p.position.set(...pivot); v.add(p);
    part(p, 'capsule', [0, -size[1], 0], [size[0], size[1] * 0.9, size[2]], m);
    return p;
  };
  const limbs = {
    legL: limb('legL', [-0.032, 0.065, 0], [0.034, 0.035, 0.034], dark),
    legR: limb('legR', [0.032, 0.065, 0], [0.034, 0.035, 0.034], dark),
    armL: limb('armL', [-0.068, 0.158, 0], [0.026, 0.038, 0.026], skin),
    armR: limb('armR', [0.068, 0.158, 0], [0.026, 0.038, 0.026], skin),
  };
  part(v, 'sphere', [-0.032, 0.008, 0.012], [0.04, 0.018, 0.055], dark);
  part(v, 'sphere', [0.032, 0.008, 0.012], [0.04, 0.018, 0.055], dark);
  part(v, 'sphere', [0, 0.125, 0], [0.125, 0.135, 0.105], skin);
  part(v, 'sphere', [0, 0.118, 0.04], [0.085, 0.095, 0.035], belly);
  part(v, 'sphere', [0, 0.215, 0], [0.115, 0.115, 0.115], skin);
  for (const x of [-0.026, 0.026]) {
    part(v, 'sphere', [x, 0.228, 0.045], [0.038, 0.038, 0.038], white);
    part(v, 'sphere', [x, 0.228, 0.062], [0.017, 0.017, 0.017], black);
  }
  part(v, 'box', [0, 0.192, 0.055], [0.034, 0.007, 0.006], black);
  if (armored) {
    const helmet = new THREE.Group(); helmet.name = 'helmet'; v.add(helmet);
    const steel = lit(0x9ea8bd, 0.25, 0.8);
    part(helmet, 'sphere', [0, 0.245, -0.004], [0.13, 0.085, 0.13], steel);
    part(helmet, 'box', [0, 0.247, 0.058], [0.012, 0.05, 0.012], steel);
    part(helmet, 'cone', [0, 0.3, 0], [0.03, 0.04, 0.03], lit(0xeb2833, 0.5));
    g.userData.helmet = helmet;
  } else {
    part(v, 'cone', [-0.042, 0.28, 0], [0.028, 0.045, 0.028], horn, [0, 0, 22]);
    part(v, 'cone', [0.042, 0.28, 0], [0.028, 0.045, 0.028], horn, [0, 0, -22]);
  }
  g.userData.limbs = limbs;
  return g;
}

export function crate() {
  const g = root('crate', 0.085, 0.07);
  part(g.userData.visual, 'box', [0, 0.07, 0], [0.14, 0.14, 0.14], crateMaterial());
  g.userData.half = new THREE.Vector3(0.07, 0.07, 0.07);
  return g;
}

export function plank() {
  const g = root('plank', 0.17, 0.015);
  part(g.userData.visual, 'box', [0, 0.015, 0], [0.36, 0.03, 0.09], lit(0xbf8c52, 0.8));
  g.userData.half = new THREE.Vector3(0.18, 0.015, 0.045);
  return g;
}

export function bomb() {
  const g = root('bomb', 0.08, 0.065);
  const v = g.userData.visual;
  part(v, 'sphere', [0, 0.065, 0], [0.13, 0.13, 0.13], lit(0x15151a, 0.2, 0.3));
  const band = new THREE.Mesh(new THREE.TorusGeometry(0.066, 0.006, 6, 30), glow(0xff3333));
  band.position.y = 0.065; band.rotation.x = Math.PI / 2; v.add(band);
  part(v, 'cyl', [0, 0.135, 0], [0.04, 0.012, 0.04], lit(0x666a75, 0.4, 0.7));
  part(v, 'cyl', [0.008, 0.155, 0], [0.008, 0.03, 0.008], lit(0x5e3a1a), [0, 0, -20]);
  const spark = part(v, 'sphere', [0.016, 0.175, 0], [0.024, 0.024, 0.024], glow(0xff9a1a));
  g.userData.spark = spark;
  return g;
}

export function coin() {
  const g = root('coin', 0.09, 0.08);
  const spin = new THREE.Group(); spin.position.y = 0.08; g.userData.visual.add(spin);
  part(spin, 'cyl', [0, 0, 0], [0.1, 0.014, 0.1], lit(0xffc72e, 0.2, 0.9), [90, 0, 0]);
  part(spin, 'cyl', [0, 0, 0], [0.07, 0.018, 0.07], lit(0xffe17a, 0.15, 0.9), [90, 0, 0]);
  g.userData.spin = spin;
  return g;
}

let heartGeo = null;
export function heart() {
  const g = root('heart', 0.09, 0.08);
  if (!heartGeo) {
    const s = new THREE.Shape();
    s.moveTo(0, -0.5);
    s.bezierCurveTo(-0.15, -0.3, -0.6, -0.1, -0.5, 0.25);
    s.bezierCurveTo(-0.42, 0.55, -0.05, 0.55, 0, 0.25);
    s.bezierCurveTo(0.05, 0.55, 0.42, 0.55, 0.5, 0.25);
    s.bezierCurveTo(0.6, -0.1, 0.15, -0.3, 0, -0.5);
    heartGeo = new THREE.ExtrudeGeometry(s, { depth: 0.25, bevelEnabled: true, bevelThickness: 0.08, bevelSize: 0.06, bevelSegments: 3 });
    heartGeo.center();
  }
  const spin = new THREE.Group(); spin.position.y = 0.08; g.userData.visual.add(spin);
  part(spin, heartGeo, [0, 0, 0], [0.11, 0.11, 0.11], lit(0xff3359, 0.3, 0.1));
  g.userData.spin = spin;
  return g;
}

export function energyCore() {
  const g = root('core', 0.12, 0.15);
  const v = g.userData.visual;
  part(v, 'cyl', [0, 0.02, 0], [0.2, 0.04, 0.2], lit(0x5c6170, 0.7));
  part(v, 'cyl', [0, 0.05, 0], [0.14, 0.024, 0.14], lit(0x4d5466, 0.3, 0.6));
  const crystal = part(v, 'octa', [0, 0.16, 0], [0.1, 0.2, 0.1], glow(0x2ec4b6));
  const ring = new THREE.Mesh(new THREE.TorusGeometry(0.1, 0.006, 6, 40), glow(0xff9e1c));
  ring.position.y = 0.16; ring.rotation.x = D(70); v.add(ring);
  g.userData.crystal = crystal; g.userData.ring = ring;
  return g;
}

export function drone() {
  const g = root('drone', 0.11, 0.06);
  const v = g.userData.visual;
  const metal = lit(0x4d5466, 0.3, 0.6);
  part(v, 'sphere', [0, 0.06, 0], [0.12, 0.055, 0.12], metal);
  part(v, 'sphere', [0, 0.08, 0], [0.07, 0.05, 0.07], lit(0xff409e, 0.3));
  part(v, 'sphere', [0, 0.06, 0.055], [0.032, 0.032, 0.032], glow(0xff2a2a));
  const rotors = [];
  for (let i = 0; i < 4; i++) {
    const a = D(45 + i * 90);
    const dx = Math.sin(a), dz = Math.cos(a);
    part(v, 'box', [dx * 0.07, 0.06, dz * 0.07], [0.012, 0.012, 0.08], metal, [0, 45 + i * 90, 0]);
    rotors.push(part(v, 'cyl', [dx * 0.11, 0.075, dz * 0.11], [0.07, 0.003, 0.07], glow(0xd9f2ff, 0.55)));
  }
  g.userData.rotors = rotors;
  return g;
}

export function wall() {
  const g = root('wall', 0.2, 0.08);
  const v = g.userData.visual;
  for (let row = 0; row < 2; row++)
    for (let i = 0; i < 3; i++) {
      const x = (i - 1) * 0.144 + (row ? 0.035 : 0);
      part(v, 'box', [x, 0.0375 + row * 0.079, 0], [0.14, 0.075, 0.08], lit((row + i) % 2 ? 0x5c6170 : 0x8c919e, 0.9));
    }
  g.userData.half = new THREE.Vector3(0.24, 0.08, 0.04);
  return g;
}

export function projectileMesh() {
  const m = new THREE.Mesh(GEO.sphere, glow(0xffd27a));
  const halo = new THREE.Mesh(GEO.sphere, glow(0xff9e1c, 0.35));
  halo.scale.setScalar(1.8);
  m.add(halo);
  return m;
}

export function reticle() {
  const g = new THREE.Group();
  const ring = new THREE.Mesh(new THREE.RingGeometry(0.92, 1, 64), glow(0x40e680, 0.9));
  ring.rotation.x = -Math.PI / 2;
  const dot = new THREE.Mesh(new THREE.CircleGeometry(0.06, 24), glow(0x40e680, 0.8));
  dot.rotation.x = -Math.PI / 2;
  g.add(ring, dot);
  return g;
}

/** Text sprite for floating "+100" labels. */
export function textSprite(text, color) {
  const tex = canvasTex(256, 128, (g, w, h) => {
    g.font = 'bold 64px Arial, sans-serif'; g.textAlign = 'center'; g.textBaseline = 'middle';
    g.lineWidth = 10; g.strokeStyle = 'rgba(20,10,30,0.85)'; g.strokeText(text, w / 2, h / 2);
    g.fillStyle = color; g.fillText(text, w / 2, h / 2);
  });
  const s = new THREE.Sprite(new THREE.SpriteMaterial({ map: tex, transparent: true, depthTest: false }));
  s.scale.set(0.24, 0.12, 1);
  s.renderOrder = 10;
  return s;
}
