# Editing the TokTokMart UI

Open **TokTokMart â†’ UI â†’ Open UI Layout Editor** while the game is stopped. Choose a screen and edit its actual objects in the Hierarchy or Inspector. Use the Rect tool (**T**) to move a whole button group so the art and hit area stay together.

## Where UI edits are saved

| Screen | Edit here |
| --- | --- |
| Main Menu, Character Select, Shift Briefing, HUD, Touch HUD, Checkout, Cleaning, Game Over, Settings and Credits | The **Game UI Canvas** in [MainShop](Assets/GokilKisah/Scenes/MainShop.unity) |
| Choose a Shift, Shift Results and Shift Transition | [TokMartPunchCardUI.prefab](Assets/GokilKisah/Resources/UI/TokMartPunchCardUI.prefab) |
| Restock | [TokMartRestockUI.prefab](Assets/GokilKisah/Resources/UI/TokMartRestockUI.prefab) |
| Saved iterations, including the original restock screen | **Stored Canvas Layouts** in the editor window |

The focus-loss pause message reuses the authored Shift Briefing panel.

The [stored Canvas template](Assets/GokilKisah/Archive/UI/TokMartEditableUI.prefab) is also available under **Stored Canvas Layouts**. It is a separate template. Edit the scene Canvas to change the UI that MainShop currently loads.

## Previewing and saving

**Game UI Preview** renders the scene Canvas with sample counters, timers, progress, and gameplay-generated controls. Edit the selected screen in the Hierarchy or Inspector and the preview updates as you work. **Touch layout**, **Settings during a shift**, and **Show alerts and task progress** change the sample state. **First Shift** previews onboarding, **Helper Dialog** previews conversation options, and the **Tutorial** screens preview both lesson pages.

**Clear Preview** restores the original object visibility. Use **Save and Play** to check the UI in the Game view with the current resolution and live gameplay values. In Play Mode, **Select Live Canvas** selects the running Canvas. **Validate UI References** checks Canvas bindings and prefab references without changing scene or asset files.

**Bind Game Data** updates the properties that still match their authored defaults, such as the text of a counter. Changing a color, font, or texture keeps your authored choice. **Animate Layout** allows the binding to offset or resize a gauge or other moving element. **Hide From Game** hides a Canvas element and its children in previews and gameplay. Use **Disable Interaction** on a button or slider to keep it disabled across gameplay states.
