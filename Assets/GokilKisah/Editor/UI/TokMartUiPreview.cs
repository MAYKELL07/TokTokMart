using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace GokilKisah.Editor
{
    [InitializeOnLoad]
    static class TokMartUiPreview
    {
        const string ActiveProperty = "m_IsActive";
        static readonly EditorCurveBinding ActiveBinding =
            EditorCurveBinding.FloatCurve("", typeof(GameObject), ActiveProperty);

        static AnimationModeDriver driver;
        static Scene targetScene;

        static TokMartUiPreview()
        {
            EditorSceneManager.sceneSaving += (scene, _) => { if (scene == targetScene) Clear(); };
            EditorSceneManager.sceneClosing += (scene, _) => { if (scene == targetScene) Clear(); };
            PrefabStage.prefabStageOpened += _ => Clear();
            PrefabStage.prefabSaving += root => { if (root.scene == targetScene) Clear(); };
            PrefabStage.prefabStageClosing += stage => { if (stage.scene == targetScene) Clear(); };
            EditorApplication.playModeStateChanged += change =>
            {
                if (change == PlayModeStateChange.ExitingEditMode) Clear();
            };
            AssemblyReloadEvents.beforeAssemblyReload += Clear;
            EditorApplication.quitting += Clear;
        }

        public static bool IsActive => driver && AnimationMode.InAnimationMode(driver);

        public static void Show(Scene scene, IEnumerable<GameObject> objects, Func<GameObject, bool> isVisible)
        {
            Clear();
            if (AnimationMode.InAnimationMode())
                throw new InvalidOperationException("Close the current Animation preview before previewing the UI.");

            driver = ScriptableObject.CreateInstance<AnimationModeDriver>();
            driver.name = "TokTokMart UI Preview";
            driver.hideFlags = HideFlags.HideAndDontSave;
            targetScene = scene;
            AnimationMode.StartAnimationMode(driver);
            try
            {
                foreach (var item in objects)
                {
                    if (!item) continue;
                    bool visible = isVisible(item);
                    if (item.activeSelf == visible) continue;
                    AnimationMode.AddPropertyModification(ActiveBinding, new PropertyModification
                    {
                        target = item,
                        propertyPath = ActiveProperty,
                        value = item.activeSelf ? "1" : "0"
                    }, true);
                    item.SetActive(visible);
                }
            }
            catch
            {
                Clear();
                throw;
            }

            SceneView.RepaintAll();
            EditorApplication.RepaintHierarchyWindow();
        }

        public static void Clear()
        {
            if (!driver) return;
            if (AnimationMode.InAnimationMode(driver)) AnimationMode.StopAnimationMode(driver);
            Object.DestroyImmediate(driver);
            driver = null;
            targetScene = default;
            SceneView.RepaintAll();
            EditorApplication.RepaintHierarchyWindow();
        }
    }
}
