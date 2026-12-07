using System;
using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using Object = UnityEngine.Object;

namespace GokilKisah.Editor
{
    public sealed class TokMartUIWorkspace : EditorWindow
    {
        internal const string CanvasTemplate = TokMartProjectPaths.StoredCanvas;
        internal const string PunchCardPrefab = "Assets/GokilKisah/Resources/" + PunchCardUI.ResourcePath + ".prefab";
        internal const string RestockPrefab = "Assets/GokilKisah/Resources/" + RestockPanel.ResourcePath + ".prefab";

        internal static readonly (string Key, string Label)[] Screens =
        {
            ("ArtMenu_0", "Main Menu"),
            ("DrawArcadeSelection_0", "Character Select"),
            ("ShiftBrief_0", "Shift Briefing"),
            ("ShiftHud_0", "Shift HUD"),
            ("DrawMobileControls_0", "Touch HUD"),
            ("DrawSkill1_0", "Checkout"),
            ("DrawSkill2_0", "Cleaning"),
            ("DrawGameOver_0", "Game Over"),
            ("DrawSettings0_0", "Audio Settings"),
            ("DrawSettings1_0", "Display Settings"),
            ("DrawSettings2_0", "Gameplay Settings"),
            ("DrawSettings4_0", "Control Settings"),
            ("DrawSettings5_0", "Credits")
        };

        static readonly string[] PunchCardScreens = { "Choose a Shift", "Shift Results", "Shift Transition" };

        [SerializeField] TokMartCanvas canvas;
        [SerializeField] bool touch, duringShift, variants, savedLayouts, appearance;
        Vector2 scroll;
        static readonly (string Key, string Label)[] GeneratedScreens =
        {
            ("Onboarding_0", "First Shift"),
            ("PartnerDialog_0", "Helper Dialog"),
            ("TutorialIntro01", "Tutorial / Checkout"),
            ("TutorialIntro02", "Tutorial / Mopping"),
            ("TutorialIntro03", "Tutorial / Restocking"),
            ("TutorialIntro05", "Tutorial / Goblins"),
            ("TutorialIntro10", "Tutorial / K-Kung"),
            ("TutorialIntro15", "Tutorial / Miss Salmah"),
            ("TutorialIntro20", "Tutorial / Bo")
        };
        const int PreviewWidth = 1600, PreviewHeight = 900;

        [SerializeField] string previewKey;
        string pendingKey, previewError, validation;
        bool framePreview;
        TokMartCanvas previewSource, renderedCanvas;
        HashSet<GameObject> lastVisible;
        Scene sampleScene;
        StoreGameController sample;
        Camera previewCamera;
        RenderTexture previewTexture;

        [MenuItem("TokTokMart/UI/Open UI Layout Editor")]
        public static void OpenMenu() => Open(CurrentCanvas());

        [MenuItem("TokTokMart/UI/Clear UI Preview")]
        public static void ClearPreview()
        {
            TokMartUiPreview.Clear();
            foreach (var window in Resources.FindObjectsOfTypeAll<TokMartUIWorkspace>())
                window.ClearLayoutPreview();
        }

        static TokMartCanvas CurrentCanvas()
        {
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null) return stage.prefabContentsRoot.GetComponent<TokMartCanvas>();

            var scene = SceneManager.GetActiveScene();
            if (!scene.IsValid() || !scene.isLoaded) return null;
            foreach (var root in scene.GetRootGameObjects())
            {
                var controller = root.GetComponentInChildren<StoreGameController>(true);
                if (controller && controller.editableUI) return controller.editableUI;
            }
            return null;
        }

        public static void Open(TokMartCanvas ui)
        {
            var window = GetWindow<TokMartUIWorkspace>("TokTokMart UI");
            window.canvas = ui;
            window.minSize = new Vector2(330, 440);
            window.Show();
        }

        public static TokMartCanvasElement Find(TokMartCanvas ui, string key) =>
            ui && ui.designRoot
                ? ui.designRoot.GetComponentsInChildren<TokMartCanvasElement>(true).FirstOrDefault(e => e.key == key)
                : null;

        public static void Preview(TokMartCanvas ui, string key)
        {
            if (EditorApplication.isPlayingOrWillChangePlaymode || !Find(ui, key)) return;
            Open(ui);
            var window = GetWindow<TokMartUIWorkspace>();
            window.QueuePreview(key, true);
        }

        void OnEnable()
        {
            ObjectChangeEvents.changesPublished += OnObjectChanges;
            Undo.undoRedoPerformed += RefreshPreview;
            EditorApplication.playModeStateChanged += OnPlayModeChanged;
            RefreshPreview();
        }

