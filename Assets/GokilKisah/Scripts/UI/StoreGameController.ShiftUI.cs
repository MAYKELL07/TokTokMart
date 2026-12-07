using System.Collections.Generic;
using UnityEngine;
namespace GokilKisah
{
    public sealed partial class StoreGameController
    {
        int timingMistakes,chosenLevel,mapPage,mapSelection=1,lastCountdown=-1;
        bool milestoneCleared,levelMapOpen,scoreGuideOpen,taskFeedbackFailed;
        float taskElapsed,taskLastAttempt=-1;
        const int LevelsPerPage=20;
        int HighestUnlocked=>CampaignResumeLevel;
        string BestKey(int level,string value)=>"TokMart.Level."+level+"."+value;
        ShiftScore Rating(bool complete)=>new ShiftScore(Targets,served,stockActions,hazardsCleared,CurrentLevel%5==0,milestoneCleared,priceMistakes,timingMistakes,missedCustomers,shiftTime,chaos,complete);
        void SaveLevelBest()
        {
            var score=Rating(true);
            PlayerPrefs.SetInt(BestKey(CurrentLevel,"Stars"),Mathf.Max(PlayerPrefs.GetInt(BestKey(CurrentLevel,"Stars")),score.stars));
            PlayerPrefs.SetInt(BestKey(CurrentLevel,"Score"),Mathf.Max(PlayerPrefs.GetInt(BestKey(CurrentLevel,"Score")),score.total));
            PlayerPrefs.Save();
        }
        void OpenLevelMap()
        {chosenLevel=0;mapSelection=CampaignResumeLevel;mapPage=(mapSelection-1)/LevelsPerPage;levelMapOpen=true;mapVisualDirty=true;}
        void DrawStars(Rect r,int earned,string id,int size=50)
        {using(NativeUiScope(id,"Three stars")){for(int i=0;i<3;i++){GUI.color=i<earned?Color.white:new Color(.25f,.30f,.29f,.45f);EditableTexture(new Rect(r.x+i*(size+9),r.y,size,size),InvoiceStar(),ScaleMode.ScaleToFit);}GUI.color=Color.white;}}
        static string ClockText(float seconds){int n=Mathf.CeilToInt(Mathf.Max(0,seconds));return (n/60)+":"+(n%60).ToString("00");}
        void DrawScoreGuide()
        {using(NativeUiScope("StarHint","Star hint")){
            Shade();if(NativeUiReady)editableUI.Button(new Rect(0,0,1600,900),true,NativeMatrix);
            Sticker(new Rect(440,245,720,410),arcadeCream,true,5);
            DrawStars(new Rect(660,274,280,78),3,"HintStars",76);
            ArcadeText(new Rect(470,375,660,55),"MAKE IT A GREAT SHIFT",35,arcadeNavy,TextAnchor.MiddleCenter);
            Text(new Rect(490,449,620,75),"Finish your goals. Be quick and accurate.\nKeep the shop tidy for more stars!",26,arcadeNavy,FontStyle.Normal,TextAnchor.MiddleCenter);
            if(UiButton(new Rect(610,558,380,60),"GOT IT",arcadeGold,28)){scoreGuideOpen=false;ReleaseMobileControls();heldKeys.Clear();}
        }}
        void DrawShiftBriefing(bool focusPaused = false)
        {
            using (NativeUiScope("ShiftBrief", "Shift briefing"))
            {
                if (focusPaused)
                {
                    Shade();
                    Sticker(new Rect(405, 340, 790, 210), arcadeCream, true, 5);
                    ArcadeText(new Rect(430, 378, 740, 65), "ON A BREAK", 42, arcadeNavy, TextAnchor.MiddleCenter);
                    Text(new Rect(430, 452, 740, 58), "Return to the shop to carry on.", 25, arcadeTeal,
                        FontStyle.Bold, TextAnchor.MiddleCenter);
                    return;
                }

                using (RuntimeUiScope("BriefingLayout", "Shift briefing layout"))
                {
                    Shade("Backdrop");
                    Sticker(new Rect(277, 157, 1046, 588), arcadeCream, true, 5, "Board");
                    Sticker(new Rect(395, 131, 810, 88), arcadeCream, false, 3, "TitleStrip");
                    string title = "/  " + Targets.Title.ToUpperInvariant();
                    int titleSize = 37;
                    float titleWidth = ArcadeStyle(titleSize, TextAnchor.MiddleLeft).CalcSize(new GUIContent(title)).x;
                    if (titleWidth > 510)
                    {
                        titleSize = Mathf.FloorToInt(titleSize * 510 / titleWidth);
                        titleWidth = ArcadeStyle(titleSize, TextAnchor.MiddleLeft).CalcSize(new GUIContent(title)).x;
                    }
                    float headingX = 800 - (226 + titleWidth) / 2;
                    ArcadeText(new Rect(headingX, 145, 130, 59), "SHIFT", 39, arcadeNavy,
                        TextAnchor.MiddleLeft, uiKey: "ShiftLabel");
                    ArcadeText(new Rect(headingX + 136, 145, 77, 59), CurrentLevel.ToString("00"), 52, arcadeCoral,
                        TextAnchor.MiddleCenter, uiKey: "ShiftNumber");
                    ArcadeText(new Rect(headingX + 226, 145, titleWidth + 4, 59), title, titleSize,
                        arcadeNavy, TextAnchor.MiddleLeft, uiKey: "ShiftName");

                    Text(new Rect(385, 234, 830, 96), Targets.Hint, 32, arcadeTeal, FontStyle.Bold,
                        TextAnchor.MiddleCenter, "Hint");
                    float serveX = StockGoal > 0 ? 303 : CleanGoal > 0 ? 470 : 637;
                    BriefingGoal(serveX, "SERVE", "CoinJarIcon", ServeGoal);
                    if (StockGoal > 0) BriefingGoal(637, "RESTOCK", "StockIcon01", StockGoal);
                    if (CleanGoal > 0) BriefingGoal(StockGoal > 0 ? 971 : 804, "CLEAN", "PuddleIcon01", CleanGoal);

                    ArtImage(new Rect(580, 545, 58, 58), "TimerIcon01", "ClosingTimer");
                    ArcadeText(new Rect(651, 549, 208, 51), "CLOSING IN", 34, arcadeNavy, uiKey: "ClosingLabel");
                    ArcadeText(new Rect(874, 549, 150, 51), ClockText(ShiftBudget), 37, arcadeCoral, uiKey: "ClosingValue");
                    if (mandatoryBossPending)
                        Text(new Rect(500, 605, 600, 28), "BOSS  /  " + scenarioTitles[(int)MilestoneBoss(CurrentLevel)],
                            22, arcadeTeal, FontStyle.Bold, TextAnchor.MiddleCenter, "Boss");
                    if (UiButton(new Rect(506, 649, 588, 72), "LET'S OPEN!", arcadeGold, 32, "Open"))
                        StartBriefedShift();
                }
            }
        }

