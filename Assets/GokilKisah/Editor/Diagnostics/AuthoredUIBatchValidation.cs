using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using Object = UnityEngine.Object;

namespace GokilKisah.Editor
{
    public static class AuthoredUIBatchValidation
    {
        public static void Run()
        {
            if (!Application.isBatchMode)
                throw new InvalidOperationException("Use Validate UI References in the layout editor.");

            EditorSceneManager.OpenScene(TokMartProjectPaths.MainScene);
            var game = Object.FindFirstObjectByType<StoreGameController>();
            if (!game || !game.editableUI)
                throw new InvalidOperationException("MainShop is missing its assigned UI Canvas.");

            string result = TokMartUiAudit.Summarize(game.editableUI);
            bool passed = result.StartsWith("UI reference check passed", StringComparison.Ordinal);
            if (passed) Debug.Log(result);
            else Debug.LogError(result);
            EditorApplication.Exit(passed ? 0 : 1);
        }
    }
}