        void OnDisable()
        {
            ObjectChangeEvents.changesPublished -= OnObjectChanges;
            Undo.undoRedoPerformed -= RefreshPreview;
            EditorApplication.playModeStateChanged -= OnPlayModeChanged;
            TokMartUiPreview.Clear();
            ReleaseRenderPreview();
        }

        void OnPlayModeChanged(PlayModeStateChange state)
        {
            if (state == PlayModeStateChange.ExitingEditMode) ReleaseRenderPreview();
            if (state == PlayModeStateChange.EnteredEditMode) RefreshPreview();
            Repaint();
        }

        void OnObjectChanges(ref ObjectChangeEventStream changes)
        {
            if (!previewSource || string.IsNullOrEmpty(previewKey)) return;
            for (int i = 0; i < changes.length; i++)
            {
                if (!AffectsPreview(ref changes, i)) continue;
                RefreshPreview();
                return;
            }
        }

        bool AffectsPreview(ref ObjectChangeEventStream changes, int index)
        {
            switch (changes.GetEventType(index))
            {
                case ObjectChangeKind.ChangeGameObjectOrComponentProperties:
                    changes.GetChangeGameObjectOrComponentPropertiesEvent(index, out var property);
                    return IsPreviewObject(property.scene, property.instanceId);
                case ObjectChangeKind.ChangeGameObjectStructure:
                    changes.GetChangeGameObjectStructureEvent(index, out var structure);
                    return IsPreviewObject(structure.scene, structure.instanceId);
                case ObjectChangeKind.ChangeChildrenOrder:
                    changes.GetChangeChildrenOrderEvent(index, out var order);
                    return IsPreviewObject(order.scene, order.instanceId);
                case ObjectChangeKind.CreateGameObjectHierarchy:
                    changes.GetCreateGameObjectHierarchyEvent(index, out var created);
                    return IsPreviewObject(created.scene, created.instanceId);
                case ObjectChangeKind.DestroyGameObjectHierarchy:
                    changes.GetDestroyGameObjectHierarchyEvent(index, out var destroyed);
                    return IsPreviewObject(destroyed.scene, destroyed.parentInstanceId);
                case ObjectChangeKind.ChangeGameObjectParent:
                    changes.GetChangeGameObjectParentEvent(index, out var moved);
                    return IsPreviewObject(moved.newScene, moved.instanceId) ||
                        IsPreviewObject(moved.previousScene, moved.previousParentInstanceId);
                default:
                    return false;
            }
        }

        bool IsPreviewObject(Scene scene, EntityId id)
        {
            if (scene != previewSource.gameObject.scene) return false;
            var target = EditorUtility.EntityIdToObject(id);
            var node = target is Component component ? component.transform : (target as GameObject)?.transform;
            return node && (node == previewSource.transform || node.IsChildOf(previewSource.transform));
        }

        void RefreshPreview()
        {
            if (!string.IsNullOrEmpty(previewKey)) QueuePreview(previewKey, false);
        }

        void QueuePreview(string key, bool frame)
        {
            pendingKey = key;
            framePreview |= frame;
            Repaint();
        }

        void ClearLayoutPreview()
        {
            TokMartUiPreview.Clear();
            previewKey = pendingKey = previewError = null;
            framePreview = false;
            lastVisible = null;
            previewSource = null;
            ReleaseRenderPreview();
            Repaint();
        }

        void ReleaseRenderPreview()
        {
            if (renderedCanvas) renderedCanvas.ReleaseLayoutPreviewSprites();
            if (sample) sample.ReleaseUiLayoutPreviewAssets();
            if (sampleScene.IsValid()) EditorSceneManager.ClosePreviewScene(sampleScene);
            if (previewTexture) DestroyImmediate(previewTexture);
            sampleScene = default;
            previewTexture = null;
            renderedCanvas = null;
            sample = null;
            previewCamera = null;
        }

