using UnityEngine;

namespace GokilKisah
{
    public sealed partial class StoreGameController
    {
        enum TutorialDiagram { PicturePair, Receipt, MopTiming }

        readonly struct TutorialPage
        {
            public readonly string title, caption, leftArt, rightArt;
            public readonly TutorialDiagram diagram;

            public TutorialPage(string title, string caption, string leftArt = null, string rightArt = null,
                TutorialDiagram diagram = TutorialDiagram.PicturePair)
            {
                this.title = title;
                this.caption = caption;
                this.leftArt = leftArt;
                this.rightArt = rightArt;
                this.diagram = diagram;
            }
        }

        const string TutorialUiArt = "NovemberArt/UI/";
        const string TutorialProps = "NovemberArt/ShopProps/";
        const string TutorialShiftArt = "NovemberArt/ShiftArt/";
        const string TutorialActors = "OnlineArt/";

        static readonly string[] TutorialNames =
        {
            "CHECKOUT", "MOPPING", "RESTOCKING", "GOBLINS", "K-KUNG", "MISS SALMAH", "BO"
        };

        static readonly TutorialPage[][] TutorialDecks =
        {
            new TutorialPage[]
            {
                new("Open a receipt", "Wait for a shopper at the till. {Interact} to see their receipt.",
                    TutorialUiArt + "CheckoutIcon01", TutorialProps + "CashRegister01"),
                new("Charge the total", "Add the receipt prices. Enter the total and press Charge.",
                    diagram: TutorialDiagram.Receipt),
            },
            new TutorialPage[]
            {
                new("Find the spill", "Follow the arrow to the spill. {Interact} to start mopping.",
                    TutorialUiArt + "PuddleIcon01", TutorialShiftArt + "Mop"),
                new("Time each stroke", "Press Do It in the green zone. Land four strokes.",
                    diagram: TutorialDiagram.MopTiming),
            },
            new TutorialPage[]
            {
                new("Grab a crate", "Follow the arrow to the stockroom. {Interact} to pick up a crate.",
                    TutorialUiArt + "StorageBox01", TutorialUiArt + "StockIcon01"),
                new("Fill the shelf", "{Interact} at the marked shelf. Drag products into the empty slots.",
                    TutorialProps + "CanItems01", TutorialShiftArt + "StockSlot"),
            },
            new TutorialPage[]
            {
                new("Call Uncle Ray", "{Interact} at the phone to call Ray.",
                    TutorialProps + "Phone01", TutorialActors + "Ray_3_0"),
                new("Shoo the goblins", "{Interact} near a goblin to stun it so Ray can land a hit.",
                    TutorialActors + "Goblin_3_0", "EncounterArt/RayStrike"),
            },
            new TutorialPage[]
            {
                new("Find the breaker", "Go to the stockroom breaker. {Interact} to restore all three circuits.",
                    TutorialActors + "Idol_3_0", TutorialShiftArt + "Breaker"),
                new("Dodge the red marks", "Move clear of red floor markers before the attack lands.",
                    TutorialUiArt + "HazardIcon01", TutorialUiArt + "SprintButton01"),
            },
            new TutorialPage[]
            {
                new("Grab the nail gun", "Follow the arrow to the nail gun. {Interact} to pick it up.",
                    "EncounterArt/SalmahCharge", TutorialActors + "Gun"),
                new("Get behind her", "Dodge her rush. Get behind her and {interact} to fire.",
                    TutorialActors + "Salmah_3_0", TutorialActors + "Gun"),
            },
            new TutorialPage[]
            {
                new("Find the can", "Follow the arrow to the Ikan Iblis can before the timer runs out.",
                    TutorialProps + "IblisCan01", TutorialUiArt + "TimerIcon01"),
                new("Kick it back", "{Interact} next to each can to return it. Send back three.",
                    TutorialProps + "IblisCan01", TutorialUiArt + "InteractButton01"),
            },
        };

        int tutorialIntroPage = -1;

        static int TutorialDeckIndex(int level)
        {
            if (level <= 3) return level - 1;
            return level % 5 == 0 ? 2 + (int)MilestoneBoss(level) : -1;
        }

