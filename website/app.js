const ASSETS = [
  { name: "kestrel_runner.glb", size: "83 KB", desc: "Protagonist runner with armored suit, visor line, and glowing cyan resonance harness." },
  { name: "sentinel_drone.glb", size: "41 KB", desc: "Hovering security unit with articulated side fins, dual thrusters, and crimson eye lens." },
  { name: "rift_stalker.glb", size: "44 KB", desc: "Aggressive anomaly rusher featuring hunched silhouette and glowing crimson spine shards." },
  { name: "fault_anchor.glb", size: "33 KB", desc: "Sector objective obelisk with four concrete pylons and suspended core crystal." },
  { name: "brutalist_monolith.glb", size: "16 KB", desc: "Modular architectural column with amber parkour visual guide stripes." },
  { name: "skybridge_module.glb", size: "24 KB", desc: "Elevated catwalk deck with structural under-spine and conduit side rails." },
  { name: "kinetic_cube.glb", size: "12 KB", desc: "Throwable telekinetic physics core accented with cyan containment bands." }
];

const CONTROLS = {
  android: [
    ["Move / Sprint", "Left Thumbstick"],
    ["Look / Orbit", "Right Touch Drag"],
    ["Jump / Vault / Wall-Kick", "Jump Button"],
    ["Slide", "Slide Button"],
    ["Melee Combo", "Strike Button"],
    ["Phase Dash", "Dash Button"],
    ["Kinetic Launch", "Launch Button"],
    ["Resonance Pulse", "Pulse Button"],
    ["Stabilize Anchor", "Hold Interact"]
  ],
  desktop: [
    ["Move", "WASD / Arrow Keys"],
    ["Look / Orbit", "Mouse (Locked)"],
    ["Sprint", "Left Shift"],
    ["Jump / Vault / Wall-Kick", "Space"],
    ["Slide", "C / Left Ctrl"],
    ["Melee Combo", "Left Click"],
    ["Phase Dash", "Q"],
    ["Kinetic Launch", "Right Click / F"],
    ["Resonance Pulse", "R"],
    ["Stabilize Anchor", "Hold E"]
  ]
};

function renderAssets() {
  const grid = document.getElementById("asset-grid");
  if (!grid) return;
  grid.innerHTML = ASSETS.map(a => `
    <article class="asset-card">
      <h4>${a.name}</h4>
      <div class="asset-meta">GLB · ${a.size}</div>
      <p>${a.desc}</p>
    </article>
  `).join("");
}

function renderControls(mode) {
  const panel = document.getElementById("controls-panel");
  if (!panel) return;
  panel.innerHTML = CONTROLS[mode].map(([action, key]) => `
    <div class="control-row">
      <span>${action}</span>
      <span class="key-cap">${key}</span>
    </div>
  `).join("");
}

function setupControlsToggle() {
  document.querySelectorAll(".toggle-btn").forEach(btn => {
    btn.addEventListener("click", () => {
      document.querySelectorAll(".toggle-btn").forEach(b => {
        b.classList.remove("active");
        b.setAttribute("aria-selected", "false");
      });
      btn.classList.add("active");
      btn.setAttribute("aria-selected", "true");
      renderControls(btn.dataset.mode);
    });
  });
}

function startAnomalyCanvas() {
  const canvas = document.getElementById("anomaly-canvas");
  if (!canvas) return;
  const ctx = canvas.getContext("2d");
  let w = canvas.width = window.innerWidth;
  let h = canvas.height = window.innerHeight;
  window.addEventListener("resize", () => {
    w = canvas.width = window.innerWidth;
    h = canvas.height = window.innerHeight;
  });

  const nodes = Array.from({ length: 42 }, (_, i) => ({
    x: Math.random() * w,
    y: Math.random() * h,
    r: 1.2 + Math.random() * 2.2,
    vy: -0.15 - Math.random() * 0.25,
    color: i % 5 === 0 ? "#e63946" : i % 3 === 0 ? "#38bdf8" : "#f2a65a"
  }));

  function frame() {
    ctx.clearRect(0, 0, w, h);
    for (const n of nodes) {
      n.y += n.vy;
      if (n.y < -10) { n.y = h + 10; n.x = Math.random() * w; }
      ctx.beginPath();
      ctx.arc(n.x, n.y, n.r, 0, Math.PI * 2);
      ctx.fillStyle = n.color;
      ctx.fill();
    }
    requestAnimationFrame(frame);
  }
  frame();
}

renderAssets();
renderControls("android");
setupControlsToggle();
startAnomalyCanvas();