        HashSet<string> RenderPreview(string key)
        {
            if (!sample)
            {
                sampleScene = EditorSceneManager.NewPreviewScene();
                var host = new GameObject("UI preview state") { hideFlags = HideFlags.HideAndDontSave };
                SceneManager.MoveGameObjectToScene(host, sampleScene);
                sample = host.AddComponent<StoreGameController>();
                previewCamera = host.AddComponent<Camera>();
                previewCamera.scene = sampleScene;
                previewCamera.enabled = false;
                previewCamera.clearFlags = CameraClearFlags.SolidColor;
                previewCamera.backgroundColor = new Color32(39, 54, 56, 255);
                previewCamera.orthographic = true;
                previewTexture = new RenderTexture(PreviewWidth, PreviewHeight, 24)
                {
                    hideFlags = HideFlags.HideAndDontSave,
                    name = "TokTokMart UI Preview"
                };
                previewCamera.targetTexture = previewTexture;
            }

            if (renderedCanvas)
            {
                renderedCanvas.ReleaseLayoutPreviewSprites();
                DestroyImmediate(renderedCanvas.gameObject);
            }

            renderedCanvas = Instantiate(canvas, new InstantiateParameters { scene = sampleScene });
            renderedCanvas.gameObject.hideFlags = HideFlags.HideAndDontSave;
            var renderCanvas = renderedCanvas.GetComponent<Canvas>();
            renderCanvas.renderMode = RenderMode.ScreenSpaceCamera;
            renderCanvas.worldCamera = previewCamera;
            renderCanvas.planeDistance = 1;
            sample.RenderUiLayoutPreview(renderedCanvas, key, touch, duringShift, variants);
            Canvas.ForceUpdateCanvases();
            previewCamera.Render();
            return new HashSet<string>(renderedCanvas.designRoot.GetComponentsInChildren<TokMartCanvasElement>()
                .Select(element => element.key));
        }

        void ApplyPreview(string key, bool frame)
        {
            var selected = Find(canvas, key);
            bool storedTemplate = PrefabStageUtility.GetCurrentPrefabStage()?.assetPath == CanvasTemplate;
            bool runtimeScreen = !storedTemplate &&
                (Screens.Any(screen => screen.Key == key) || GeneratedScreens.Any(screen => screen.Key == key));
            if ((runtimeScreen && !canvas.designRoot) || (!runtimeScreen && !selected)) return;
            var elements = canvas.designRoot.GetComponentsInChildren<TokMartCanvasElement>(true);
            IEnumerable<TokMartCanvasElement> visible;

            if (runtimeScreen)
            {
                var visibleKeys = RenderPreview(key);
                visible = elements.Where(element => visibleKeys.Contains(element.key));
            }
            else
            {
                ReleaseRenderPreview();
                visible = selected.GetComponentsInChildren<TokMartCanvasElement>(true);
            }

            var visibleObjects = new HashSet<GameObject>();
            foreach (var element in visible)
            {
                if (element.hideFromGame) continue;
                for (var parent = element.transform; parent && parent != canvas.designRoot; parent = parent.parent)
                {
                    var binding = parent.GetComponent<TokMartCanvasElement>();
                    if (!binding || !binding.hideFromGame) visibleObjects.Add(parent.gameObject);
                }
            }
            if (!TokMartUiPreview.IsActive || canvas != previewSource || lastVisible == null || !lastVisible.SetEquals(visibleObjects))
                TokMartUiPreview.Show(canvas.gameObject.scene, elements.Select(e => e.gameObject), visibleObjects.Contains);
            lastVisible = visibleObjects;
            previewSource = canvas;
            previewKey = key;
            if (frame && selected) SelectAndFrame((RectTransform)selected.transform, canvas.designRoot);
        }

        void OnGUI()
        {
            canvas = CurrentCanvas();
            if (EditorApplication.isPlayingOrWillChangePlaymode)
            {
                EditorGUILayout.HelpBox("The Game view shows the live UI during Play Mode.", MessageType.Info);
                if (GUILayout.Button("Open Game View")) EditorApplication.ExecuteMenuItem("Window/General/Game");
                using (new EditorGUI.DisabledScope(!canvas))
                    if (GUILayout.Button("Select Live Canvas")) Selection.activeGameObject = canvas.gameObject;
                return;
            }

            if (previewSource && canvas != previewSource) ClearLayoutPreview();
            if (Event.current.type == EventType.Repaint && pendingKey != null && canvas)
            {
                var requested = pendingKey;
                bool frame = framePreview;
                pendingKey = null;
                framePreview = false;
                try { ApplyPreview(requested, frame); previewError = null; }
                catch (Exception exception) { previewError = exception.Message; Debug.LogException(exception); }
            }

            using var scrolling = new EditorGUILayout.ScrollViewScope(scroll);
            scroll = scrolling.scrollPosition;
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null)
            {
                if (GUILayout.Button("Return to Scene"))
                {
                    ClearLayoutPreview();
                    StageUtility.GoToMainStage();
                    return;
                }
                if (stage.assetPath == CanvasTemplate)
                    EditorGUILayout.HelpBox("Stored Canvas template. MainShop loads its scene Canvas.", MessageType.Info);
            }

