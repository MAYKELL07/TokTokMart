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

Scene previews use the same screen visibility rules as Play Mode. **Touch layout**, **Settings during a shift**, and **Show alerts and task progress** expose alternate states. Text, artwork, and positions in Edit Mode are the authored values. During Play Mode, live counters, timers, progress fills, and responsive layout use actual gameplay values and the window size.

**Clear Preview** restores the original object visibility. Saving, switching prefab stages, and entering Play Mode also clear the preview. Use **Save and Play** to check a saved layout at the gameâ€™s current resolution. **Validate UI References** checks Canvas bindings and prefab references without changing scene or asset files.

**Bind Game Data** updates the properties that still match their authored defaults, such as the text of a counter. Changing a color, font, or texture keeps your authored choice. **Animate Layout** allows the binding to offset or resize a gauge or other moving element. **Hide From Game** hides a Canvas element and its children in previews and gameplay. Use **Disable Interaction** on a button or slider to keep it disabled across gameplay states.
