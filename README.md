# FAULTLINE

**An original third-person 3D open-world action-adventure game built with Unity 6 (URP) for Android.**

*Atmospheric brutalist architecture. Fluid vertical parkour. Supernatural kinetic combat.*

---

## Features

- **Supernatural Abilities**: Telekinetic **Kinetic Launch**, invulnerability **Phase Dash**, and radial **Resonance Pulse** shockwaves backed by Unity Physics.
- **Fluid Parkour System**: Momentum-preserving sprint, auto-vault, ledge mantle, wall-running, sliding, coyote time, and jump buffering.
- **Responsive Combat & AI**: Melee combos with hitstop and camera trauma, **Sentinel Drones** (patrol, flank, telegraph laser), and **Rift Stalkers** (NavMesh melee rushers).
- **Procedural 3D Assets (Blender 5.3+)**: Modular brutalist concrete blocks, skybridges, parkour monoliths, **Fault Anchor** obelisks, **Kestrel-04** runner rig, drones, and throwable anomaly cubes exported as `.glb` assets.
- **Mobile + Desktop Controls**: Unity Input System with adaptive touch joystick, drag-to-orbit camera, action buttons, and instant keyboard/mouse fallback.
- **Zero-Dependency Audio & Juice**: Procedural Web/Unity Audio synthesis for footsteps, dashes, telekinetic launches, impacts, and ambient resonance hum.
- **One-Click Scene Builder**: `Tools/FAULTLINE/Build Playable Atrium Scene` Unity Editor menu script constructs the full lit vertical-slice scene automatically.
- **Dedicated Project Website**: Interactive web showcase located in [`website/`](website/).

## Project Structure

```text
faultline-game/
├── Assets/_Project/
│   ├── Art/Models/          # Blender-exported GLB 3D assets
│   ├── Scripts/             # All C# gameplay, AI, parkour, combat, UI & Editor tools
│   └── Settings/            # URP & Input configurations
├── Tools/Blender/           # Headless Blender Python asset generator
├── docs/GDD.md              # Game Design Document & Art Bible
├── website/                 # Dedicated project showcase website
├── Packages/manifest.json   # Unity 6 package manifest
└── ProjectSettings/         # Unity project metadata
```

## Quick Start

### 1. Regenerate 3D Assets (Blender)
```bash
/Applications/Blender.app/Contents/MacOS/Blender --background --python Tools/Blender/generate_assets.py
```

### 2. Open in Unity 6
1. Open this directory in **Unity Hub** using **Unity 6000.0 LTS** (with Android Build Support installed).
2. Wait for packages to import (`URP`, `Cinemachine 3`, `Input System`, `AI Navigation`, `Animation Rigging`).
3. Run **FAULTLINE → Build Playable Atrium Scene** from the top menu bar.
4. Press **Play** to test on desktop, or **File → Build Profiles → Android (ARM64, IL2CPP)** to build the APK.

### 3. Preview the Project Website
Open `website/index.html` in any browser, or serve locally:
```bash
python3 -m http.server 8080 --directory website
```

## License

MIT — Original IP, code, and procedurally generated assets.
