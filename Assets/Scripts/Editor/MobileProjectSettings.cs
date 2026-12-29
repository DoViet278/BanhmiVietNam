using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace BanhMi.EditorTools
{
    /// <summary>Applies the mobile, portrait and 2D project settings the game expects.</summary>
    public static class MobileProjectSettings
    {
        private const string BundleId = "com.banhmivietnam.streetfoodtycoon";

        [MenuItem("Banh Mi/Apply Mobile Project Settings")]
        public static void Apply()
        {
            PlayerSettings.productName = "Bánh Mì Việt Nam";
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.Portrait;
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.Android, BundleId);
            PlayerSettings.SetApplicationIdentifier(NamedBuildTarget.iOS, BundleId);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.Android.targetArchitectures = AndroidArchitecture.ARM64;
            EditorSettings.defaultBehaviorMode = EditorBehaviorMode.Mode2D;

            // The game scene loads first; any other scene stays listed but is not built.
            List<EditorBuildSettingsScene> others = EditorBuildSettings.scenes
                .Where(scene => scene.path != PrototypeSceneBuilder.ScenePath)
                .Select(scene => new EditorBuildSettingsScene(scene.path, false))
                .ToList();
            others.Insert(0, new EditorBuildSettingsScene(PrototypeSceneBuilder.ScenePath, true));
            EditorBuildSettings.scenes = others.ToArray();

            AssetDatabase.SaveAssets();
            Debug.Log("Banh Mi: mobile project settings applied.");
        }
    }
}
