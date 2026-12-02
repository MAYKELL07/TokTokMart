using System.Collections.Generic;
using System.Linq;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;

namespace GokilKisah.Editor
{
    static class TokMartUiAudit
    {
        public static string Summarize(TokMartCanvas design)
        {
            var issues = new List<string>();
            if (design)
            {
                CheckCanvas(design.gameObject, issues);
                CheckBindings(design, issues);
                if (!PrefabUtility.IsPartOfPrefabAsset(design) &&
                    design.gameObject.scene.GetRootGameObjects().Any(root => root.GetComponent<StoreGameController>()))
                    CheckEventSystem(design, issues);
            }

            CheckPrefab<PunchCardUI>(TokMartUIWorkspace.PunchCardPrefab, issues);
            CheckPrefab<RestockPanel>(TokMartUIWorkspace.RestockPrefab, issues);
            if (!design) CheckPrefab<TokMartCanvas>(TokMartUIWorkspace.CanvasTemplate, issues);

            return issues.Count == 0
                ? "UI reference check passed."
                : string.Join("\n", issues);
        }

        static void CheckCanvas(GameObject root, List<string> issues)
        {
            string title = root.name;
            if (!root.TryGetComponent(out Canvas canvas) || canvas.renderMode != RenderMode.ScreenSpaceOverlay)
                issues.Add(title + " needs a Screen Space Overlay Canvas.");
            if (!root.TryGetComponent(out CanvasScaler scaler) ||
                scaler.uiScaleMode != CanvasScaler.ScaleMode.ScaleWithScreenSize ||
                scaler.referenceResolution != new Vector2(1600, 900))
                issues.Add(title + " needs a 1600 × 900 reference Canvas Scaler.");
            if (!root.TryGetComponent<GraphicRaycaster>(out _))
                issues.Add(title + " is missing a Graphic Raycaster.");
            int missingScripts = root.GetComponentsInChildren<Transform>(true)
                .Sum(node => GameObjectUtility.GetMonoBehavioursWithMissingScriptCount(node.gameObject));
            if (missingScripts > 0) issues.Add(title + " has " + missingScripts + " missing script references.");
        }

        static void CheckBindings(TokMartCanvas canvas, List<string> issues)
        {
            if (!canvas.designRoot || !canvas.designRoot.IsChildOf(canvas.transform))
            {
                issues.Add(canvas.name + " needs a Design Root inside the Canvas.");
                return;
            }

            var elements = canvas.designRoot.GetComponentsInChildren<TokMartCanvasElement>(true);
            var keys = new HashSet<string>();
            foreach (var binding in elements)
            {
                if (!keys.Add(binding.key))
                    issues.Add("Duplicate binding " + binding.key + ".");
                if (string.IsNullOrWhiteSpace(binding.key))
                    issues.Add(binding.name + " has an empty binding key.");
                bool present = binding.kind switch
                {
                    "Text" => binding.GetComponent<Text>() || binding.GetComponent<TMP_Text>(),
                    "Image" => binding.GetComponent<RawImage>(),
                    "Panel" => binding.GetComponent<Image>(),
                    "Button" => binding.GetComponent<Button>(),
                    "Slider" => binding.GetComponent<Slider>(),
                    _ => true
                };
                if (!present) issues.Add(binding.key + " needs its " + binding.kind + " component.");
            }

            foreach (var screen in TokMartUIWorkspace.Screens)
                if (!keys.Contains(screen.Key)) issues.Add("Missing screen " + screen.Label + ".");
        }

        static void CheckEventSystem(TokMartCanvas design, List<string> issues)
        {
            var events = design.gameObject.scene.GetRootGameObjects()
                .SelectMany(root => root.GetComponentsInChildren<EventSystem>(true))
                .Where(system => system.isActiveAndEnabled)
                .ToArray();

            if (events.Length != 1 || !events[0].TryGetComponent<InputSystemUIInputModule>(out _))
                issues.Add("MainShop needs one active EventSystem with an Input System UI Input Module.");
        }

        static void CheckPrefab<T>(string path, List<string> issues) where T : MonoBehaviour
        {
            var root = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (!root || !root.TryGetComponent(out T component))
            {
                issues.Add("Missing " + typeof(T).Name + " on " + System.IO.Path.GetFileName(path) + ".");
                return;
            }

            CheckCanvas(root, issues);
            if (component is TokMartCanvas canvas)
            {
                CheckBindings(canvas, issues);
                return;
            }

            var serialized = new SerializedObject(component);
            var property = serialized.GetIterator();
            if (!property.NextVisible(true)) return;
            do
            {
                if (property.propertyType == SerializedPropertyType.ObjectReference &&
                    !property.objectReferenceValue)
                    issues.Add(root.name + " has an unassigned " + property.propertyPath + ".");
            }
            while (property.NextVisible(true));
        }
    }
}
