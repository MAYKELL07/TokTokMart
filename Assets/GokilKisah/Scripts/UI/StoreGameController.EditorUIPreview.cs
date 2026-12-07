#if UNITY_EDITOR
using System;
using UnityEngine;

namespace GokilKisah
{
    public sealed partial class StoreGameController
    {
        // The caller supplies a temporary Canvas. All gameplay bindings apply to that copy.
        public void RenderUiLayoutPreview(TokMartCanvas canvas, string screen, bool touch, bool duringShift, bool showVariants)
        {
            editableUI = canvas;
            InitializeInterfaceFonts();
            LoadControlSettings();
            textScale = PlayerPrefs.GetFloat("TokMart.Text", 1);
            showTouchControls = touch || screen == "DrawMobileControls_0";
            campaignActive = duringShift || screen is "ShiftBrief_0" or "ShiftHud_0" or "DrawMobileControls_0";
            selected = true;
            CurrentLevel = screen == "ShiftBrief_0" ? 1 : 13;
            served = 2;
            stockActions = 1;
            hazardsCleared = 1;
            chaos = showVariants ? 68 : 19;
            salesCents = 1270;
            shiftTime = ShiftBudget - (showVariants ? 27 : 132);
            levelResults = true;
            levelFailure = "The shop closed before all targets were met.";
            receiptItemsText = "Kopi\nKeropok";
            receiptPricesText = "RM 2\nRM 3";
            taskCombo = showVariants ? 2 : 0;
            skillClock = showVariants ? .43f : 0;
            bool checkout = screen == "DrawSkill1_0";
            taskElapsed = showVariants ? (checkout ? 26 : 9) : 0;
            taskFeedback = showVariants ? (checkout ? "Check the total and try again." : "Nice work!") : "";
            customerQueue.Clear();
            encounter = Encounter.Store;
            eventStarted = showVariants;
            shiftEvent = ShiftEvent.LateDelivery;
            deliveryCrates = 2;
            eventClosesAt = shiftTime + 22;
            if (showVariants && (screen is "ShiftHud_0" or "DrawMobileControls_0"))
            {
                customerQueue.Add(new Shopper { timer = CustomerPatience - 12 });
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
                canvas.RenderLayoutPreview(() => DrawUiPreview(screen, duringShift, showVariants));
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

        public void ReleaseUiLayoutPreviewAssets()
        {
            foreach (var icon in arcadeIcons.Values) DestroyImmediate(icon);
            arcadeIcons.Clear();
            if (invoiceStar) DestroyImmediate(invoiceStar);
            if (roundedPanel) DestroyImmediate(roundedPanel);
            if (minimapTexture) DestroyImmediate(minimapTexture);
        }

        void DrawUiPreview(string screen, bool duringShift, bool showVariants)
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
            const string tutorialPrefix = "TutorialIntro";
            if (screen.StartsWith(tutorialPrefix, StringComparison.Ordinal) &&
                int.TryParse(screen.Substring(tutorialPrefix.Length), out int tutorialShift))
            {
                DrawTutorialIntro(tutorialShift, showVariants ? 1 : 0);
                return;
            }
            switch (screen)
            {
                case "ArtMenu_0": DrawNovemberMenu(); break;
                case "Onboarding_0": DrawOnboarding(); break;
                case "PartnerDialog_0": DrawPartnerDialog(new Vector2(800, 435)); break;
                case "DrawArcadeSelection_0": DrawArcadeSelection(); break;
                case "ShiftBrief_0": DrawShiftBriefing(); break;
                case "ShiftHud_0":
                case "DrawMobileControls_0":
                    DrawShiftHud();
                    if (TouchControlsActive) DrawMobileControls();
                    if (showVariants) DrawContextHint(previewTalk: true);
                    break;
                case "DrawSkill1_0": skillType = 1; DrawSkill(); break;
                case "DrawSkill2_0": skillType = 2; DrawSkill(); break;
                case "DrawGameOver_0": DrawGameOver(); break;
            }
        }
    }
}
#endif