            DrawSaveActions(stage);
            if (GUILayout.Button("Validate UI References"))
                validation = TokMartUiAudit.Summarize(canvas);
            if (!string.IsNullOrEmpty(validation))
                EditorGUILayout.HelpBox(validation, validation.StartsWith("UI reference check passed") ? MessageType.Info : MessageType.Warning);
            if (!string.IsNullOrEmpty(previewError))
                EditorGUILayout.HelpBox(previewError, MessageType.Warning);
            if (previewTexture)
            {
                EditorGUILayout.LabelField("Game UI Preview", EditorStyles.boldLabel);
                var rect = GUILayoutUtility.GetAspectRect((float)PreviewWidth / PreviewHeight);
                if (Event.current.type == EventType.Repaint) GUI.DrawTexture(rect, previewTexture, ScaleMode.ScaleToFit, false);
            }

            if (canvas)
                DrawCanvasOptions();
            else if (stage == null)
                EditorGUILayout.HelpBox("Open MainShop to edit the gameplay Canvas.", MessageType.Info);

            if (stage == null || stage.assetPath != CanvasTemplate)
                DrawPrefabOptions();
        }

        void DrawSaveActions(PrefabStage stage)
        {
            using (new EditorGUILayout.HorizontalScope())
            {
                using (new EditorGUI.DisabledScope(!canvas && stage == null))
                {
                    if (GUILayout.Button("Save") && Save(stage)) ShowNotification(new GUIContent("UI saved"));
                    using (new EditorGUI.DisabledScope(stage?.assetPath == CanvasTemplate))
                    {
                        if (GUILayout.Button("Save and Play") && Save(stage))
                        {
                            if (stage != null) StageUtility.GoToMainStage();
                            EditorApplication.EnterPlaymode();
                        }
                    }
                }
                using (new EditorGUI.DisabledScope(!TokMartUiPreview.IsActive && !previewTexture))
                {
                    if (GUILayout.Button("Clear Preview")) ClearLayoutPreview();
                }
            }
        }

        bool Save(PrefabStage stage)
        {
            TokMartUiPreview.Clear();
            if (stage == null) return canvas && EditorSceneManager.SaveScene(canvas.gameObject.scene);
            if (stage.scene.isDirty) EditorApplication.ExecuteMenuItem("File/Save");
            return !stage.scene.isDirty;
        }

        void DrawCanvasOptions()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Canvas Screens", EditorStyles.boldLabel);
            using (new EditorGUI.DisabledScope(true))
                EditorGUILayout.ObjectField("Authoring Canvas", canvas, typeof(TokMartCanvas), true);
            EditorGUI.BeginChangeCheck();
            touch = EditorGUILayout.Toggle("Touch layout", touch);
            duringShift = EditorGUILayout.Toggle("Settings during a shift", duringShift);
            bool tutorialPreview = previewKey?.StartsWith("TutorialIntro", StringComparison.Ordinal) == true;
            variants = EditorGUILayout.Toggle(tutorialPreview ? "Show second page" : "Show alerts and task progress", variants);
            if (EditorGUI.EndChangeCheck()) RefreshPreview();

            var keys = canvas.designRoot
                ? new HashSet<string>(canvas.designRoot.GetComponentsInChildren<TokMartCanvasElement>(true).Select(element => element.key))
                : new HashSet<string>();
            foreach (var (key, label) in Screens)
                if (keys.Contains(key) && GUILayout.Button(label)) QueuePreview(key, true);
            if (PrefabStageUtility.GetCurrentPrefabStage() == null)
                foreach (var (key, label) in GeneratedScreens)
                    if (GUILayout.Button(label)) QueuePreview(key, true);

            savedLayouts = EditorGUILayout.Foldout(savedLayouts, "Stored Canvas Layouts", true);
            if (savedLayouts && canvas.designRoot)
            {
                EditorGUILayout.HelpBox("Stored layouts are editable here. The game uses the screens listed above and the gameplay prefabs.", MessageType.Info);
                foreach (Transform root in canvas.designRoot)
                {
                    var element = root.GetComponent<TokMartCanvasElement>();
                    if (element && element.key != "DrawSettings3_0" &&
                        !Screens.Any(screen => screen.Key == element.key) && GUILayout.Button(root.name))
                        QueuePreview(element.key, true);
                }
                if (PrefabStageUtility.GetCurrentPrefabStage() == null && GUILayout.Button("Open Stored Canvas Template"))
                {
                    ClearLayoutPreview();
                    PrefabStageUtility.OpenPrefab(CanvasTemplate);
                }
            }

            appearance = EditorGUILayout.Foldout(appearance, "Menu Fade and Credits", true);
            if (appearance)
            {
                DrawMenuFade();
                EditCredit("Heading", "StoreInterface_23154_0");
                EditCredit("Names and Roles", "StoreInterface_23246_0", true);
                EditCredit("Footer", "StoreInterface_23631_0", true);
            }
        }

        void DrawPrefabOptions()
        {
            EditorGUILayout.Space();
            EditorGUILayout.LabelField("Gameplay Prefabs", EditorStyles.boldLabel);
            for (int i = 0; i < PunchCardScreens.Length; i++)
                if (GUILayout.Button(PunchCardScreens[i])) PreviewPrefab(PunchCardPrefab, i);
            if (GUILayout.Button("Restock")) PreviewPrefab(RestockPrefab);
        }

        static void PreviewPrefab(string path, int screen = -1)
        {
            if (!AssetDatabase.LoadAssetAtPath<GameObject>(path))
            {
                EditorUtility.DisplayDialog("Missing UI Prefab", path, "OK");
                return;
            }

            TokMartUiPreview.Clear();
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage == null || stage.assetPath != path) stage = PrefabStageUtility.OpenPrefab(path);
            if (stage == null) return;

            var root = (RectTransform)stage.prefabContentsRoot.transform;
            var selected = root;
            if (screen >= 0)
            {
                var punchCard = root.GetComponent<PunchCardUI>();
                if (!punchCard) return;
                var roots = Enumerable.Range(0, PunchCardScreens.Length)
                    .Select(i => punchCard.GetPreviewScreen(i).gameObject);
                selected = punchCard.GetPreviewScreen(screen);
                TokMartUiPreview.Show(stage.scene, roots, candidate => candidate == selected.gameObject);
            }
            else if (root.Find("Restock design") is RectTransform design)
                selected = design;

            SelectAndFrame(selected, selected);
        }

        static void SelectAndFrame(RectTransform selected, RectTransform frame)
        {
            EditorApplication.delayCall += () =>
            {
                if (!selected || !frame) return;
                Selection.activeGameObject = selected.gameObject;
                var view = SceneView.lastActiveSceneView;
                if (!view) return;
                var corners = new Vector3[4];
                frame.GetWorldCorners(corners);
                var bounds = new Bounds(corners[0], Vector3.zero);
                foreach (var corner in corners) bounds.Encapsulate(corner);
                view.in2DMode = true;
                view.Frame(bounds, false);
            };
        }

        void DrawMenuFade()
        {
            var fade = canvas.GetComponentInChildren<TokMartHorizontalFade>(true);
            if (!fade || !fade.TryGetComponent(out TokMartCanvasElement binding)) return;
            bool hidden = EditorGUILayout.Toggle("Hide menu fade", binding.hideFromGame);
            if (hidden != binding.hideFromGame)
            {
                Undo.RecordObject(binding, "Set menu fade visibility");
                binding.hideFromGame = hidden;
                SaveChange(binding);
                QueuePreview("ArtMenu_0", false);
            }

            var fields = new SerializedObject(fade);
            EditorGUILayout.PropertyField(fields.FindProperty("leftOpacity"));
            EditorGUILayout.PropertyField(fields.FindProperty("rightOpacity"));
            if (fields.ApplyModifiedProperties())
            {
                fade.GetComponent<Graphic>().SetVerticesDirty();
                RefreshPreview();
            }
        }

        void EditCredit(string label, string key, bool multiline = false)
        {
            var group = Find(canvas, "DrawSettings5_0/" + key);
            if (!group) return;
            var text = group.GetComponentInChildren<Text>(true);
            var tmp = group.GetComponentInChildren<TMP_Text>(true);
            if (!text && !tmp) return;

            string before = text ? text.text : tmp.text;
            EditorGUILayout.LabelField(label);
            string after = multiline
                ? EditorGUILayout.TextArea(before, GUILayout.MinHeight(58))
                : EditorGUILayout.TextField(before);
            if (before == after) return;
            var component = text ? (Component)text : tmp;
            Undo.RecordObject(component, "Edit credits");
            if (text) text.text = after;
            else tmp.text = after;
            if (component.TryGetComponent(out TokMartCanvasElement binding))
            {
                Undo.RecordObject(binding, "Use authored credits");
                binding.bindGameData = false;
                SaveChange(binding);
            }
            SaveChange(component);
            RefreshPreview();
        }

        static void SaveChange(Component component)
        {
            EditorUtility.SetDirty(component);
            if (PrefabUtility.IsPartOfPrefabInstance(component))
                PrefabUtility.RecordPrefabInstancePropertyModifications(component);
            EditorSceneManager.MarkSceneDirty(component.gameObject.scene);
        }

        // The historical workspace command opens the layout editor without modifying project files.
        public static void Prepare() => OpenMenu();
    }
}
