#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEngine;

namespace GokilKisah
{
    public sealed partial class StoreGameController
    {
        public IReadOnlyCollection<TokMartCanvasElement> CollectUiPreview(
            TokMartCanvas canvas, string screen, bool touch, bool duringShift, bool showVariants)
        {
            editableUI = canvas;
            InitializeInterfaceFonts();
            showTouchControls = touch || screen == "DrawMobileControls_0";
            campaignActive = duringShift;
            CurrentLevel = 13;
            served = 2;
            stockActions = 1;
            hazardsCleared = 1;
            chaos = 19;
            levelResults = true;
            levelFailure = "The shop closed before all targets were met.";
            receiptItemsText = "Kopi\nKeropok";
            receiptPricesText = "RM 2\nRM 3";
            taskCombo = showVariants ? 2 : 0;
            taskFeedback = showVariants ? "Nice work!" : "";
            replay = showVariants && screen == "DrawSettings3_0";
            customerQueue.Clear();
            encounter = Encounter.Store;
            if (showVariants && (screen == "ShiftHud_0" || screen == "DrawMobileControls_0"))
            {
                customerQueue.Add(new Shopper());
                encounter = Encounter.KKung;
            }

            var matrix = GUI.matrix;
            var color = GUI.color;
            bool enabled = GUI.enabled;
            try
            {
                GUI.matrix = Matrix4x4.identity;
                GUI.color = Color.white;
                GUI.enabled = true;
                return canvas.CollectVisibleElements(() => DrawUiPreview(screen, duringShift));
            }
            finally
            {
                GUI.matrix = matrix;
                GUI.color = color;
                GUI.enabled = enabled;
                nativeGroupOffset = Vector2.zero;
                editableUI = null;
            }
        }

        void DrawUiPreview(string screen, bool duringShift)
        {
            if (screen.StartsWith("DrawSettings", StringComparison.Ordinal))
            {
                settingsTab = screen["DrawSettings".Length] - '0';
                settingsOpen = true;
                if (duringShift) DrawSettings();
                else DrawNovemberMenu();
                return;
            }

            settingsOpen = false;
            switch (screen)
            {
                case "ArtMenu_0": DrawNovemberMenu(); break;
                case "DrawArcadeSelection_0": DrawArcadeSelection(); break;
                case "ShiftBrief_0": DrawShiftBriefing(); break;
                case "ShiftHud_0": DrawNovemberHud(); break;
                case "DrawMobileControls_0":
                    DrawNovemberHud();
                    DrawMobileControls();
                    break;
                case "DrawSkill1_0": skillType = 1; DrawSkill(); break;
                case "DrawSkill2_0": skillType = 2; DrawSkill(); break;
                case "DrawGameOver_0": DrawGameOver(); break;
            }
        }
    }
}
#endif
