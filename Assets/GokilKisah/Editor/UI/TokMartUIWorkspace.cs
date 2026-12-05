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
            ("DrawSettings3_0", "Boss Practice"),
            ("DrawSettings4_0", "Control Settings"),
            ("DrawSettings5_0", "Credits")
        };

        static readonly string[] PunchCardScreens = { "Choose a Shift", "Shift Results", "Shift Transition" };

        [SerializeField] TokMartCanvas canvas;
        [SerializeField] bool touch, duringShift, variants, savedLayouts, appearance;
        Vector2 scroll;
        string pendingKey, previewKey, previewError, validation;
        Scene sampleScene;
        StoreGameController sample;

        [MenuItem("TokTokMart/UI/Open UI Layout Editor")]
        public static void OpenMenu() => Open(CurrentCanvas());

        [MenuItem("TokTokMart/UI/Clear UI Preview")]
        public static void ClearPreview() => TokMartUiPreview.Clear();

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
            window.pendingKey = key;
            window.Repaint();
        }

        void OnEnable() => Undo.postprocessModifications += UpdatePreviewVisibility;

        UndoPropertyModification[] UpdatePreviewVisibility(UndoPropertyModification[] changes)
        {
            if (TokMartUiPreview.IsActive && previewKey != null && changes.Any(change =>
                change.currentValue.target is TokMartCanvasElement &&
                change.currentValue.propertyPath == nameof(TokMartCanvasElement.hideFromGame)))
            {
                pendingKey = previewKey;
                Repaint();
            }
            return changes;
        }

        void OnDisable()
        {
            Undo.postprocessModifications -= UpdatePreviewVisibility;
            TokMartUiPreview.Clear();
            if (sampleScene.IsValid()) EditorSceneManager.ClosePreviewScene(sampleScene);
        }

        void ApplyPreview(string key)
        {
            var selected = Find(canvas, key);
            if (!selected) return;
            var elements = canvas.designRoot.GetComponentsInChildren<TokMartCanvasElement>(true);
            IEnumerable<TokMartCanvasElement> visible;
            bool storedTemplate = PrefabStageUtility.GetCurrentPrefabStage()?.assetPath == CanvasTemplate;
            if (!storedTemplate && Screens.Any(screen => screen.Key == key))
            {
                if (!sample)
                {
                    sampleScene = EditorSceneManager.NewPreviewScene();
                    var host = new GameObject("UI preview state") { hideFlags = HideFlags.HideAndDontSave };
                    SceneManager.MoveGameObjectToScene(host, sampleScene);
                    sample = host.AddComponent<StoreGameController>();
                }
                visible = sample.CollectUiPreview(canvas, key, touch, duringShift, variants);
            }
            else
            {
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
            TokMartUiPreview.Show(canvas.gameObject.scene, elements.Select(e => e.gameObject), visibleObjects.Contains);
            previewKey = key;
            SelectAndFrame(selected.transform as RectTransform, canvas.designRoot);
        }

        void OnGUI()
        {
            canvas = CurrentCanvas();
            if (Event.current.type == EventType.Repaint && pendingKey != null && canvas)
            {
                var requested = pendingKey;
                pendingKey = null;
                try { ApplyPreview(requested); previewError = null; }
                catch (Exception exception) { previewError = exception.Message; Debug.LogException(exception); }
            }

            using var disabled = new EditorGUI.DisabledScope(EditorApplication.isPlayingOrWillChangePlaymode);
            using var scrolling = new EditorGUILayout.ScrollViewScope(scroll);
            scroll = scrolling.scrollPosition;
            var stage = PrefabStageUtility.GetCurrentPrefabStage();
            if (stage != null)
            {
                if (GUILayout.Button("Return to Scene"))
                {
                    TokMartUiPreview.Clear();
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
                using (new EditorGUI.DisabledScope(!TokMartUiPreview.IsActive))
                {
                    if (GUILayout.Button("Clear Preview")) TokMartUiPreview.Clear();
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
            variants = EditorGUILayout.Toggle("Show alerts and task progress", variants);
            if (EditorGUI.EndChangeCheck() && TokMartUiPreview.IsActive && previewKey != null)
                pendingKey = previewKey;

            var keys = canvas.designRoot
                ? new HashSet<string>(canvas.designRoot.GetComponentsInChildren<TokMartCanvasElement>(true).Select(element => element.key))
                : new HashSet<string>();
            foreach (var (key, label) in Screens)
                if (keys.Contains(key) && GUILayout.Button(label)) pendingKey = key;

            savedLayouts = EditorGUILayout.Foldout(savedLayouts, "Stored Canvas Layouts", true);
            if (savedLayouts && canvas.designRoot)
            {
                EditorGUILayout.HelpBox("Stored layouts are editable here. The game uses the screens listed above and the gameplay prefabs.", MessageType.Info);
                foreach (Transform root in canvas.designRoot)
                {
                    var element = root.GetComponent<TokMartCanvasElement>();
                    if (element && !Screens.Any(screen => screen.Key == element.key) && GUILayout.Button(root.name))
                        pendingKey = element.key;
                }
                if (PrefabStageUtility.GetCurrentPrefabStage() == null && GUILayout.Button("Open Stored Canvas Template"))
                {
                    TokMartUiPreview.Clear();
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
                pendingKey = "ArtMenu_0";
            }

            var fields = new SerializedObject(fade);
            EditorGUILayout.PropertyField(fields.FindProperty("leftOpacity"));
            EditorGUILayout.PropertyField(fields.FindProperty("rightOpacity"));
            if (fields.ApplyModifiedProperties()) fade.GetComponent<Graphic>().SetVerticesDirty();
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
