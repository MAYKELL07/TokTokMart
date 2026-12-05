# TokTokMart

TokTokMart is a shop-management game with 32 campaign shifts. Serve customers, restock shelves, and clear hazards before closing. Every fifth shift brings a boss encounter.

Open **TokTokMart** in Unity Hub with **Unity 6.3 LTS (6000.3.9f1)**. Open [the gameplay scene](Assets/GokilKisah/Scenes/MainShop.unity) and press Play.

- **WASD** or arrow keys to move, **Shift** to sprint, **E** or **Space** to interact, and **Esc** for settings.
- **1**, **2**, and **3** order your partner to cover the till, restock, or mop. While restocking, the same keys place packs.
- **Boss Practice** on the title screen lets you play any of the four existing encounters without spending campaign progress.
- Enable touch controls under **Settings → Gameplay**.
- **TokTokMart → UI → Open UI Layout Editor** previews the menus, punch cards, HUD, and editable task layouts. See [Editing the UI](UI-ADJUSTMENTS.md).
- Use **File → Build Profiles** to configure a player build.

See the [art and audio credits](Assets/GokilKisah/Documentation/ASSET-CREDITS.md) and [historical release notes](RELEASE-NOTES-0.5.0.md).

## Project layout

| Folder | Contents |
| --- | --- |
| Assets/GokilKisah/Scenes | Playable Unity scene |
| Assets/GokilKisah/Scripts | Core, Shop, Actors, Encounters, Input, UI, Rendering, and Diagnostics. Partial controller files use StoreGameController.Feature.cs. |
| Assets/GokilKisah/Editor | Asset import, scene migrations, build tools, diagnostics, and the UI workspace |
| Assets/GokilKisah/Resources | Runtime art, audio, fonts, and UI prefabs |
| Assets/GokilKisah/Rendering | Shaders and volume profiles |
| Assets/GokilKisah/ArtSources | Original artwork |
| Assets/GokilKisah/Archive/UI | Stored Canvas template and retired UI artwork |

See the [shop editing guide](Assets/GokilKisah/Documentation/EDITING-GUIDE.md) for hierarchy and scene workflows.
