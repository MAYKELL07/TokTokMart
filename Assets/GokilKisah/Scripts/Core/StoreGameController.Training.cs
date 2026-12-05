using UnityEngine;

namespace GokilKisah
{
    public sealed partial class StoreGameController
    {
        static readonly string[] PracticeTitles = { "CHECKOUT", "RESTOCKING", "CLEANING" };
        static readonly string[] PracticeIcons = { "CheckoutIcon01", "StockIcon01", "PuddleIcon01" };
        static readonly string[] PracticeBriefs =
        {
            "Ring up a shopper. Read the receipt, enter the amount, and press Charge.",
            "Pick up a crate in the stockroom, bring it to a low shelf, and fill the slots.",
            "Find the puddle. Hit the green zone twice to mop it up."
        };

        PracticeTask practiceTask;
        const string OnboardingSave = "TokMart.OnboardingSeen";
        bool trainingMenu, practiceComplete, onboardingOpen;

        void StartFromMenu()
        {
            if (!PlayerPrefs.HasKey(OnboardingSave) && !PlayerPrefs.HasKey(LevelSave) && CampaignResumeLevel == 1)
            {
                onboardingOpen = true;
                return;
            }
            ShowKeeperSelection();
        }

        void MarkOnboardingSeen()
        {
            if (PlayerPrefs.HasKey(OnboardingSave)) return;
            PlayerPrefs.SetInt(OnboardingSave, 1);
            PlayerPrefs.Save();
        }

        void ShowKeeperSelection()
        {
            if (InTraining) ResetRun(Encounter.Store);
            onboardingOpen = trainingMenu = false;
            mainMenu = false;
            selected = false;
        }

        void DrawOnboarding()
        {
            using (RuntimeUiScope("Onboarding", "First shift options"))
            {
                Shade();
                Sticker(new Rect(353, 218, 894, 464), arcadeCream);
                ArcadeText(new Rect(390, 258, 820, 64), "YOUR FIRST SHIFT", 46, arcadeNavy, TextAnchor.MiddleCenter);
                Text(new Rect(430, 352, 740, 90), "Practice checkout, restocking, and cleaning in three short lessons, or open the shop now.",
                    25, arcadeTeal, FontStyle.Bold, TextAnchor.MiddleCenter);
                if (UiButton(new Rect(416, 514, 374, 69), "START PRACTICE", arcadeGold, 26))
                {
                    MarkOnboardingSeen();
                    QueueShiftTransition(() => BeginTraining(PracticeTask.Checkout));
                }
                if (UiButton(new Rect(810, 514, 374, 69), "GO TO CAMPAIGN", arcadeCream, 26))
                {
                    MarkOnboardingSeen();
                    ShowKeeperSelection();
                }
                if (UiButton(new Rect(660, 609, 280, 44), "BACK TO MENU", arcadeCream, 18)) onboardingOpen = false;
            }
        }
        int trainingShelf;
        Vector2 practiceSpill;

        void BeginTraining(PracticeTask task)
        {
            ResetRun(Encounter.Store);
            mainMenu = false;
            selected = true;
            onboardingOpen = trainingMenu = practiceComplete = false;
            practiceTask = task;
            shiftBriefOpen = true;
            player = playerStart;
            while (spills.Count > 0) ClearSpill(spills.Count - 1);

            switch (task)
            {
                case PracticeTask.Checkout:
                    var shopper = SpawnCustomer();
                    shopper.basket = 1;
                    shopper.items.Add(0);
                    shopper.state = ShopperState.Queuing;
                    shopper.position = shopper.goal = QueuePoint(0);
                    customerQueue.Add(shopper);
                    player = checkout;
                    break;
                case PracticeTask.Restock:
                    player = supply;
                    trainingShelf = 0;
                    float closest = float.MaxValue;
                    for (int i = 0; i < sceneShelves.Length; i++)
                    {
                        float distance = (ShelfPoint(i) - supply).sqrMagnitude;
                        if (distance >= closest) continue;
                        trainingShelf = i;
                        closest = distance;
                    }
                    shelfStock[trainingShelf] = 0;
                    break;
                case PracticeTask.Cleaning:
                    practiceSpill = initialSpillPositions.Count > 0 ? initialSpillPositions[0] : playerStart;
                    TrySpawnSpill(practiceSpill);
                    break;
            }
        }

        void TickTraining()
        {
            if (!InTraining || practiceComplete || skillType >= 0) return;
            practiceComplete = practiceTask switch
            {
                PracticeTask.Checkout => served > 0,
                PracticeTask.Restock => stockActions > 0,
                PracticeTask.Cleaning => hazardsCleared > 0,
                _ => false
            };
            if (!practiceComplete) return;
            playerVelocity = Vector2.zero;
            ReleaseMobileControls();
            heldKeys.Clear();
            PlaySound("Confirm", .70f);
        }

        Vector2 PracticeTarget => practiceTask switch
        {
            PracticeTask.Checkout => checkout,
            PracticeTask.Restock => carryingCrate ? ShelfPoint(trainingShelf) : supply,
            _ => practiceSpill
        };

        string TrainingInstruction()
        {
            string use = MobileInterface ? "Tap Interact" : "Press E";
            switch (practiceTask)
            {
                case PracticeTask.Checkout: return use + " at the checkout to open the receipt.";
                case PracticeTask.Restock:
                    return carryingCrate ? "Follow the marker to the shelf and open the crate." : use + " to pick up a crate.";
                default: return "Follow the marker to the puddle. " + use + " to start mopping.";
            }
        }

        string PracticeDestination => practiceTask == PracticeTask.Restock ? (carryingCrate ? "SHELF" : "CRATE") :
            practiceTask == PracticeTask.Checkout ? "TILL" : "SPILL";

