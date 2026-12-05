using UnityEngine;

namespace GokilKisah
{
    public sealed partial class StoreGameController
    {
        bool bossPractice;

        void StartBossPractice(Encounter boss)
        {
            if (boss == Encounter.Store) return;
            if (demoRoutine != null) StopCoroutine(demoRoutine);
            demoRoutine = null;
            replay = false;
            SetSettingsOpen(false);
            ResetRun(boss);
            bossPractice = true;
            mainMenu = false;
            selected = true;
            shiftBriefOpen = true;
            playerVelocity = Vector2.zero;
        }

        void DrawBossPracticeBrief()
        {
            using (RuntimeUiScope("BossBrief", "Encounter practice briefing"))
            {
                Shade();
                Sticker(new Rect(355, 231, 890, 420), arcadeCream);
                ArcadeText(new Rect(390, 275, 820, 74), scenarioTitles[(int)encounter].ToUpperInvariant(),
                    47, arcadeNavy, TextAnchor.MiddleCenter);
                Text(new Rect(420, 370, 760, 91), scenarioDescriptions[(int)encounter], 27,
                    arcadeTeal, FontStyle.Bold, TextAnchor.MiddleCenter);
                if (UiButton(new Rect(442, 519, 374, 70), "START ENCOUNTER", arcadeGold, 25, "StartEncounter")) StartBriefedShift();
                if (UiButton(new Rect(838, 519, 310, 70), "BOSS SELECT", arcadeCream, 23)) BackToBossPractice();
            }
        }

        void DrawBossPracticeHud()
        {
            using (RuntimeUiScope("BossPracticeHud", "Active encounter objective"))
            {
                Panel(new Rect(424, 23, 752, 60), arcadeNavy, true);
                Text(new Rect(440, 27, 720, 52), ActiveEncounterObjective(), 22, arcadeCream,
                    FontStyle.Bold, TextAnchor.MiddleCenter);
                if (EncounterDestination(out var destination, out var label)) DrawDestinationDirection(destination, label);
                if (UiButton(new Rect(1400, 24, 174, 54), "PAUSE", arcadeCream, 20)) SetSettingsOpen(true);
            }
        }

        void DrawBossPracticeResults()
        {
            using (RuntimeUiScope("BossResults", "Encounter practice results"))
            {
                Shade();
                Sticker(new Rect(374, 238, 852, 422), arcadeCream);
                ArcadeText(new Rect(408, 292, 784, 76), resolved ? "ENCOUNTER CLEARED" : "TIME RAN OUT",
                    48, resolved ? arcadeTeal : arcadeCoral, TextAnchor.MiddleCenter);
                Text(new Rect(417, 390, 766, 64), scenarioTitles[(int)encounter] + "  /  " + ClockText(shiftTime),
                    27, arcadeNavy, FontStyle.Bold, TextAnchor.MiddleCenter);
                if (UiButton(new Rect(447, 522, 352, 71), "PLAY AGAIN", arcadeGold, 25, "RetryEncounter")) StartBossPractice(encounter);
                if (UiButton(new Rect(821, 522, 334, 71), "BOSS SELECT", arcadeCream, 23)) BackToBossPractice();
            }
        }

        void BackToBossPractice()
        {
            ReturnToMainMenu();
            settingsTab = 3;
            SetSettingsOpen(true);
        }
    }
}
