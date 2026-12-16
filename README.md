# Faris Zaidan · 3D CV

An explorable CV built in Unity 6 (URP). A golden animal walks across a low-poly floating island
between glowing trees and rocks. Each stop opens one part of my résumé.

**Play it in your browser:** https://fariszaidannn.github.io/3d-cv/

![The golden deer at the Skills rock](docs/images/world-skills-rock.png)
![The Work Experience card](docs/images/cv-card-work.png)

## Controls

| Input | Action |
| --- | --- |
| Left click on ground | Walk there |
| Left click on a glowing tree/rock, or a stop button | Travel there and open that CV section |
| WASD / arrow keys (Shift to run) | Walk freely |
| E / Enter | Read the section you are standing next to |
| Tab (Shift+Tab) | Travel to the next (previous) stop |
| 1–7 | Jump to a stop |
| Right-drag / mouse wheel | Orbit / zoom the camera |
| Esc | Close the CV card |

## Editing the CV

All content is in one ScriptableObject: `Assets/FarisCV3D/Data/FarisZaidan_CV.asset`
(menu **Faris CV > Edit CV Data**). Each section has a title, a short pixel label, whether it
sits on a tree or a rock, an accent colour, and a list of entries. Press Play to see changes.

- **Faris CV > Rebuild 3D CV Scene** rebuilds the scene (for example after adding or removing sections). The CV asset is kept as it is.
- **Faris CV > Build WebGL To docs (GitHub Pages)** builds the web version into `docs/`, which GitHub Pages serves.

## Opening the project

Unity **6000.6.4f1** with URP. The three art packs the scene uses are free on the Unity Asset Store
but are not included in this repository, because their licences do not allow redistribution.
Import them into the project before opening the scene:

- *Animals FREE* by ithappy (→ `Assets/ithappy/`)
- *Simple Nature Pack* (→ `Assets/SimpleNaturePack/`)
- *2D UI Pixel Buttons* by DEVNIK 2D (→ `Assets/DEVNIK 2D/`)

Then open `Assets/FarisCV3D/Scenes/FarisCV3D.unity`.

## Layout

- `Assets/FarisCV3D/Scripts`: runtime (`CVData`, `CVGame`, `GoatController`, `CVStation`, `CVHud`, `CVPopup`, `PixelText`)
- `Assets/FarisCV3D/Editor`: scene builder, WebGL build, default CV content, play-mode test helpers
- `Assets/FarisCV3D/Scenes/FarisCV3D.unity`: the scene
- `docs/`: the WebGL build served by GitHub Pages (Settings > Pages > `main` / `docs`), plus screenshots
- `Assets/WebGLTemplates/FarisCV`: the full-window web page around the build