        void DrawTrainingTarget()
        {
            Vector2 point = PracticeTarget;
            float lift = ReducedMotion ? 0 : 8 * Mathf.Sin(Time.unscaledTime * 5);
            var badge = new Rect(point.x - 48, point.y - 98 + lift, 96, 39);
            Panel(badge, arcadeNavy, true);
            ArcadeText(badge, PracticeDestination, 21, arcadeGold, TextAnchor.MiddleCenter);
            ArcadeText(new Rect(point.x - 18, badge.yMax - 6, 36, 30), "v", 21, arcadeGold, TextAnchor.MiddleCenter, true);
        }

        void DrawPracticeHud()
        {
            using (RuntimeUiScope("PracticeHud", "Practice instructions"))
            {
                var rect = new Rect(472, 26, 656, 56);
                Panel(rect, arcadeNavy, true);
                Text(new Rect(488, 31, 624, 46), TrainingInstruction(), 22, arcadeCream,
                    FontStyle.Bold, TextAnchor.MiddleCenter);
                DrawDestinationDirection(PracticeTarget, PracticeDestination);
                if (UiButton(new Rect(1400, 24, 174, 54), "PAUSE", arcadeCream, 20))
                    SetSettingsOpen(true);
            }
        }

        void DrawDestinationDirection(Vector2 target, string destination)
        {
            Vector3 screen = shop.worldCamera.WorldToScreenPoint(ShopLayout.ToWorld(target));
            Vector3 point = interfaceCanvasMatrix.inverse.MultiplyPoint3x4(new Vector3(screen.x, Screen.height - screen.y));
            var safeArea = new Rect(115, 132, 1370, 595);
            if (safeArea.Contains(point)) return;

            Vector2 edge = new Vector2(Mathf.Clamp(point.x, safeArea.xMin, safeArea.xMax),
                Mathf.Clamp(point.y, safeArea.yMin, safeArea.yMax));
            Vector2 direction = (Vector2)point - edge;
            string arrow = Mathf.Abs(direction.x) >= Mathf.Abs(direction.y) ? (direction.x < 0 ? "<" : ">") :
                direction.y < 0 ? "^" : "v";
            var badge = new Rect(edge.x - 72, edge.y - 21, 144, 42);
            using (NativeUiScope("Direction", "Off-screen destination"))
            {
                Panel(badge, arcadeNavy);
                ArcadeText(badge, destination + "  " + arrow, 21, arcadeGold, TextAnchor.MiddleCenter);
            }
        }

        void DrawTrainingMenu()
        {
            using (RuntimeUiScope("TrainingMenu", "Practice shifts"))
            {
                Shade();
                Sticker(new Rect(330, 138, 940, 620), arcadeCream);
                ArcadeText(new Rect(390, 171, 820, 62), "PRACTICE SHIFTS", 48, arcadeNavy, TextAnchor.MiddleCenter);
                Text(new Rect(394, 246, 812, 46), "Learn each job at your own pace.", 26, arcadeTeal,
                    FontStyle.Bold, TextAnchor.MiddleCenter);
                for (int i = 0; i < PracticeTitles.Length; i++)
                {
                    var row = new Rect(483, 315 + i * 100, 634, 72);
                    if (UiButton(row, PracticeTitles[i], i == 0 ? arcadeGold : new Color(.87f,.91f,.83f), 27,
                        "Lesson" + i))
                    {
                        PracticeTask task = (PracticeTask)(i + 1);
                        QueueShiftTransition(() => BeginTraining(task));
                    }
                    ArtImage(new Rect(row.x + 29, row.y + 12, 48, 48), PracticeIcons[i], "Icon" + i);
                }
                if (UiButton(new Rect(471, 641, 312, 61), "BOSS PRACTICE", arcadeGold, 22))
                {
                    trainingMenu = false;
                    settingsTab = 3;
                    SetSettingsOpen(true);
                }
                if (UiButton(new Rect(815, 641, 312, 61), "BACK TO MENU", arcadeCream, 22))
                    trainingMenu = false;
            }
        }

        void DrawTrainingCard()
        {
            using (RuntimeUiScope("TrainingCard", "Lesson card"))
            {
                Shade();
                Sticker(new Rect(369, 216, 862, 468), arcadeCream);
                int index = (int)practiceTask - 1;
                ArtImage(new Rect(760, 248, 80, 80), PracticeIcons[index]);
                ArcadeText(new Rect(408, 348, 784, 63), practiceComplete ? "PRACTICE COMPLETE" : PracticeTitles[index],
                    43, arcadeNavy, TextAnchor.MiddleCenter);
                Text(new Rect(444, 424, 712, 70),
                    practiceComplete ? "You can replay any lesson from the practice menu." : PracticeBriefs[index],
                    26, arcadeTeal, FontStyle.Bold, TextAnchor.MiddleCenter);
                string primary = !practiceComplete ? "LET'S PRACTICE" :
                    practiceTask == PracticeTask.Cleaning ? "PLAY CAMPAIGN" : "NEXT LESSON";
                if (UiButton(new Rect(477, 553, 395, 69), primary, arcadeGold, 25, "ContinueLesson"))
                {
                    if (!practiceComplete) StartBriefedShift();
                    else if (practiceTask == PracticeTask.Cleaning)
                    {
                        MarkOnboardingSeen();
                        ShowKeeperSelection();
                    }
                    else
                    {
                        PracticeTask next = practiceTask + 1;
                        QueueShiftTransition(() => BeginTraining(next));
                    }
                }
                if (UiButton(new Rect(887, 553, 235, 69), "LESSON MENU", arcadeCream, 21, "BackToLessons"))
                {
                    ReturnToMainMenu();
                    trainingMenu = true;
                }
            }
        }
    }
}
