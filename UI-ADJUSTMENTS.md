# Editing the TokTokMart UI

1. Open [TokMartPitch](Assets/GokilKisah/Scenes/TokMartPitch.unity) with Play Mode stopped.
2. Choose **TokTokMart → UI → Open UI Layout Editor**.
3. Select a scene screen to preview it. Expand **TokMartEditableUI → Design (1600 × 900)** in the Hierarchy. Use the Rect tool (**T**) or the Inspector to adjust layout. Move whole button groups to keep artwork and click areas together.
4. Save the scene with **Ctrl+S** and enter Play Mode to check your edits.

**Choose a Shift**, **Shift Results**, and **Shift Transition** open the [punch-card prefab](Assets/GokilKisah/Resources/TokMartPunchCardUI.prefab) in Prefab Mode. Save the prefab with **Ctrl+S**, then click **Return to Scene Canvas** to edit another screen.

**Bind Game Data** connects a Canvas element to a changing value such as a counter or timer. **Animate Layout** controls movement and sizing of elements such as gauges. **Hide From Game** hides an element and its children in preview and play. The layout editor also exposes the main-menu fade and credits text.

The release-polish restock minigame builds its layout during play. Its row logic and design are in [RestockPanel.cs](Assets/GokilKisah/Scripts/RestockPanel.cs).
