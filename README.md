# Shahname · Three Fires

[راهنمای فارسی](docs/fa.md) · [Code](Assets/Encounter) · [Content checks](tools/check_content.py) · [Asset credits](docs/credits.md)

Shahname is a Persian-language side-scrolling game inspired by Ferdowsi’s *Shahnameh*. Walk through a stone portico, climb the Alborz pass, cross the royal garden and explore the foundry and the Hall of Fire. In the free arena, switch between character poses and inspect how the joints move under the costume.

![A traveller in the stone portico, with a grapevine and twin peaks behind the columns](docs/portico.jpg)

*The stone portico in the Windows player at 1920 × 1080.*

## Run the project

1. Open this directory in Unity Hub with **Unity 6000.3.6f1** on Windows. Select the Windows build target. Install Windows Build Support (Mono) if you plan to build a player.
2. Open [Encounter.unity](Assets/Scenes/Encounter.unity) and press Play. The scene starts with a camera. [Bridge.Enter](Assets/Encounter/Bridge.cs) creates the game at runtime.
3. Choose **آغاز سفر** (Start journey) to explore or **میدان آزاد** (Free arena) to inspect the cast. The interface uses Persian text with Tahoma or Arial. Use a 16∶9 Game view at 1920 × 1080.

In the arena, press **Tab** to open the [character list](docs/roster.jpg). Enter `079-A` or `079-C` to compare two designs for the same character. Press **Esc** to leave the clip viewer. Press **F2** to toggle the skeleton and **F3** or **F6** to cycle through poses. To try the traveller’s original appearance, enter `000`.

| Action | Keys |
| --- | --- |
| Move and climb | A / D and W / S or the arrow keys |
| Jump or dodge | Space or Left Shift |
| Talk or open a door | F |
| Map, inventory, main menu | M, I, F1 |
| Choose a character in the arena | Tab, Page Up, Page Down |
| Capture a frame for local annotations, then resume | F8, then F8 again in the game |

For a Windows build, select the Windows x86-64 build profile, keep the included scene enabled, and build to a separate directory. The [build entry point](Assets/Editor/EncounterBuild.cs) also supports batch builds via `-executeMethod EncounterBuild.Windows` with `SHN_BUILD_EXE` set to an absolute output path.

## How the game works

| Area | Source | What to look for |
| --- | --- | --- |
| World geometry | [PalacePath.cs](Assets/Encounter/PalacePath.cs) | Shared coordinates for walkable floors, ladders, camera movement and the map |
| Scene transitions | [Journey.cs](Assets/Encounter/Journey.cs) | Loading nearby textures, cancelling a preload and changing regions while a door is closed |
| Animation | [ActorRig.cs](Assets/Encounter/ActorRig.cs) and [RigidDraw.cs](Assets/Encounter/RigidDraw.cs) | Joint poses, cutout meshes and sprite atlas coordinates |
| Audio | [Soundscape.cs](Assets/Encounter/Soundscape.cs) | Spatial mixing of footsteps, water, birds, wind and workshop sounds |

This compact edition includes the first 100 characters, 50 equipment entries, all five route regions, and the Classic traveller plus ten optional appearances. It contains selected runtime art, with music and spoken dialogue omitted. The sound test uses a workshop effect. The full production art library, the other 419 characters, generated Unity caches and player binaries are outside this edition.

## Check a change

Run `python tools/check_content.py` from the repository root with Python 3.10 or later. It checks Unity metadata, sprite bounds, compressed character data, inventory files and the audio bank with the standard library. Python is optional for playing the game.

To report a problem, include your Unity version, the region or character number, the controls you used, and the expected and observed behavior. For a visual bug, attach a screenshot after checking it for private information. When submitting a change, include its test results and keep each Unity asset with its `.meta` file.

## License

The project's original source code is available under the [MIT License](LICENSE). Artwork, game data, screenshots and audio have [separate terms and credits](docs/credits.md).
