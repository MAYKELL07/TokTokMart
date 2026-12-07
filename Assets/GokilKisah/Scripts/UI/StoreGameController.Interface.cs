using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace GokilKisah
{
    public sealed partial class StoreGameController
    {
        Font boldFont;
        Texture2D roundedPanel, gameOverSpill;
        GUIStyle panelStyle;
        Vector2 playerVelocity;
        bool settingsOpen, autoPaused, focused=true, showTouchControls, showNames, pauseOnFocusLoss=true;
        int settingsTab, frameCap=60, resolutionIndex=1;
        internal static bool ReducedMotion { get; private set; }
        float masterVolume=.8f, musicVolume=.35f, effectsVolume=.7f, skillFlash, textScale=1;
        AudioSource musicSource, musicIncoming, effectsSource;
        AudioClip shopMusic, storefrontMusic, afterHoursMusic;
        float musicFade = 1;
        readonly Dictionary<string,AudioClip> sounds=new Dictionary<string,AudioClip>();
        readonly List<AudioEvent> captureSounds=new List<AudioEvent>();
        bool recordingSounds;
        int recordingFrame;
        readonly HashSet<KeyCode> heldKeys=new HashSet<KeyCode>();
        int actionInputFrame=-1,escapeInputFrame=-1;
        [Serializable] class AudioEvent { public int frame;public string sound;public float gain; }
        static readonly Color paper = new Color32(250, 244, 226, 255);
        static Color surface => arcadeNavy;
        static Color teal => arcadeTeal;
        readonly string[] scenarioTitles={"Store shift","Goblins","K-Kung","Miss Salmah","Bo & the gang"};
        readonly string[] scenarioDescriptions={
            "Keep the shelves stocked, serve your customers and clean up spills.",
            "Call Ray. Shoo goblins to stun them so he can land his punches.",
            "Find the breaker in storage. Restore three circuits and dodge the marked areas.",
            "Dodge her rush, move behind her and tap Interact to fire the nail gun.",
            "Return three Ikan Iblis cans. Beat each timer and dodge the throws."};
        void InitializePolish()
        {
            LoadControlSettings();
            masterVolume=PlayerPrefs.GetFloat("TokMart.Master",.8f);musicVolume=PlayerPrefs.GetFloat("TokMart.Music",.35f);effectsVolume=PlayerPrefs.GetFloat("TokMart.Effects",.7f);
            showTouchControls=PlayerPrefs.GetInt("TokMart.Touch",UnityEngine.Device.Application.isMobilePlatform?1:0)==1;
            ReducedMotion = PlayerPrefs.GetInt("TokMart.ReducedMotion", 0) == 1;
            showNames=PlayerPrefs.GetInt("TokMart.Names",0)==1;
            textScale=PlayerPrefs.GetFloat("TokMart.Text",1);frameCap=PlayerPrefs.GetInt("TokMart.FPS",60);
            pauseOnFocusLoss=PlayerPrefs.GetInt("TokMart.Focus",1)==1;
            foreach(var source in GetComponents<AudioSource>())
            {
                if (source.loop)
                {
                    if (!musicSource && source != musicIncoming) musicSource = source;
                    else if (!musicIncoming && source != musicSource) musicIncoming = source;
                }
                else if (!effectsSource) effectsSource = source;
            }
            if (!musicSource) musicSource = gameObject.AddComponent<AudioSource>();
            if (!musicIncoming) musicIncoming = gameObject.AddComponent<AudioSource>();
            foreach (var source in new[] { musicSource, musicIncoming })
            {
                source.loop = true;
                source.playOnAwake = false;
                source.spatialBlend = 0;
            }
            shopMusic = Resources.Load<AudioClip>("Audio/ShopShift");
            storefrontMusic = Resources.Load<AudioClip>("Audio/Storefront");
            afterHoursMusic = Resources.Load<AudioClip>("Audio/AfterHours");
            musicIncoming.Stop();
            musicFade = 1;
            musicSource.clip = storefrontMusic ? storefrontMusic : shopMusic;
            if(!effectsSource)effectsSource=gameObject.AddComponent<AudioSource>();
            effectsSource.playOnAwake=false;effectsSource.spatialBlend=0;
            sounds.Clear();
            foreach(string key in new[]{"Click","Confirm","Pickup","Stock","Scan","Mop","Miss","Call","Switch","Shot","Kick","Impact","Success","Footstep","Splash","Clatter","ClockIn","TillPaid","CardPunch"})
            {var clip=Resources.Load<AudioClip>("Audio/"+key);if(clip)sounds.Add(key,clip);else Debug.LogError("Missing sound: "+key);}
            QualitySettings.vSyncCount=0;Application.targetFrameRate=frameCap;
            ApplyAudio();
            if(musicSource.clip&&!musicSource.isPlaying)musicSource.Play();
        }
        void PlaySound(string key,float gain=1)
        {
            if(key=="Mop"||key=="Stock"||key=="Scan")MobileHaptics.Pulse(18);
            else if(key=="Miss"||key=="Impact")MobileHaptics.Pulse(55);
            if(!effectsSource||!sounds.TryGetValue(key,out var clip))return;
            effectsSource.PlayOneShot(clip,Mathf.Clamp01(gain));
            if(recordingSounds)captureSounds.Add(new AudioEvent{frame=recordingFrame,sound=key,gain=gain});
        }
        void ApplyAudio()
        {
            if(editableUI&&editableUI.starAudio)editableUI.starAudio.volume=masterVolume*effectsVolume;
            float musicGain = masterVolume * musicVolume * musicBed;
            float blend = Mathf.SmoothStep(0, 1, musicFade);
            SetSourceVolume(musicSource, musicGain * (musicFade < 1 ? 1 - blend : 1));
            SetSourceVolume(musicIncoming, musicFade < 1 ? musicGain * blend : 0);
            SetSourceVolume(effectsSource, masterVolume * effectsVolume);
        }
        static void SetSourceVolume(AudioSource source, float gain)
        {
            if (source && !Mathf.Approximately(source.volume, gain)) source.volume = gain;
        }
        void UpdateMusic()
        {
            if (!musicSource || !musicIncoming) return;
            AudioClip target = mainMenu || !selected ? storefrontMusic :
                bossActive || (campaignActive && shiftPlan.arrivals == ArrivalPattern.LateRush && ShiftRush > .62f)
                    ? afterHoursMusic : shopMusic;
            if (!target) target = shopMusic;

            if (musicFade < 1)
            {
                if (target == musicSource.clip)
                {
                    (musicSource, musicIncoming) = (musicIncoming, musicSource);
                    musicFade = 1 - musicFade;
                }
                musicFade = Mathf.MoveTowards(musicFade, 1, Time.unscaledDeltaTime / .8f);
                if (musicFade >= 1)
                {
                    musicSource.Stop();
                    (musicSource, musicIncoming) = (musicIncoming, musicSource);
                }
            }
            else if (target && target != musicSource.clip)
            {
                musicFade = 0;
                musicIncoming.volume = 0;
                musicIncoming.clip = target;
                musicIncoming.Play();
            }
        }
        void SaveSettings()
        {
            SaveControlSettings();
            PlayerPrefs.SetInt("TokMart.ReducedMotion", ReducedMotion ? 1 : 0);
            PlayerPrefs.SetFloat("TokMart.Master",masterVolume);PlayerPrefs.SetFloat("TokMart.Music",musicVolume);PlayerPrefs.SetFloat("TokMart.Effects",effectsVolume);
            PlayerPrefs.SetInt("TokMart.Touch",showTouchControls?1:0);PlayerPrefs.SetInt("TokMart.Names",showNames?1:0);
            PlayerPrefs.SetInt("TokMart.Focus",pauseOnFocusLoss?1:0);PlayerPrefs.SetFloat("TokMart.Text",textScale);PlayerPrefs.SetInt("TokMart.FPS",frameCap);PlayerPrefs.Save();ApplyAudio();
        }
        void SetSettingsOpen(bool open)
        {settingsOpen=open;bufferedActionUntil=-1;ReleaseMobileControls();playerVelocity=Vector2.zero;Time.timeScale=open||autoPaused||shiftBriefOpen?0:1;if(!open)SaveSettings();}
        float musicBed=1;
        void UpdatePolish()
        {
            autoPaused=!focused&&pauseOnFocusLoss&&!testing&&!verificationRunning&&!recordingSounds;
            Time.timeScale=settingsOpen||autoPaused||shiftBriefOpen||scoreGuideOpen||partnerDialogOpen?0:1;
            if(Keyboard.current!=null&&Keyboard.current.escapeKey.wasPressedThisFrame)
            {
                EscapeInput();
            }
            float musicTarget=gameOver?.25f:settingsOpen||autoPaused?.34f:skillType>=0?.60f:
                levelResults||practiceComplete?.68f:bossActive?.82f:1f;
            float damping = 1 - Mathf.Exp(-Time.unscaledDeltaTime * 8);
            musicBed = Mathf.Lerp(musicBed, musicTarget, damping);
            UpdateMusic();
            ApplyAudio();
            RefreshReleaseUI();
            RefreshRestockPanel();
        }
        void OnApplicationFocus(bool focus) {focused=focus;if(!focus){bufferedActionUntil=-1;heldKeys.Clear();ReleaseMobileControls();playerVelocity=Vector2.zero;}}
        void OnApplicationPause(bool paused) {if(paused){ReleaseMobileControls();bufferedActionUntil=-1;heldKeys.Clear();playerVelocity=Vector2.zero;SaveSettings();}focused=!paused;}
        void EscapeInput()
        {
            if(shiftTransition!=null)return;
            if(escapeInputFrame==Time.frameCount)return;escapeInputFrame=Time.frameCount;
            if (partnerDialogOpen) { partnerDialogOpen = false; return; }
            if((trainingMenu || onboardingOpen) && mainMenu){trainingMenu=onboardingOpen=false;return;}
            if(scoreGuideOpen){scoreGuideOpen=false;return;}if(levelMapOpen&&mainMenu){levelMapOpen=false;return;}
            if(skillType>=0&&!settingsOpen&&!replay)CancelCurrentTask();
            else SetSettingsOpen(!settingsOpen);
        }
        void ActionInput(bool allowPartnerTalk = true)
        {
            if(shiftTransition!=null || partnerDialogOpen)return;
            if(actionInputFrame==Time.frameCount||settingsOpen||autoPaused||replay||!selected||mainMenu||gameOver||levelResults||shiftBriefOpen||scoreGuideOpen)return;
            actionInputFrame=Time.frameCount;
            if (allowPartnerTalk && skillType < 0 && CanTalkToPartner)
            {
                OpenPartnerDialog();
                return;
            }
            if(skillType>=0){bufferedActionUntil=-1;if(skillType==2)Interact();}
            else {bufferedActionUntil=Time.unscaledTime+.14f;if(InteractionInReach()){bufferedActionUntil=-1;Interact();}}
        }
        void GUIKeyboard()
        {
            // IMGUI events also support keyboard access through desktop automation and accessibility tools.
            var e=Event.current;
            if(e.type==EventType.KeyUp){heldKeys.Remove(e.keyCode);return;}
            if(e.type!=EventType.KeyDown||!heldKeys.Add(e.keyCode))return;
            if(e.keyCode==KeyCode.Escape){EscapeInput();e.Use();}
            else if((e.keyCode==KeyCode.E||e.keyCode==KeyCode.Space)&&selected&&!settingsOpen){ActionInput(e.keyCode == KeyCode.E);e.Use();}
        }
        void StopReplay()
        {if(demoRoutine!=null)StopCoroutine(demoRoutine);demoRoutine=null;replay=false;ResetRun(encounter);}
        void Panel(Rect r,Color c,bool shadow=false,string uiKey="",Sprite artwork=null)
        {using(NativeUiScope(uiKey,"Panel")){
            if(drawingWorldOverlay&&!WorldOverlayVisible(r))return;
            if(!roundedPanel)
            {
                roundedPanel=new Texture2D(32,32,TextureFormat.RGBA32,false){filterMode=FilterMode.Bilinear};
                for(int y=0;y<32;y++)for(int x=0;x<32;x++)
                {
                    float dx=Mathf.Max(8-x,Mathf.Max(0,x-23)),dy=Mathf.Max(8-y,Mathf.Max(0,y-23));
                    roundedPanel.SetPixel(x,y,new Color(1,1,1,Mathf.Clamp01(8.5f-Mathf.Sqrt(dx*dx+dy*dy))));
                }
                roundedPanel.Apply();panelStyle=new GUIStyle{normal={background=roundedPanel},border=new RectOffset(10,10,10,10)};
            }
            if(Event.current.type!=EventType.Repaint)return;
            if(NativeUiReady){if(shadow)editableUI.Panel(new Rect(r.x,r.y+5,r.width,r.height),new Color(0,0,0,.18f),roundedPanel,NativeMatrix);editableUI.Panel(r,c,roundedPanel,NativeMatrix,artwork);return;}
            if(shadow){GUI.color=new Color(0,0,0,.18f);panelStyle.Draw(new Rect(r.x,r.y+5,r.width,r.height),false,false,false,false);}
            GUI.color=c;if(artwork)GUI.DrawTexture(r,artwork.texture);else panelStyle.Draw(r,false,false,false,false);GUI.color=Color.white;
        }}
        bool UiButton(Rect r,string label,Color c,int size=18,string uiKey="",string art=null)
        {using(NativeUiScope(uiKey,"UiButton: "+label)){
            bool hover = Application.isPlaying && GUI.enabled && r.Contains(Event.current.mousePosition);
            var artwork = art == null ? null : GameArtLibrary.ShiftArtwork(art);
            Color face = artwork ? (GUI.enabled ? Color.white : new Color(.66f,.66f,.66f)) :
                !GUI.enabled ? Color.Lerp(c,paper,.45f) : hover ? Color.Lerp(c,Color.white,.17f) : c;
            var artworkFrame = r;
            if (artwork)
            {
                // The inset artwork keeps its source proportions within the full hit area.
                const float padding = 8f;
                Vector2 artSize = artwork.rect.size;
                float scale = Mathf.Min((r.width - padding) / artSize.x, (r.height - padding) / artSize.y);
                Vector2 frameSize = artSize * scale + Vector2.one * padding;
                artworkFrame = new Rect(r.center - frameSize * .5f, frameSize);
            }
            Sticker(artworkFrame,face,uiKey:"StoreInterface_8183",artwork:artwork);
            Color labelColor = !GUI.enabled ? arcadeNavy : c == surface || c == arcadeCoral || c == arcadeTeal ? arcadeCream : arcadeNavy;
            ArcadeText(r,label,size,artwork?Color.clear:labelColor,TextAnchor.MiddleCenter,uiKey:"StoreInterface_8284");
            bool clicked=InterfaceButton(r);if(clicked)PlaySound("Click",.55f);return clicked;
        }}
        void Eyebrow(Rect r,string label,Color c) {Text(r,label,14,c,FontStyle.Bold, uiKey:"StoreInterface_8540");}
        void Shade(string uiKey="") {using(NativeUiScope(uiKey,"Shade")){Fill(new Rect(0,0,1600,900),new Color(.04f,.10f,.10f,.75f), uiKey:"StoreInterface_8598");}}
        void OnGUI()
        {
            CashierKeyboard();
            GUIKeyboard();
            bool repaint = Event.current.type == EventType.Repaint;
            if (!repaint && !useOriginalImgui) return;
            if(repaint)
            {
                EnsureEditableCanvas();
                float nativeScale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
                var nativeMatrix=Matrix4x4.TRS(new Vector3((Screen.width-1600*nativeScale)/2,(Screen.height-900*nativeScale)/2,0),Quaternion.identity,new Vector3(nativeScale,nativeScale,1));
                editableUI.Begin(nativeMatrix);
            }
            try { RenderInterface(); }
            finally { if(repaint&&editableUI)editableUI.End(); }
        }
        void RenderInterface()
        {
            float scale=Mathf.Min(Screen.width/1600f,Screen.height/900f);
            GUI.matrix=Matrix4x4.identity;
            GUI.matrix=Matrix4x4.TRS(new Vector3((Screen.width-1600*scale)/2,(Screen.height-900*scale)/2,0),Quaternion.identity,new Vector3(scale,scale,1));
            interfaceCanvasMatrix=GUI.matrix;
            if(shiftTransition!=null && shiftLoadProgress<.75f){GUI.matrix=Matrix4x4.identity;return;}
            if(mainMenu&&!cleanCaptureMode)
            {
                if(onboardingOpen)DrawOnboarding();
                else if(trainingMenu)DrawTrainingMenu();
                else DrawNovemberMenu();
                GUI.matrix=Matrix4x4.identity;
                return;
            }
            if (partnerDialogOpen)
            {
                if (!TryGetSpeechAnchor(helper, out var anchor)) anchor = new Vector2(800, 480);
                DrawPartnerDialog(anchor);
                GUI.matrix = Matrix4x4.identity;
                return;
            }
            if (InTraining && practiceComplete && !settingsOpen)
            {
                DrawTrainingCard();
                GUI.matrix=Matrix4x4.identity;
                return;
            }
            if (bossPractice && (resolved || gameOver) && !settingsOpen)
            {
                DrawBossPracticeResults();
                GUI.matrix = Matrix4x4.identity;
                return;
            }
            if(levelResults&&!cleanCaptureMode)
            {
                if(settingsOpen)DrawSettings();
                else if(!levelWon)DrawGameOver();
                GUI.matrix=Matrix4x4.identity;
                return;
            }
            if(cleanCaptureMode){if(skillType>=0)DrawSkill();GUI.matrix=Matrix4x4.identity;return;}
            bool guided = CampaignLessonDestination(out var lessonTarget, out var lessonLabel, out var lessonInstruction);
            var canvas=GUI.matrix;GUI.matrix=SceneOverlayMatrix();drawingWorldOverlay=true;
            if(skillType<0&&!settingsOpen&&!autoPaused&&!shiftBriefOpen&&!scoreGuideOpen&&!gameOver)
            {
                DrawStore();
                if(selected)DrawShopperFeedback();
                if(InTraining)DrawTrainingTarget();
                else if (campaignActive && !replay) DrawShopTaskMarkers();
            }
            drawingWorldOverlay=false;GUI.matrix=canvas;
            GUI.enabled=!settingsOpen;
            bool gameplayHud=selected&&skillType<0&&!settingsOpen&&!autoPaused&&!shiftBriefOpen&&!scoreGuideOpen&&!gameOver;
            if (gameplayHud)
            {
                if (InTraining) DrawPracticeHud();
                else if (bossPractice) DrawBossPracticeHud();
                else
                {
                    DrawShiftHud();
                    if (campaignActive && !replay)
                    {
                        if (guided) DrawCampaignLessonHud(lessonTarget, lessonLabel, lessonInstruction);
                        else if (EncounterDestination(out var destination, out var label))
                        {
                            using (RuntimeUiScope("BossDirection", "Boss destination"))
                                DrawDestinationDirection(destination, label);
                        }
                    }
                }
            }
            GUI.enabled=!settingsOpen&&!replay;
            if(TouchControlsActive&&gameplayHud)DrawMobileControls();
            if (gameplayHud)
            {
                DrawShopSpeech();
                if (!InTraining) DrawContextHint();
            }
            GUI.enabled=true;
            if(!selected&&!settingsOpen)DrawArcadeSelection();
            else if(gameOver&&!settingsOpen)DrawGameOver();
            else if(skillType>=0&&!settingsOpen&&!autoPaused)
            {
                DrawSkill();
                DrawCampaignLessonTaskHint();
            }
            if (!settingsOpen && bossPractice && shiftBriefOpen && !autoPaused) DrawBossPracticeBrief();
            else if(!settingsOpen&&(shiftBriefOpen||autoPaused))
            {
                if(InTraining&&!autoPaused)DrawTrainingCard();
                else if (!autoPaused && tutorialIntroPage >= 0) DrawTutorialIntro(CurrentLevel, tutorialIntroPage);
                else DrawShiftBriefing(autoPaused);
            }
            if(settingsOpen)DrawSettings();
            if(scoreGuideOpen)DrawScoreGuide();
            GUI.matrix=Matrix4x4.identity;
        }
        void Stat(Rect r,string label,int value)
        {Eyebrow(new Rect(r.x,r.y,r.width,20),label,new Color(.35f,.47f,.43f));Text(new Rect(r.x,r.y+20,r.width,38),value.ToString("00"),30,ink,FontStyle.Bold, uiKey:"StoreInterface_10800");}
        string ObjectiveText()
        {
            if(campaignActive)return CampaignObjective();
            if(replay)return stepBody;
            if(gameOver)return "Bo threw Ikan Iblis. Try again and beat the countdown.";
            if(resolved&&encounter!=Encounter.Store)return "Keep stocking, serving and cleaning.";
            if(encounter!=Encounter.Store)return ActiveEncounterObjective();
            if(hazardsCleared>0&&stockActions>0)return "Keep stocking, serving and cleaning.";
            if(stockActions>0&&served>0)return "Mop the spill.";
            if(stockActions>0)return "Serve a customer at checkout.";
            return carryingCrate?"Restock a shelf.":"Collect a crate from the stockroom.";
        }
        string InteractionLabel()
        {
            if(skillType>=0)return "Time the task";
            string encounterHint=ActiveInteractionLabel();if(encounterHint!=null)return encounterHint;
            if (bossPractice) return "Move near a station";
            if (DeliveryInReach()) return "Collect delivery crate";
            if(NearestDroppedItem()>=0)return "Pick up fallen stock";
            if(NearestSpill()>=0)return "Mop the spill";
            if(StockroomInReach())return "Collect stock";
            int index=NearestShelf();if(index>=0)return shelfStock[index]>=ShelfCapacity(index)?"Shelf is full":carryingCrate?"Restock shelf":"Needs a stock crate";
            if(StationInReach(shop.register))return CustomerAtRegister()!=null?"Serve customer":"Waiting for a shopper";
            return "Move near a station";
        }
        void DrawShiftHud()
        {
            DrawNovemberHud();
            if (!campaignActive || replay) return;
            DrawShiftEventHud();
        }

        void DrawContextHint(bool previewTalk = false)
        {
            bool talk = previewTalk || CanTalkToPartner;
            bool touch = TouchControlsActive;
            if (!selected || replay || skillType >= 0 || (touch && !talk)) return;
            string hint = talk ? "Talk to " + PartnerName : InteractionLabel();
            if (hint == "Move near a station") return;
            using (RuntimeUiScope("KeyboardPrompt", "Interaction hint"))
            {
                var area = new Rect(535, 787, 530, 48);
                if (talk)
                {
                    Text(area, touch ? hint : "E  " + hint, 22, arcadeCream, FontStyle.Bold, TextAnchor.MiddleCenter,
                        "Talk", outlined: true);
                    if (touch && InterfaceButton(area)) OpenPartnerDialog();
                    return;
                }
                var key = new Rect(545, 794, 38, 34);
                Panel(area, arcadeNavy, true);
                Panel(key, arcadeGold);
                ArcadeText(key, "E", 20, arcadeNavy, TextAnchor.MiddleCenter);
                Text(new Rect(key.xMax + 13, 791, area.xMax - key.xMax - 23, 40), hint,
                    21, arcadeCream, FontStyle.Bold, TextAnchor.MiddleLeft);
            }
        }
        void DrawSelection()
        {
            Shade(uiKey:"StoreInterface_13519");Panel(new Rect(385,185,830,530),paper, uiKey:"StoreInterface_13527");
            Text(new Rect(432,220,736,58),"Choose a character",38,ink,FontStyle.Bold,TextAnchor.MiddleCenter, uiKey:"StoreInterface_13579");
            CharacterCard(new Rect(430,315,347,246),"Sam",0,false);
            CharacterCard(new Rect(822,315,347,246),"Zack",6,true);
            Text(new Rect(432,620,736,40),MobileInterface?"Drag joystick to move   Hold Sprint   Tap Interact":"WASD  Move     Shift  Sprint     E  Interact",21,ink,FontStyle.Normal,TextAnchor.MiddleCenter, uiKey:"StoreInterface_13826");
        }
        void CharacterCard(Rect r,string name,int row,bool pickZack)
        {
            Panel(r,new Color(.87f,.90f,.81f), uiKey:"StoreInterface_14123");
            string portrait=pickZack?"OnlineArt/"+name+"_3_0":"CharacterArt/Art_TTM_Char_Sam01";
            EditableTexture(new Rect(r.center.x-48,r.y+17,96,112),Resources.Load<Texture2D>(portrait),ScaleMode.ScaleToFit);
            Text(new Rect(r.x,r.y+138,r.width,35),name,27,ink,FontStyle.Bold,TextAnchor.MiddleCenter, uiKey:"StoreInterface_14393");
            if(Button(new Rect(r.x+24,r.y+187,r.width-48,43),"Select",pickZack?new Color(.67f,.74f,.98f):mint,20, uiKey:"StoreInterface_14499"))Choose(pickZack);
        }
        void DrawLegacySkill()
        {
            if(skillType==1){DrawCashier();return;}
            Shade(uiKey:"StoreInterface_14731");Panel(new Rect(420,282,760,348),paper,true, uiKey:"StoreInterface_14739");
            Eyebrow(new Rect(454,311,690,25),skillType==0?"RESTOCKING":skillType==1?"CHECKOUT":"CLEANUP",teal);
            Text(new Rect(454,350,690,42),skillType==0?"Stock item "+(taskCombo+1)+" of 3":"Mop stroke "+(taskCombo+1)+" of 4",34,ink,FontStyle.Bold, uiKey:"StoreInterface_14908");
            Text(new Rect(454,404,690,35),"Press Space when the marker is in the green zone.",21,new Color(.30f,.41f,.39f), uiKey:"StoreInterface_15059");
            Panel(new Rect(454,467,690,32),Time.unscaledTime<skillFlash?red:new Color(.75f,.80f,.73f), uiKey:"StoreInterface_15184");
            Panel(new Rect(454+690*(SkillZoneCenter()-SkillZoneHalf()),467,690*SkillZoneHalf()*2,32),teal, uiKey:"StoreInterface_15288");
            Panel(new Rect(454+SkillMarker()*690-5,457,10,52),ink, uiKey:"StoreInterface_15396");
            GUI.enabled=!replay;
            if(Button(new Rect(454,546,460,51),"Time it!  [Space]",gold,21, uiKey:"StoreInterface_15500"))AttemptSkill();
            if(Button(new Rect(936,546,208,51),"Cancel  [Esc]",new Color(.83f,.86f,.79f),18, uiKey:"StoreInterface_15592")){skillType=-1;playerVelocity=Vector2.zero;}
            GUI.enabled=true;Text(new Rect(454,512,690,25),taskFeedback,17,teal,FontStyle.Bold, uiKey:"StoreInterface_15743");
        }
        void DrawGameOver()
        {
            using(NativeUiScope("DrawGameOver","Game Over"))
            {
                Fill(new Rect(0,0,1600,900),new Color(.035f,.07f,.09f,.53f),uiKey:"BackdropColor");
                if(!gameOverSpill)gameOverSpill=Resources.Load<Texture2D>("SmoothArt/Spill");
                if(gameOverSpill)
                {
                    using(NativeUiScope("Puddles","Shop spills"))
                    {
                        GUI.color=new Color(.52f,.72f,.80f,.58f);
                        EditableTexture(new Rect(129,465,246,152),gameOverSpill);
                        EditableTexture(new Rect(1216,515,260,146),gameOverSpill);
                        GUI.color=Color.white;
                    }
                }

                Sticker(new Rect(463,228,674,444),new Color(.095f,.145f,.18f),true,5,"FailureCard");
                Panel(new Rect(477,242,646,112),new Color(.26f,.115f,.14f),uiKey:"Header");
                ArcadeText(new Rect(486,250,628,87),"GAME OVER",68,arcadeCream,TextAnchor.MiddleCenter,uiKey:"Headline");
                string shift=levelResults?"DAY "+CurrentLevel+"  /  SHIFT CLOSED":"SHIFT CLOSED";
                ArcadeText(new Rect(486,364,628,42),shift,24,arcadeGold,TextAnchor.MiddleCenter,uiKey:"Day");
                string reason=levelResults?levelFailure:"Bo beat the countdown. Return all three cans before time runs out.";
                Text(new Rect(515,414,570,78),reason,26,arcadeCream,FontStyle.Normal,TextAnchor.MiddleCenter,uiKey:"FailureReason");

                if(levelResults)
                {
                    string totals="SERVED "+served+"/"+ServeGoal+"    /    RESTOCKED "+stockActions+"/"+StockGoal
                        +"    /    CLEANED "+hazardsCleared+"/"+CleanGoal+"    /    "+ClockText(shiftTime);
                    ArcadeText(new Rect(485,489,630,30),totals,16,arcadeCream,TextAnchor.MiddleCenter,uiKey:"FailureRecap");
                    using (RuntimeUiScope("FailureScore", "Score on incomplete shifts"))
                    {
                        var score = Rating(false);
                        Text(new Rect(485, 510, 630, 20), score.objectives + " / " + score.oneStar +
                            " TASK POINTS  ·  BONUSES REQUIRE COMPLETION", 15, arcadeCream, FontStyle.Bold, TextAnchor.MiddleCenter);
                    }
                }

                if(UiButton(new Rect(512,531,576,62),"RETRY SHIFT",arcadeGold,30,"Retry"))
                {
                    if(levelResults)ResultButton(0);
                    else ResetRun(Encounter.Bo);
                }
                if(UiButton(new Rect(633,608,334,43),levelResults?"SHIFT SELECT":"MAIN MENU",arcadeCream,20,"Back"))
                {
                    if(levelResults)ResultButton(2);
                    else ReturnToMainMenu();
                }
            }
        }
        float Slider(Rect r,float value,string uiKey="")
        {using(NativeUiScope(uiKey,"Slider")){
            if(NativeUiReady)value=editableUI.Slider(r,value,GUI.enabled,NativeMatrix);
            else if(!editableUI||useOriginalImgui)value=InterfaceSlider(r,value);
            if(!editableUI||useOriginalImgui)
            {
            int id=GUIUtility.GetControlID(FocusType.Passive);
            Event e=Event.current;
            if(e.type==EventType.MouseDown&&r.Contains(e.mousePosition)){GUIUtility.hotControl=id;value=Mathf.Clamp01((e.mousePosition.x-r.x)/r.width);e.Use();}
            if(GUIUtility.hotControl==id&&(e.type==EventType.MouseDrag||e.type==EventType.MouseDown)){value=Mathf.Clamp01((e.mousePosition.x-r.x)/r.width);e.Use();}
            if(GUIUtility.hotControl==id&&e.rawType==EventType.MouseUp){GUIUtility.hotControl=0;e.Use();}
            }
            Panel(new Rect(r.x,r.y+12,r.width,8),new Color(.70f,.76f,.68f), uiKey:"StoreInterface_16979");
            Panel(new Rect(r.x,r.y+12,r.width*value,8),teal, uiKey:"StoreInterface_17056");
            Panel(new Rect(r.x+r.width*value-10,r.y+6,20,20),ink, uiKey:"StoreInterface_17118");return value;
        }}
        void VolumeRow(float y,string label,ref float value,string uiKey="")
        {using(NativeUiScope(uiKey,"VolumeRow")){Text(new Rect(641,y,265,35),label,23,ink,FontStyle.Bold, uiKey:"StoreInterface_17266");value=Slider(new Rect(934,y+1,320,36),value, uiKey:"StoreInterface_17329");Text(new Rect(1273,y,80,36),Mathf.RoundToInt(value*100)+"%",21,ink, uiKey:"StoreInterface_17368");}}
        void ToggleRow(float y,string title,string detail,ref bool value,string uiKey="")
        {using(NativeUiScope(uiKey,"ToggleRow")){
            Text(new Rect(641,y,560,32),title,23,ink,FontStyle.Bold, uiKey:"StoreInterface_17534");Text(new Rect(641,y+36,570,54),detail,18,new Color(.30f,.41f,.39f), uiKey:"StoreInterface_17591");
            if(Button(new Rect(1245,y+5,90,42),value?"On":"Off",value?mint:new Color(.79f,.83f,.76f),18, uiKey:"StoreInterface_17675"))value=!value;
        }}
        void DrawSettings()
        {
            if (settingsTab == 3) settingsTab = 2;
            using var scope = NativeUiScope("DrawSettings" + settingsTab,"DrawSettings");
            Shade(uiKey:"StoreInterface_17839");Sticker(new Rect(240,102,1120,694),paper,true,6, uiKey:"StoreInterface_17847");
            ArcadeText(new Rect(278,133,590,55),"SHOP SETTINGS",38,arcadeNavy, uiKey:"StoreInterface_17909");
            if(Button(new Rect(1187,133,133,46),"Back",surface,17, uiKey:"StoreInterface_17992"))SetSettingsOpen(false);
            Fill(new Rect(278,206,1042,1),new Color(.77f,.82f,.75f), uiKey:"StoreInterface_18080");
            string[] tabs={"Audio","Display","Gameplay",null,"Controls","Credits"};
            int row = 0, nextTab = settingsTab;
            for (int i = 0; i < tabs.Length; i++)
            {
                if (tabs[i] == null)
                {
                    // Keep the binding indices of the authored Controls and Credits rows.
                    if (NativeUiReady) editableUI.SkipScope("StoreInterface_18276");
                    continue;
                }
                if (Button(new Rect(278,235+row*62,270,52),tabs[i],settingsTab==i?mint:arcadeLinen,21,uiKey:"StoreInterface_18276"))
                    nextTab=i;
                row++;
            }
            Fill(new Rect(582,235,1,475),new Color(.77f,.82f,.75f), uiKey:"StoreInterface_18398");
            if(settingsTab==0)
            {
                Text(new Rect(641,235,650,45),"Audio",30,ink,FontStyle.Bold, uiKey:"StoreInterface_18516");
                VolumeRow(322,"Master volume",ref masterVolume, uiKey:"StoreInterface_18594");VolumeRow(403,"Music",ref musicVolume, uiKey:"StoreInterface_18642");VolumeRow(484,"Sound effects",ref effectsVolume, uiKey:"StoreInterface_18681");
                if(Button(new Rect(641,592,325,47),"Preview sound",mint,20, uiKey:"StoreInterface_18750"))PlaySound("Success");
                Text(new Rect(641,659,650,48),"Shop music by Cleyton Kauffman · Sound effects by Kenney",18,new Color(.30f,.41f,.39f), uiKey:"StoreInterface_18845");
            }
            else if(settingsTab==1)
            {
                Text(new Rect(641,235,650,45),"Display & readability",30,ink,FontStyle.Bold, uiKey:"StoreInterface_19045");
                GUI.enabled=!UnityEngine.Device.Application.isMobilePlatform;
                Text(new Rect(641,306,650,32),"Window resolution",23,ink,FontStyle.Bold, uiKey:"StoreInterface_19217");
                string[] presets={"1280 × 720","1920 × 1080","2560 × 1440"};
                for(int i=0;i<3;i++)if(Button(new Rect(641+i*229,350,215,47),presets[i],resolutionIndex==i?mint:new Color(.84f,.88f,.81f),18, uiKey:"StoreInterface_19407")){resolutionIndex=i;if(!Application.isEditor)Screen.SetResolution(i==0?1280:i==1?1920:2560,i==0?720:i==1?1080:1440,Screen.fullScreenMode);else Toast("Resolution applies in the standalone game.");}
                if(Button(new Rect(641,423,690,46),Screen.fullScreen?"Switch to windowed":"Switch to fullscreen",new Color(.84f,.88f,.81f),20, uiKey:"StoreInterface_19725")){if(!Application.isEditor)Screen.fullScreen=!Screen.fullScreen;else Toast("Fullscreen applies in the standalone game.");}
                GUI.enabled=true;
                Text(new Rect(641,496,650,32),"Frame rate",23,ink,FontStyle.Bold, uiKey:"StoreInterface_20021");
                int[] rates={30,60,120};for(int i=0;i<3;i++)if(Button(new Rect(641+i*229,537,215,45),rates[i]+" fps",frameCap==rates[i]?mint:new Color(.84f,.88f,.81f),19, uiKey:"StoreInterface_20151")){frameCap=rates[i];Application.targetFrameRate=frameCap;}
                Text(new Rect(641,617,270,35),"Text size",23,ink,FontStyle.Bold, uiKey:"StoreInterface_20333");
                if(Button(new Rect(940,612,183,45),"Standard",textScale<1.1f?mint:new Color(.84f,.88f,.81f),18, uiKey:"StoreInterface_20418"))textScale=1;
                if(Button(new Rect(1139,612,192,45),"Larger",textScale>1.1f?mint:new Color(.84f,.88f,.81f),18, uiKey:"StoreInterface_20543"))textScale=1.15f;
                using (RuntimeUiScope("ReducedMotion", "Reduced motion setting"))
                    if (UiButton(new Rect(641,674,690,54), ReducedMotion ? "REDUCED MOTION: ON" : "REDUCED MOTION: OFF",
                        ReducedMotion ? mint : arcadeCream, 22)) ReducedMotion = !ReducedMotion;
            }
            else if(settingsTab==2)
            {
                bool vibration=MobileHaptics.Enabled;ToggleRow(539,"Vibration","Mobile feedback for taps, tasks and stars.",ref vibration,uiKey:"MobileVibration");if(vibration!=MobileHaptics.Enabled){MobileHaptics.Enabled=vibration;if(vibration)MobileHaptics.Pulse(35);}
                bool touchEnabled = TouchControlsActive;
                GUI.enabled = !TouchRequired;
                ToggleRow(236,"Touch controls",TouchRequired ? "Touch controls are required with no keyboard connected." :
                    "Joystick + hold Sprint + tap Interact. Customize in Controls.",ref touchEnabled, uiKey:"StoreInterface_20732");
                GUI.enabled = true;
                if (!TouchRequired) showTouchControls = touchEnabled;
                ToggleRow(337,"Character names","Show name tags over characters.",ref showNames, uiKey:"StoreInterface_20867");
                ToggleRow(438,"Pause when unfocused","Freeze the shift when you switch windows.",ref pauseOnFocusLoss, uiKey:"StoreInterface_20965");
                if(campaignActive)
                {
                    Text(new Rect(641,646,650,40),"SHIFT "+CurrentLevel+"  /  "+Targets.Title,22,ink,FontStyle.Bold,uiKey:"ShiftType");
                    if(Button(new Rect(641,717,690,44),"Restart level "+CurrentLevel,gold,19,uiKey:"StoreInterface_21472")){SetSettingsOpen(false);BeginCampaignLevel(CurrentLevel,campaignPersistence);}
                }
            }
            else if(settingsTab==4)DrawControlSettings();
            else
            {
                Text(new Rect(641,235,650,45),"TokTokMart credits",30,ink,FontStyle.Bold, uiKey:"StoreInterface_23154");
                Text(new Rect(641,292,650,335),"Lead Developer & Project Manager\nMichaellie Ferrel Yoandike (TP087326)\nDeveloper & Design\nVaughn Avery Mar Mier (TP101735)\nLead Artist\nAnastasia Clarita Budiyanto (TP092119)\nTechnical Art & Producer\nTan Wei Hao (TP071285)\nLead Animator\nCherepanova Viktoriia (TP080433)",23,new Color(.25f,.38f,.34f), uiKey:"StoreInterface_23246");
                Text(new Rect(641,650,650,60),"Additional art and SFX · Kenney (CC0)\nBigbesty · Khurasan   /   Lato · Łukasz Dziedzic",19,new Color(.30f,.41f,.39f), uiKey:"StoreInterface_23631");
            }
            if(Button(new Rect(267,730,290,44),"Main menu",surface,19, uiKey:"StoreInterface_23832"))ReturnToMainMenu();
            settingsTab = nextTab;
            if(Event.current.isMouse)Event.current.Use();
        }
    }
}