        void BriefingGoal(float x, string label, string art, int count)
        {
            using (NativeUiScope(label, label + " target"))
            {
                Panel(new Rect(x, 373, 325, 155), arcadeLinen);
                ArtImage(new Rect(x + 48, 384, 100, 91), art, "Icon");
                ArcadeText(new Rect(x + 157, 390, 52, 74), "×", 43, arcadeNavy, TextAnchor.MiddleCenter, uiKey: "Multiply");
                ArcadeText(new Rect(x + 213, 388, 66, 78), count.ToString(), 60, arcadeCoral,
                    TextAnchor.MiddleLeft, uiKey: "Count");
                ArcadeText(new Rect(x + 15, 468, 295, 53), label, 38, arcadeNavy, TextAnchor.MiddleCenter, uiKey: "Label");
            }
        }
        void ResetShiftFeedback(){taskElapsed=0;taskLastAttempt=-1;lastCountdown=-1;taskFeedbackFailed=false;scoreGuideOpen=false;}
        float TaskBudget=>skillType==1?30:24;
        void RecordTaskMiss(string reason)
        {if(campaignActive)timingMistakes++;taskFeedbackFailed=true;skillFlash=Time.unscaledTime+.45f;taskFeedback=reason+". Try again!";PlaySound("Miss");}
        void TickShiftFeedback(float dt)
        {
            float left=ShiftBudget-shiftTime;
            if(InTraining)return;
            if(skillType>0){taskElapsed+=dt;if(taskElapsed>=TaskBudget){RecordTaskMiss("Task timed out");skillType=-1;Toast("Task timed out");}}
            if(campaignActive&&left<=30&&left+dt>30)Toast("Closing in 30s");
            if(campaignActive&&left<=10&&left+dt>10)Toast("Closing in 10s");
            int seconds=Mathf.CeilToInt(skillType>0?TaskBudget-taskElapsed:encounter==Encounter.Bo&&!resolved&&!canKicked?boRemaining:left);
            int warning=skillType>0||encounter==Encounter.Bo?5:10;
            if(seconds>0&&seconds<=warning&&seconds!=lastCountdown)PlaySound("Click",.65f);
            lastCountdown=seconds;
        }
        void DrawTaskCountdown(Rect r)
        {using(NativeUiScope("TaskDeadline","Task time remaining")){
            float left=Mathf.Max(0,TaskBudget-taskElapsed);Fill(r,arcadeNavy);Fill(new Rect(r.x,r.y,r.width*left/TaskBudget,r.height),left<=5?arcadeCoral:arcadeTeal);
            ArcadeText(new Rect(r.x,r.y-1,r.width,r.height+2),InTraining?"PRACTICE":"TIME LEFT "+Mathf.CeilToInt(left)+"s",16,arcadeCream,TextAnchor.MiddleCenter);
        }}
        void HudTaskRow(float y, string label, string icon, float progress, string value, Color fill)
        {
            using (NativeUiScope(label, label + " progress"))
            {
                ArtImage(new Rect(28, y, 46, 46), icon, "Icon");
                ArcadeText(new Rect(82, y, 170, 23), label, 20, arcadeCream,
                    TextAnchor.MiddleLeft, true, "Label");
                ArcadeText(new Rect(249, y, 65, 23), value, 17, arcadeCream,
                    TextAnchor.MiddleRight, true, "Value");
                Panel(new Rect(82, y + 26, 232, 15), arcadeNavy, uiKey: "Border");
                Panel(new Rect(85, y + 29, 226, 9), arcadeCream, uiKey: "Track");
                if (progress > 0)
                    Panel(new Rect(85, y + 29, 226 * Mathf.Clamp01(progress), 9), fill, uiKey: "Progress");
            }
        }

