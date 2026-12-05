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
        int HighestUnlocked=>Mathf.Max(1,PlayerPrefs.GetInt(UnlockSave,PlayerPrefs.GetInt(LevelSave,1)));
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
        {chosenLevel=0;mapSelection=Mathf.Clamp(PlayerPrefs.GetInt(LevelSave,1),1,Mathf.Min(HighestUnlocked,PunchCardUI.LastShift));mapPage=(mapSelection-1)/LevelsPerPage;levelMapOpen=true;mapVisualDirty=true;}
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
        void DrawShiftBriefing(bool focusPaused=false)
        {using(NativeUiScope("ShiftBrief","Shift briefing")){
            Shade();
            Sticker(focusPaused?new Rect(405,340,790,210):new Rect(305,166,990,566),arcadeCream,true,5);
            ArcadeText(focusPaused?new Rect(430,378,740,65):new Rect(340,187,920,65),
                focusPaused?"ON A BREAK":"SHIFT "+CurrentLevel.ToString("00")+"  /  "+Targets.Title,
                42,arcadeNavy,TextAnchor.MiddleCenter);
            Text(focusPaused?new Rect(430,452,740,58):new Rect(370,271,860,58),
                focusPaused?"Return to the shop to carry on.":Targets.Hint,25,arcadeTeal,FontStyle.Bold,TextAnchor.MiddleCenter);
            if(focusPaused)return;
            int[] goal={ServeGoal,StockGoal,CleanGoal};string[] labels={"SERVE","RESTOCK","CLEAN"};string[] icons={"CheckoutIcon01","StockCard01","PuddleIcon01"};
            for(int i=0;i<3;i++){var r=new Rect(370+i*295,355,270,135);Panel(r,new Color(.90f,.91f,.83f));ArtImage(new Rect(r.x+20,r.y+25,64,64),icons[i]);ArcadeText(new Rect(r.x+99,r.y+12,150,55),goal[i].ToString(),42,arcadeNavy,TextAnchor.MiddleCenter);ArcadeText(new Rect(r.x+90,r.y+74,165,35),labels[i],25,arcadeTeal,TextAnchor.MiddleCenter);}
            ArtImage(new Rect(397,523,42,42),"TimerIcon01",uiKey:"ClosingTimerIcon");
            Text(new Rect(370,524,860,42),"CLOSING IN "+ClockText(ShiftBudget)+(mandatoryBossPending?"  /  BOSS: "+scenarioTitles[(int)MilestoneBoss(CurrentLevel)]:"  /  QUICK, ACCURATE, TIDY!"),23,arcadeNavy,FontStyle.Bold,TextAnchor.MiddleCenter);
            if(UiButton(new Rect(520,617,560,70),"LET'S OPEN!",arcadeGold,32))StartBriefedShift();
        }}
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
            float left=Mathf.Max(0,TaskBudget-taskElapsed);Fill(r,new Color(.14f,.22f,.23f));Fill(new Rect(r.x,r.y,r.width*left/TaskBudget,r.height),left<=5?arcadeCoral:arcadeTeal);
            ArcadeText(new Rect(r.x,r.y-1,r.width,r.height+2),InTraining?"PRACTICE":"TIME LEFT "+Mathf.CeilToInt(left)+"s",16,arcadeCream,TextAnchor.MiddleCenter);
        }}
        void DrawTaskDrive()
        {using(NativeUiScope("TaskDrive","Task progress and icon")){
            var r=new Rect(412,351,36,74);ArtImage(r,"ProgressBar01");
            var progress=new Rect(417,357,26,62);
            using(NativeUiScope("","Fill"))
            {
                float amount=Mathf.Clamp01((float)taskCombo/MopHitsRequired);
                float height=progress.height*amount;
                EditableTextureUV(new Rect(progress.x,progress.yMax-height,progress.width,height),GameArtLibrary.UI("ProgressBar01a"),new Rect(0,0,1,amount));
            }
            ArtImage(new Rect(r.x+7,r.y+23,22,28),"PuddleIcon01");
        }}
        // The artwork exposes a transparent progress slot at these normalized coordinates.
        static Rect CardProgress(Rect card,float amount)
        {
            const float left=13f/221,right=208f/221,top=245f/274,bottom=259f/274;
            return new Rect(card.x+card.width*left,card.y+card.height*top,
                card.width*(right-left)*Mathf.Clamp01(amount),card.height*(bottom-top));
        }
        void HudCard(Rect card,string art,string label,string progress,float amount,Color fill)
        {
            using(NativeUiScope(label,"Task card "+label))
            {
                ArtImage(card,art);
                Fill(CardProgress(card,amount),fill,uiKey:"Progress");
                ArcadeText(new Rect(card.x,card.yMax+3,card.width,21),label.ToUpperInvariant(),15,arcadeCream,
                    TextAnchor.MiddleCenter,true,uiKey:"Label");
                int countSize=progress.Length>8?12:16;
                ArcadeText(new Rect(card.x-3,card.yMax+23,card.width+6,20),progress,countSize,arcadeCream,
                    TextAnchor.MiddleCenter,true,uiKey:"Value");
            }
        }

        void DrawNovemberHud()
        {
            using(NativeUiScope("ShiftHud","Shift HUD"))
            {
                var canvas=GUI.matrix;
                GUI.matrix=HudMatrix(canvas,new Vector2(26,24));
                ArtImage(new Rect(26,24,236,236f*431/843),"DayTimer01",uiKey:"DayTimer");
                string day=CurrentLevel.ToString();
                int daySize=day.Length<=2?20:day.Length==3?17:11;
                ArcadeText(new Rect(193,43,39,32),day,daySize,ink,TextAnchor.MiddleCenter,uiKey:"Day");
                float left=Mathf.Max(0,ShiftBudget-shiftTime);
                ArcadeText(new Rect(109,79,147,46),ClockText(left),30,left<=30?arcadeCoral:arcadeCream,
                    TextAnchor.MiddleCenter,uiKey:"Time");

                HudCard(new Rect(26,144,84,104),"CheckoutCard01","Serve",Mathf.Min(served,ServeGoal)+"/"+ServeGoal,
                    (float)served/ServeGoal,served>=ServeGoal?arcadeTeal:arcadeGold);
                HudCard(new Rect(128,144,84,104),"PuddleCard01","Clean",Mathf.Min(hazardsCleared,CleanGoal)+"/"+CleanGoal,
                    (float)hazardsCleared/CleanGoal,hazardsCleared>=CleanGoal?arcadeTeal:arcadeGold);
                HudCard(new Rect(230,144,84,104),"HazardCard01","Chaos",Mathf.RoundToInt(chaos)+"%",
                    chaos/100,chaos>60?arcadeCoral:arcadeGold);

                Panel(new Rect(26,301,288,52),arcadeCream,uiKey:"Restock");
                ArtImage(new Rect(37,309,28,28),"StockIcon01",uiKey:"RestockIcon");
                ArcadeText(new Rect(76,304,224,31),"RESTOCK "+Mathf.Min(stockActions,StockGoal)+"/"+StockGoal,20,arcadeNavy,uiKey:"RestockValue");
                GoalProgress(new Rect(37,339,266,6),stockActions,StockGoal,"RestockTrack");

                GUI.matrix=HudMatrix(canvas,new Vector2(1573,24));
                Panel(new Rect(1280,24,216,58),arcadeCream,uiKey:"Till");
                ArtImage(new Rect(1292,34,37,37),"CheckoutIcon01",uiKey:"TillIcon");
                ArcadeText(new Rect(1341,26,143,54),Ringgit(InvoiceTotal),25,arcadeNavy,uiKey:"TillValue");
                ArtImage(new Rect(1512,23,58,63),"PauseButton01",uiKey:"PauseIcon");
                using(NativeUiScope("Pause","Open settings"))
                    if(InterfaceButton(new Rect(1502,18,75,74)))SetSettingsOpen(true);
                if(customerQueue.Count>0)
                {
                    using(NativeUiScope("Queue","Queue patience"))
                    {
                        float soonest=CustomerPatience;
                        foreach(var c in customerQueue)soonest=Mathf.Min(soonest,CustomerPatience-c.timer);
                        Panel(new Rect(1280,94,290,43),soonest<15?arcadeCoral:arcadeNavy);
                        ArcadeText(new Rect(1290,98,270,35),"QUEUE "+customerQueue.Count+"  /  "+Mathf.CeilToInt(Mathf.Max(0,soonest))+"s",
                            19,arcadeCream,TextAnchor.MiddleCenter);
                    }
                }

                GUI.matrix=canvas;
                bool hasNotice=Time.unscaledTime<noticeUntil&&!string.IsNullOrEmpty(notice);
                Panel(new Rect(606,23,388,49),hasNotice?arcadeNavy:arcadeCream,uiKey:"Notice");
                ArcadeText(new Rect(618,26,364,43),hasNotice?notice:Targets.Title,21,
                    hasNotice?arcadeCream:arcadeNavy,TextAnchor.MiddleCenter,uiKey:"NoticeText");
                if(encounter!=Encounter.Store)
                {
                    using(NativeUiScope("Encounter","Encounter status"))
                    {
                        Panel(new Rect(470,137,660,49),resolved?arcadeTeal:arcadeCoral);
                        ArcadeText(new Rect(485,143,630,36),resolved?"ALL CLEAR!":ActiveEncounterObjective(),
                            21,arcadeCream,TextAnchor.MiddleCenter);
                    }
                }
            }
        }
    }
}
