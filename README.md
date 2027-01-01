<p align="center"><img src="docs/logo.png" alt="Damla Kuryesi logo" width="120"></p>

# Drop Courier (Damla Kuryesi)

**English** | [Türkçe](README.tr.md)

A 2D physics-based delivery game made with Unity 6, playable in English and Turkish. Drive a water truck over rough terrain and deliver the load without tipping over or spilling it.

### [▶ Play in your browser](https://mertdmrr.github.io/damla-kuryesi/)

| Main menu | Summit |
|---|---|
| ![Main menu](Gorseller/menu.jpg) | ![Snowy summit level](Gorseller/zirve.jpg) |

## Features

- **Vehicle physics:** wheels attached with `WheelJoint2D`, with suspension, motor torque and air control.
- **A load that moves:** 60 small rigidbodies act as the water. They slide on slopes, shift the center of mass and spill on hard bumps.
- **A liquid surface:** every frame the particles are turned into one smooth water surface with metaballs and marching squares.
- **5 levels** from gentle hills to icy 42-degree slopes, generated from ScriptableObject data.
- **Progression:** truck upgrades, 8 badges, side quests and best-distance records.

## Controls

| Key | Action |
|---|---|
| D / → or the GAS pedal | Accelerate (raises the nose in the air) |
| A / ← or the BRAKE pedal | Brake and reverse (lowers the nose in the air) |
| Esc / P, R | Pause, restart |

## Where to look in the code

| File | What it does |
|---|---|
| [`VehicleController.cs`](Assets/Scripts/Vehicle/VehicleController.cs) | Truck physics and controls |
| [`WaterTank.cs`](Assets/Scripts/Vehicle/WaterTank.cs) | Water simulation and spill detection |
| [`WaterSurface.cs`](Assets/Scripts/Vehicle/WaterSurface.cs) | Draws the particles as one liquid surface |
| [`TerrainGenerator.cs`](Assets/Scripts/Level/TerrainGenerator.cs) | Terrain mesh and colliders from level data |

## Run it

Open the project with Unity 6000.2.x, load `Assets/Scenes/MainMenu.unity` and press Play. The web build is in `docs/`.

## About

Course project at Istanbul Beykent University, November 2026. Design, direction and testing by Mert Demir. Developed with AI assistance.

"Damla" (Drop in English) is used as an example brand for a course assignment, with no official connection to any company. Visuals, sounds and music were made for this project. Fonts: Baloo 2 and Nunito (SIL Open Font License).