        void DrawNovemberHud()
        {
            using(NativeUiScope("ShiftHud","Shift HUD"))
            {
                var canvas=GUI.matrix;
                GUI.matrix=HudMatrix(canvas,new Vector2(26,24));
                using (RuntimeUiScope("CompactHud", "Keeper and shop tasks"))
                {
                    DrawMinimap(new Rect(25, 18, 131, 131));
                    ArtImage(new Rect(158, 24, 190, 190f * 431 / 843), "DayTimer01", "DayTimer");
                    string day = CurrentLevel.ToString("00");
                    ArcadeText(new Rect(292, 36, 31, 28), day, day.Length > 2 ? 13 : 17, arcadeNavy,
                        TextAnchor.MiddleCenter, uiKey: "Day");
                    float left = Mathf.Max(0, ShiftBudget - shiftTime);
                    ArcadeText(new Rect(225, 69, 119, 38), ClockText(left), 24, left <= 30 ? arcadeAlertText : arcadeCream,
                        TextAnchor.MiddleCenter, uiKey: "Time");

                    var green = new Color32(97, 219, 64, 255);
                    float rowY = 156;
                    if (CleanGoal > 0)
                    {
                        HudTaskRow(rowY, "Cleanup", "PuddleIcon01", (float)hazardsCleared / CleanGoal,
                            Mathf.Min(hazardsCleared, CleanGoal) + "/" + CleanGoal, green);
                        rowY += 53;
                    }
                    HudTaskRow(rowY, "Hazard", "HazardIcon01", chaos / 100, Mathf.RoundToInt(chaos) + "%",
                        chaos > 60 ? arcadeCoral : green);
                    HudTaskRow(rowY + 53, "Checkout", "CheckoutIcon01", (float)served / ServeGoal,
                        Mathf.Min(served, ServeGoal) + "/" + ServeGoal, green);
                    if (StockGoal > 0)
                        HudTaskRow(rowY + 106, "Restock", "StockIcon01", (float)stockActions / StockGoal,
                            Mathf.Min(stockActions, StockGoal) + "/" + StockGoal, green);
                }

                GUI.matrix = HudMatrix(canvas, new Vector2(1573, 24));
                using (RuntimeUiScope("TillSummary", "Customers and takings"))
                {
                    ArtImage(new Rect(1355, 24, 143, 47), "CustomerCount01", "Customers");
                    ArcadeText(new Rect(1398, 26, 93, 38), Mathf.Min(served, ServeGoal) + "/" + ServeGoal, 19,
                        arcadeCoral, TextAnchor.MiddleCenter, uiKey: "CustomersValue");
                    ArtImage(new Rect(1280, 74, 216, 58), "MoneyCount01", "Money");
                    ArcadeText(new Rect(1288, 76, 150, 45), Ringgit(InvoiceTotal), 20, arcadeNavy,
                        TextAnchor.MiddleCenter, uiKey: "MoneyValue");
                }
                ArtImage(new Rect(1512,23,58,63),"PauseButton01",uiKey:"PauseIcon");
                using(NativeUiScope("Pause","Open settings"))
                    if(InterfaceButton(new Rect(1502,18,75,74)))SetSettingsOpen(true);
                if(customerQueue.Count>0)
                {
                    using(NativeUiScope("Queue","Queue patience"))
                    {
                        float soonest=CustomerPatience;
                        foreach(var c in customerQueue)soonest=Mathf.Min(soonest,CustomerPatience-c.timer);
                        Panel(new Rect(1280,139,290,43),soonest<15?arcadeCoral:arcadeNavy);
                        ArcadeText(new Rect(1290,143,270,35),"QUEUE "+customerQueue.Count+"  /  "+Mathf.CeilToInt(Mathf.Max(0,soonest))+"s",
                            19,arcadeCream,TextAnchor.MiddleCenter);
                    }
                }

                GUI.matrix=canvas;
                bool hasNotice=Time.unscaledTime<noticeUntil&&!string.IsNullOrEmpty(notice);
                Panel(new Rect(606,23,388,49),arcadeNavy,uiKey:"Notice");
                ArcadeText(new Rect(618,26,364,43),hasNotice?notice:Targets.Title,21,
                    hasNotice?arcadeGold:arcadeCream,TextAnchor.MiddleCenter,uiKey:"NoticeText");
                if(encounter!=Encounter.Store)
                {
                    using(NativeUiScope("Encounter","Encounter status"))
                    {
                        Panel(new Rect(470,151,660,49),resolved?arcadeTeal:arcadeCoral);
                        ArcadeText(new Rect(485,157,630,36),resolved?"ALL CLEAR!":ActiveEncounterObjective(),
                            21,arcadeCream,TextAnchor.MiddleCenter);
                    }
                }
            }
        }
    }
}
