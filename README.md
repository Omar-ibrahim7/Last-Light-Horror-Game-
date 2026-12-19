# Last-Light-Horror-Game-

# 🔦 Last Light

**A first-person survival horror game built in Unity 6 (Universal Render Pipeline).**

Final project for **CSC317 – Computer Graphics** · Individual project · December 2026
Author: **Omar Ibrahim Mohamed** – Egypt-Japan University of Science and Technology (E-JUST)

![Morning courtyard](docs/screenshots/figure1.png)

---

## 📖 Story

You visit an *Open Day* at Last Light High School in daylight, breathe a mysterious green mist at the front entrance and black out. When you wake up it is night, the main door has slammed shut and the school is dark.

Notes around the building reveal that a ventilation fault released spores, triggered a lockdown and cut the power. One victim, **the Listener**, was changed by the spores. He cannot see, but he hunts by sound. The exit lock runs on **seven fuses** that were pulled out and hidden around the building.

## 🎯 Objective

Collect all **7 fuses** spread over the ground floor, the upper floor and the south wing (library and gym), then return to the main entrance and open the exit door, without being caught by the creature.

- Batteries recharge your flashlight.
- Five notes and a poster tell the story.
- Lockers let you hide from the creature.

## 🎮 Controls

| Input | Action |
|-------|--------|
| `W` `A` `S` `D` / Mouse | Move and look (pitch clamped to 80°) |
| `Left Shift` | Sprint (5.5 m/s) – loud, noise level 2 |
| Hold `C` | Creep (1.6 m/s) – camera lowers, noise level 0.5 |
| `E` | Interact: pick up fuses, batteries and notes, use the exit door, hide in / leave a locker |
| `F` | Toggle the flashlight |
| `Esc` | Release the cursor |

### Stealth system

The player has a noise value that depends on speed: **0** standing, **0.5** creeping, **1** walking, **2** sprinting. The creature reacts to this value, patrols waypoints on both floors, and can be avoided by hiding in lockers or standing still.

## 🖼️ Screenshots

| Night, inside a room | Hiding in a locker |
|:---:|:---:|
| ![Night room](docs/screenshots/figure2.png) | ![Locker](docs/screenshots/figure3.png) |

![Staircase](docs/screenshots/figure4.png)

## 🧠 Graphics Techniques

### Lighting
- Per-pixel lighting with the URP Lit shader (Phong-style diffuse + specular, extended with PBR terms).
- Directional **sun** with hard shadows (daytime), **flashlight spot light** with soft shadows, **point lights** for corridors, rooms, pickups and the creature.
- Flickering lamps (`LightFlicker`) with random dropout for a failing-electricity look.
- Near-black ambient light + **exponential fog** (density 0.04) so only real lights reveal the scene.
- Emissive materials with bloom for lamps, screens and pickups.

### Camera transformations
- Full **Model → View → Projection** chain: `clip = P · V · M · v` (FOV 70°, near plane 0.05 m).
- Camera hierarchy: `Player → CameraHolder → Camera` (yaw on the body, pitch on the holder only).
- Dynamic behaviour: head bob (`y = y0 + sin(ωt)·0.05`), smooth creep lowering, sinusoidal menu camera sway, and a knockout cutscene with roll/pitch/drop.

### Texture mapping and materials
- Textures (floor, wall, wood, brick, roof, grass, concrete, bark) mapped with UVs; tiling scaled to each box so large walls repeat instead of stretching.
- Normal maps enabled via `_BumpMap` where available.
- Per-material **smoothness** to show its effect on the specular highlight (shiny wet floor vs. matte walls).
- Shared "trim" material to keep draw calls low.

### Shaders
- `URP/Lit` – base surface shader.
- `LastLight/PulseDissolve` (custom ShaderLab/HLSL) – pulsing dissolve-edge glow for fuses and batteries.
- `LastLight/SoftParticle` (custom) – soft-blended particles for mist, dust and spores.
- `Skybox/Panoramic` – generated daytime sky.
- Post-processing – vignette, film grain, colour grading, bloom, and a knockout blur/desaturation driven by `GameFlow`.

