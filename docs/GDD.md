# FAULTLINE — Game Design Document & Art Bible

**Title:** FAULTLINE (*Anomalies of the Severed Bureau*)  
**Genre:** Third-Person 3D Open-World Action-Adventure  
**Platform:** Android (Primary, ARM64 Vulkan/GLES3) & Desktop (Verification / Dev)  
**Engine:** Unity 6 (URP) + C# + Cinemachine 3 + Unity Input System + NavMesh + Animation Rigging  
**3D Pipeline:** Blender 5.3+ procedural GLB/FBX asset export

---

## 1. High Concept & Identity

Inside the **Severed Bureau**, a brutalist subterranean megastructure fractured by a resonant anomaly called **The Fault**, gravity bends along concrete monoliths and suspended catwalks. You play as **Kestrel-04**, a Retrieval Runner equipped with a resonance harness. Sprint, vault, mantle, wall-run, and slide across vertical open-world sectors while wielding telekinetic **Kinetic Launch**, **Phase Dash**, and **Resonance Pulse** powers against corrupted **Sentinel Drones** and **Rift Stalkers**.

### Core Pillars
1. **Brutalist Mystery & Environmental Storytelling**: Sunless concrete atriums pierced by sodium-amber shafts, floating fractured monoliths, and crimson resonance breaches.
2. **Fluid Kinetic Parkour**: Responsive momentum-preserving sprint, auto-vault, ledge mantle, wall-run, slide, and coyote-time/buffer jumping tailored for both touch controls and keyboard/gamepad.
3. **Supernatural Combat Loop**: Lock-on or aim-assist **Kinetic Launch** (pick up and hurl physics debris), **Phase Dash** (invulnerability blink + afterimage), **Resonance Pulse** (radial shockwave stagger), and crisp melee combo strikes with hitstop and camera shake.
4. **Mobile-First Performance**: Targeted 60 FPS on mid-range Android devices using URP Forward+, baked/mixed lighting, LODs, GPU instancing, pooled VFX, and scaled dynamic resolution.

---

## 2. Art Bible

- **Style Statement:** *Atmospheric Brutalist Sci-Fi* — monumental cast-concrete geometry, stark silhouettes, dramatic directional rim light, diegetic crimson/cyan energy accents, minimal surface clutter so parkour ledges and interactable physics objects pop immediately at mobile resolution.
- **Color Palette (`FaultlinePalette.cs`):**
  - Concrete Void / Background: `#14181F`
  - Brutalist Slate (Architecture): `#2A303B`
  - Weathered Ash (Playable Walkways): `#4A5260`
  - Resonance Amber (Key Light / Parkour Guides): `#F2A65A`
  - Fault Crimson (Anomaly / Danger / Enemies): `#E63946`
  - Conduit Cyan (Player Harness / Energy / Abilities): `#38BDF8`
  - Pure Off-White (HUD / High-Contrast Text): `#F1F5F9`

---

## 3. Core Gameplay Loop

1. **Explore & Traverse**: Navigate vertical open-world sectors via parkour routes marked with subtle amber signage and conduit rails.
2. **Stabilize Resonance Nodes**: Reach and purge 3 corrupted **Fault Anchors** per sector (hold Interact / clear nearby guardians).
3. **Survive Escalation**: Purging anchors triggers waves of **Sentinel Drones** (ranged laser patrol + flank) and **Rift Stalkers** (NavMesh melee rushers).
4. **Win / Progression**: Stabilize all anchors in the Atrium Sector to unlock the Sector Conduit Gate, save progress locally, and advance to the next threat level (high score / completion time).

---

## 4. Technical Architecture

```text
Assets/_Project/Scripts/
├── Core/        # GameManager, FaultlinePalette, ObjectPool, AudioSynthesizer, SectorBootstrap
├── Camera/      # FaultlineCameraRig (Cinemachine 3 wrapper + trauma shake + FOV sprint)
├── Input/       # FaultlineInputReader (Unity Input System + mobile touch bridge)
├── Player/      # PlayerController (CharacterController + momentum + coyote/buffer)
├── Parkour/     # ParkourSystem (Vault, Ledge Mantle, Wall-Run, Slide)
├── Abilities/   # SupernaturalAbilities (KineticLaunch, PhaseDash, ResonancePulse)
├── Combat/      # HealthComponent, Hitbox, CombatSystem, DamageInfo, ITargetable
├── AI/          # EnemyBase, SentinelDroneAI, RiftStalkerAI (NavMesh + state machine)
├── World/       # FaultAnchor, InteractiveProp, ConduitGate, AnomalyFloat
├── UI/          # MobileHUD, VirtualJoystick, AbilityWheel, PauseMenu, TitleScreen
├── Save/        # SaveSystem (JSON local persistence)
└── Editor/      # ProjectSetupEditor (auto-configures URP, Android ARM64, scene builder)
```

---

## 5. Android Optimization Targets

- **Target Frame Rate:** 60 FPS (with 30 FPS battery saver fallback)
- **Draw Calls:** < 120 per frame (SRP Batcher + GPU Instancing + static batching)
- **Triangle Budget:** ~120k–180k visible tris on screen
- **Graphics API:** Vulkan primary, OpenGL ES 3.2 fallback
- **Architecture:** ARM64 (IL2CPP), Min SDK 26 (Android 8.0), Target SDK 35
- **Input:** Dual virtual touch controls (dynamic left thumbstick, right camera drag zone, parkour/ability action cluster) + automatic desktop WASD/Mouse fallback.