        void DrawTutorialIntro(int level, int pageIndex)
        {
            int deckIndex = TutorialDeckIndex(level);
            if (deckIndex < 0) return;
            var deck = TutorialDecks[deckIndex];
            var page = deck[pageIndex];
            bool lastPage = pageIndex == deck.Length - 1;
            string interaction = MobileInterface ? "tap Interact" : "press E";

            using (RuntimeUiScope("TutorialIntro", "Illustrated tutorial"))
            {
                Shade("Backdrop");
                Sticker(new Rect(297, 143, 1006, 612), arcadeCream, true, 5, "Board");
                Sticker(new Rect(495, 115, 610, 66), arcadeNavy, false, 3, "TitleStrip");
                ArcadeText(new Rect(505, 124, 590, 48), "SHIFT " + level.ToString("00") + "  /  " + TutorialNames[deckIndex],
                    28, arcadeCream, TextAnchor.MiddleCenter, uiKey: "Shift");
                ArcadeText(new Rect(359, 192, 882, 64), page.title, 46, arcadeNavy,
                    TextAnchor.MiddleCenter, uiKey: "PageTitle");

                DrawTutorialDiagram(page);
                string caption = page.caption.Replace("{Interact}", char.ToUpperInvariant(interaction[0]) + interaction.Substring(1))
                    .Replace("{interact}", interaction);
                Text(new Rect(422, 542, 756, 75), caption, 27, arcadeNavy,
                    FontStyle.Bold, TextAnchor.MiddleCenter, "Caption");

                if (UiButton(new Rect(354, 652, 171, 60), pageIndex == 0 ? "SKIP" : "BACK", arcadeLinen, 23, "BackOrSkip"))
                    tutorialIntroPage = pageIndex - 1;
                ArcadeText(new Rect(718, 657, 164, 48), (pageIndex + 1) + " / " + deck.Length,
                    24, arcadeTeal, TextAnchor.MiddleCenter, uiKey: "PageCount");
                if (UiButton(new Rect(1046, 652, 200, 60), lastPage ? "GOT IT" : "NEXT", arcadeGold, 25, "Continue"))
                    tutorialIntroPage = lastPage ? -1 : pageIndex + 1;
            }
        }

        void DrawTutorialDiagram(TutorialPage page)
        {
            using (NativeUiScope("Diagram", "Tutorial pictures"))
            {
                if (page.diagram == TutorialDiagram.MopTiming)
                {
                    Panel(new Rect(470, 276, 660, 240), arcadeLinen, uiKey: "Picture");
                    Panel(new Rect(532, 333, 536, 47), Color.white, uiKey: "Track",
                        artwork: GameArtLibrary.ShiftArtwork("CleanTrack"));
                    Panel(new Rect(708, 341, 183, 31), Color.white, uiKey: "GreenZone",
                        artwork: GameArtLibrary.ShiftArtwork("CleanZone"));
                    Panel(new Rect(790, 326, 20, 62), Color.white, uiKey: "Marker",
                        artwork: GameArtLibrary.ShiftArtwork("CleanMarker"));
                    for (int i = 0; i < 4; i++)
                        Panel(new Rect(696 + i * 56, 420, 41, 41), Color.white, uiKey: "Stroke",
                            artwork: GameArtLibrary.ShiftArtwork("CleanChecked"));
                    return;
                }

                var left = new Rect(478, 276, 238, 240);
                var right = new Rect(884, 276, 238, 240);
                Panel(left, arcadeLinen, uiKey: "LeftPicture");
                Panel(right, arcadeLinen, uiKey: "RightPicture");
                Icon(new Rect(761, 357, 78, 78), "arrowRight", arcadeTeal, "SequenceArrow");
                if (page.diagram == TutorialDiagram.Receipt)
                {
                    Sticker(new Rect(520, 308, 154, 174), arcadeCream, false, 3, "Receipt");
                    ArcadeText(new Rect(524, 326, 146, 50), "RM 4", 31, arcadeNavy, TextAnchor.MiddleCenter, uiKey: "FirstPrice");
                    ArcadeText(new Rect(524, 390, 146, 50), "+ RM 3", 31, arcadeNavy, TextAnchor.MiddleCenter, uiKey: "SecondPrice");
                    Sticker(new Rect(908, 310, 190, 170), arcadeTeal, false, 3, "Till");
                    Panel(new Rect(922, 326, 162, 57), arcadeNavy, uiKey: "TillDisplay");
                    ArcadeText(new Rect(922, 326, 162, 57), "RM 7", 33, arcadeGold, TextAnchor.MiddleCenter, uiKey: "Total");
                    Panel(new Rect(928, 404, 150, 51), arcadeGold, uiKey: "ChargeKey");
                    ArcadeText(new Rect(928, 404, 150, 51), "CHARGE", 23, arcadeNavy, TextAnchor.MiddleCenter, uiKey: "ChargeKeyText");
                    return;
                }

                TutorialPicture(new Rect(505, 298, 184, 196), page.leftArt, "FirstStep");
                TutorialPicture(new Rect(911, 298, 184, 196), page.rightArt, "SecondStep");
            }
        }

        readonly System.Collections.Generic.Dictionary<string, Texture2D> tutorialPictures = new();

        void TutorialPicture(Rect area, string resource, string key)
        {
            if (!tutorialPictures.TryGetValue(resource, out var picture))
                tutorialPictures[resource] = picture = Resources.Load<Texture2D>(resource);
            using (NativeUiScope(key, "Step artwork"))
                EditableTexture(area, picture, ScaleMode.ScaleToFit);
        }
    }
}