### Animation and physics-like effects
- Humanoid creature with a script-built Animator blend tree (idle / walk / run + scream trigger).
- Player hands with walking sway, hinged doors, coroutine cutscenes eased with smoothstep.
- Gravity (`g = -20 m/s²`) through `CharacterController`, stair climbing (0.2 m risers), trigger colliders for pickups and lockers.
- Sound-based AI: the player's noise level drives the creature's hearing.

## 🗺️ World Layout

| Area | Description |
|------|-------------|
| Courtyard | Grass, paths, fence, trees, benches and lamps in front of the school |
| Ground floor | 20 m × 40 m school with a central corridor and 8 rooms |
| Upper floor | Two staircases, 8 rooms, lockers, extra fuses, batteries and a note |
| South wing | Second corridor with a large library and a gym |
| Exit | Locked red door – opens only with 7 / 7 fuses |

## 🛠️ Built With

| Category | Tool |
|----------|------|
| Engine | Unity 6 (`6000.7.0f1`), DX12 |
| Render pipeline | Universal Render Pipeline (URP) |
| Languages | C# (gameplay + editor tools), HLSL / ShaderLab |
| Editor scripting | `UnityEditor` API (`MenuItem`, `AssetDatabase`, `AnimatorController`) |
| Tools | Visual Studio / VS Code, Git, Unity Hub |

The whole level, materials and animator are **generated by one-click editor scripts**, so there is no manual modelling workflow.

## 🚀 Getting Started

### Requirements
- Windows 10/11 64-bit with a DirectX 12 capable GPU
- [Unity Hub](https://unity.com/download) and **Unity `6000.7.0f1`** with *Windows Build Support*

### Run inside the Unity editor
1. Clone the repository:
   ```bash
   git clone https://github.com/<your-username>/<your-repo>.git
   ```
2. Open **Unity Hub → Add project from disk** and select the project folder. Open it with Unity `6000.7.0f1`.
3. If Unity offers *Safe Mode*, a script has a compile error – fix the errors in the Console, then choose *Exit Safe Mode*.
4. Make sure there is only one copy of each file in `Assets/Editor` (delete duplicates such as `LastLightSceneBuilder (1).cs`).
5. Run **Last Light → 1 - Build Scene** from the menu. It generates the school, rooms, upper floor, lights, creature and managers, then saves the scene.
6. Run **Last Light → 2 - Visual Polish**. It adds textures, trim, sky, trees and hands. *Run it again every time step 5 is repeated.*
7. Press **Play**, click **START** and walk to the school entrance.

### Build a standalone executable
1. **File → Build Profiles**, choose **Windows**, click **Switch Platform**.
2. Click **Add Open Scenes**.
3. Click **Build** and choose an empty folder (e.g. `Builds/LastLight`).
4. Run `LastLight.exe`. Keep the generated `_Data` folder next to the executable.

## 📁 Project Structure

```
Assets/
├── Scripts/     # Runtime gameplay scripts
├── Editor/      # The three scene-builder / polish scripts
├── Textures/    # Floor, wall, wood, brick, roof, grass, concrete, bark
├── Shaders/     # PulseDissolve, SoftParticle
└── ...          # Creature model and animation clips
docs/
└── screenshots/ # Images used in this README
```

## 🧩 Challenges

1. Building a large level with many repeated elements without manual modelling – solved by scripting the whole scene in the Editor.
2. Keeping the scene dark but readable – combined a bright spot light, local warm point lights and fog instead of ambient light.
3. Hiding the cost of many lights – shadows disabled on all point lights; soft shadows only for the flashlight and hard shadows for the daytime sun.
4. Adding a second floor – stairwell openings in the slab and a collision ramp so the character controller climbs smoothly.

## 🔮 Future Work

- Split the game into three levels (school, library, gym) with rising difficulty.
- Custom toon / outline shader for the creature.
- Baked light probes for better indirect light.
- More sound design.

## 👤 Author

**Omar Ibrahim Mohamed** – Computer Science (AI & Data Science), E-JUST
Course: CSC317 – Computer Graphics
