// Animations 3D ponctuelles (three.js). Rien ne tourne en dehors d'un effet.
// Chaque effet dessine son état à partir d'une progression de 0 à 1.
const FX = (() => {
  const COLORS = { neutral: 0x8a97a8, blue: 0x2f7bdc, yellow: 0xe8b008, red: 0xd63a20, green: 0x14a06a };
  const URGENCY = { late: '#c02a12', soon: '#f08c1d', week: '#e8b008', far: '#0f766e', none: '#0f766e' };
  const PARTY = [0x0f766e, 0x2dd4bf, 0xf2b705, 0xef5d3c, 0x4c8df6, 0xb06ee8];

  let renderer, scene, camera, canvas, width = 0, height = 0, broken = false, frame = 0;
  let running = [];

  function setup() {
    if (renderer) return;
    canvas = document.createElement('canvas');
    canvas.id = 'fx';
    document.body.append(canvas);
    renderer = new THREE.WebGLRenderer({ canvas, alpha: true, antialias: true, preserveDrawingBuffer: !!window.FX_TEST });
    renderer.setPixelRatio(Math.min(devicePixelRatio, 2));
    scene = new THREE.Scene();
    scene.add(new THREE.AmbientLight(0xffffff, 1.7));
    const sun = new THREE.DirectionalLight(0xffffff, 1.8);
    sun.position.set(-1, 1.5, 2);
    scene.add(sun);
    camera = new THREE.PerspectiveCamera(35, 1, 1, 5000);
  }

  // La caméra est placée pour qu'une unité vaille un pixel dans le plan de la page.
  function resize() {
    if (width === innerWidth && height === innerHeight) return;
    width = innerWidth;
    height = innerHeight;
    renderer.setSize(width, height);
    camera.aspect = width / height;
    camera.position.z = height / 2 / Math.tan(THREE.MathUtils.degToRad(camera.fov / 2));
    camera.updateProjectionMatrix();
  }

  const at = (x, y) => new THREE.Vector3(x - width / 2, height / 2 - y, 0);
  const rand = (a, b) => a + Math.random() * (b - a);
  const clamp = v => Math.max(0, Math.min(1, v));
  const out = p => 1 - Math.pow(1 - p, 3);
  const back = p => 1 + 2.7 * Math.pow(p - 1, 3) + 1.7 * Math.pow(p - 1, 2);   // dépasse puis revient
  const material = color => new THREE.MeshStandardMaterial({ color, roughness: .35, metalness: .15, transparent: true });

  function fade(group, opacity) {
    group.traverse(o => { if (o.material) o.material.opacity = opacity; });
  }

  function dispose(group) {
    group.traverse(o => {
      if (o.geometry) o.geometry.dispose();
      if (o.material) { if (o.material.map) o.material.map.dispose(); o.material.dispose(); }
    });
  }

  function pieces(group, origin, count, geometry, colors, speed) {
    const list = [];
    for (let i = 0; i < count; i++) {
      const mesh = new THREE.Mesh(geometry(), material(colors[i % colors.length]));
      const angle = rand(0, Math.PI * 2), force = rand(.35, 1) * speed;
      list.push({ mesh, vx: Math.cos(angle) * force, vy: Math.sin(angle) * force + speed * .45, vz: rand(-60, 160),
                  rx: rand(-9, 9), ry: rand(-9, 9) });
      group.add(mesh);
    }
    return p => list.forEach(q => {
      q.mesh.position.set(origin.x + q.vx * out(p), origin.y + q.vy * out(p) - 190 * p * p, q.vz * out(p));
      q.mesh.rotation.set(q.rx * p, q.ry * p, 0);
    });
  }

  function starShape(outer, inner) {
    const shape = new THREE.Shape();
    for (let i = 0; i < 10; i++) {
      const a = Math.PI / 2 + i * Math.PI / 5, r = i % 2 ? inner : outer;
      shape[i ? 'lineTo' : 'moveTo'](Math.cos(a) * r, Math.sin(a) * r);
    }
    return shape;
  }

  function checkShape(s) {
    const shape = new THREE.Shape();
    [[-1, 0], [-.62, .36], [-.25, 0], [.68, .92], [1.05, .55], [-.25, -.74]].forEach(([x, y], i) =>
      shape[i ? 'lineTo' : 'moveTo'](x * s, y * s));
    return shape;
  }

  const solid = (shape, depth, color) => {
    const g = new THREE.ExtrudeGeometry(shape, { depth, bevelEnabled: true, bevelSize: 2, bevelThickness: 2, bevelSegments: 2 });
    g.center();
    return new THREE.Mesh(g, material(color));
  };

  function dateTexture(text, color) {
    const c = document.createElement('canvas');
    c.width = c.height = 256;
    const g = c.getContext('2d');
    g.fillStyle = '#fff';
    g.fillRect(0, 0, 256, 256);
    g.fillStyle = color;
    g.fillRect(0, 0, 256, 70);
    g.fillStyle = '#17212b';
    g.textAlign = 'center';
    g.textBaseline = 'middle';
    g.font = '700 78px "Segoe UI", sans-serif';
    g.fillText(text || '—', 128, 163);
    const texture = new THREE.CanvasTexture(c);
    texture.colorSpace = THREE.SRGBColorSpace;
    return texture;
  }

  // ---------- Effets : chacun rend { ms, update(progression) } ----------

  const effects = {
    // Un cube monte de la saisie jusqu'à la nouvelle carte, puis éclate.
    create(group, to, o) {
      const from = at(width / 2, height - 130);
      const cube = new THREE.Mesh(new THREE.BoxGeometry(46, 46, 46), material(0x0f766e));
      group.add(cube);
      const burst = new THREE.Group();
      group.add(burst);
      const scatter = pieces(burst, to, 22, () => new THREE.TetrahedronGeometry(rand(7, 13)), PARTY, 120);
      return { ms: 1100, update(p) {
        const fly = clamp(p / .55), boom = clamp((p - .55) / .45);
        cube.position.lerpVectors(from, to, out(fly));
        cube.position.z = Math.sin(fly * Math.PI) * 220;
        cube.rotation.set(fly * 7, fly * 5, fly * 2);
        cube.scale.setScalar(1 - boom);
        cube.visible = boom < 1;
        burst.visible = boom > 0;
        scatter(boom);
        fade(burst, 1 - boom * boom);
      } };
    },

    // Une page de calendrier pivote et montre la nouvelle date.
    date(group, to, o) {
      const color = URGENCY[o.level] || URGENCY.none;
      const side = material(0xdfe5ec);
      const face = text => new THREE.MeshStandardMaterial({ map: dateTexture(text, color), transparent: true, roughness: .6 });
      const page = new THREE.Mesh(new THREE.BoxGeometry(96, 96, 8), [side, side.clone(), side.clone(), side.clone(), face(o.due), face(o.before)]);
      group.add(page);
      return { ms: 1250, update(p) {
        page.position.set(0, to.y, 90);
        page.rotation.y = Math.PI * (1 - back(clamp(p / .6)));
        page.rotation.x = Math.sin(p * Math.PI) * -.25;
        page.scale.setScalar(out(clamp(p / .2)) * (1 - clamp((p - .82) / .18)));
        fade(group, 1 - clamp((p - .82) / .18));
      } };
    },

    // Deux anneaux à la couleur du statut tournent autour de la carte.
    status(group, to, o) {
      const color = COLORS[o.color] || COLORS.neutral;
      const a = new THREE.Mesh(new THREE.TorusGeometry(52, 7, 14, 60), material(color));
      const b = new THREE.Mesh(new THREE.TorusGeometry(34, 5, 12, 48), material(color));
      const core = new THREE.Mesh(new THREE.IcosahedronGeometry(16), material(color));
      group.add(a, b, core);
      group.position.copy(to);
      return { ms: 1000, update(p) {
        group.position.z = 80;
        a.rotation.set(p * 6, p * 3, 0);
        b.rotation.set(-p * 4, p * 7, 0);
        core.rotation.set(p * 5, p * 5, 0);
        group.scale.setScalar(back(clamp(p / .35)) * (1 + clamp((p - .6) / .4) * 1.4));
        fade(group, 1 - clamp((p - .6) / .4));
      } };
    },

    // Coche en volume et confettis.
    done(group, to, o) {
      const middle = at(width / 2, height * .42);
      const check = solid(checkShape(52), 18, 0x14a06a);
      group.add(check);
      const confetti = new THREE.Group();
      group.add(confetti);
      const scatter = pieces(confetti, middle, 90, () => new THREE.BoxGeometry(rand(7, 13), rand(3, 7), 2), PARTY, 260);
      return { ms: 1500, update(p) {
        check.position.set(middle.x, middle.y, 120);
        check.scale.setScalar(Math.max(.001, back(clamp(p / .4))) * (1 - clamp((p - .75) / .25)));
        check.rotation.y = (1 - out(clamp(p / .55))) * Math.PI * 2;
        scatter(p);
        fade(confetti, 1 - clamp((p - .6) / .4));
      } };
    },

    // Une étoile en volume tourne au-dessus de la carte devenue prioritaire.
    star(group, to, o) {
      const star = solid(starShape(40, 17), 12, 0xf2b705);
      group.add(star);
      return { ms: 950, update(p) {
        star.position.set(to.x, to.y + out(p) * 36, 100);
        star.rotation.y = out(p) * Math.PI * 4;
        star.scale.setScalar(Math.max(.001, back(clamp(p / .35))) * (1 - clamp((p - .75) / .25)));
      } };
    },

    // La carte supprimée tombe en morceaux.
    remove(group, to, o) {
      const scatter = pieces(group, to, 36, () => new THREE.BoxGeometry(rand(8, 20), rand(8, 16), 4), [0xcbd5e1, 0x94a3b8, 0xe2e8f0], 110);
      return { ms: 900, update(p) { scatter(p); fade(group, 1 - p * p); } };
    }
  };

  function tick(now) {
    running = running.filter(e => {
      const p = clamp((now - e.start) / e.ms);
      e.update(p);
      if (p < 1) return true;
      scene.remove(e.group);
      dispose(e.group);
      return false;
    });
    renderer.render(scene, camera);
    frame = running.length ? requestAnimationFrame(tick) : 0;
    if (!frame) canvas.style.display = 'none';
  }

  function play(name, x, y, options) {
    if (broken || !window.THREE) return;
    try {
      setup();
      canvas.style.display = 'block';
      resize();
      const group = new THREE.Group();
      scene.add(group);
      const effect = effects[name](group, at(x, y), options || {});
      effect.group = group;
      effect.start = performance.now();
      effect.update(0);
      running.push(effect);
      if (window.FX_TEST !== undefined) { effect.update(window.FX_TEST); renderer.render(scene, camera); return; }
      if (!frame) frame = requestAnimationFrame(tick);
    } catch (e) {
      // Sans accélération 3D, l'application fonctionne à l'identique, sans les animations.
      broken = true;
      if (canvas) canvas.remove();
      console.warn('Animations 3D indisponibles', e);
    }
  }

  return { play };
})();
