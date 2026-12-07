# TokTokMart

TokTokMart is a shop-management game with 32 campaign shifts. Serve customers, restock shelves, and clear hazards before closing. Every fifth shift brings a boss encounter.

Open **TokTokMart** in Unity Hub with **Unity 6.3 LTS (6000.3.9f1)**. Open [the gameplay scene](Assets/GokilKisah/Scenes/MainShop.unity) and press Play.

- **WASD** or arrow keys to move, **Shift** to sprint, **E** or **Space** to interact, and **Esc** for settings.
- Walk up to your helper and press **E**. In the dialog, choose **1** for Till, **2** for Mop, or **3** for Restock. While stocking a shelf yourself, the number keys place packs.
- Shifts 1-3 open with illustrated tutorials for checkout, mopping, and restocking. Boss shifts show how to handle their encounter before the shop opens.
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
