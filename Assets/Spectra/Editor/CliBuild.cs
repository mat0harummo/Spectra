using System.Linq;
using UnityEditor;
using UnityEditor.Build.Reporting;
using UnityEditor.XR.Management;
using UnityEditor.XR.Management.Metadata;
using UnityEngine;
using UnityEngine.XR.Management;
using UnityEngine.XR.OpenXR;

// Сборка APK для Quest из командной строки:
// Unity.exe -batchmode -quit -projectPath . -buildTarget Android -executeMethod CliBuild.BuildQuest
public static class CliBuild
{
    [MenuItem("Spectra/Собрать APK для Quest")]
    public static void BuildQuest()
    {
        if (EditorUserBuildSettings.activeBuildTarget != BuildTarget.Android)
            EditorUserBuildSettings.SwitchActiveBuildTarget(BuildTargetGroup.Android, BuildTarget.Android);

        SetupQuestXR();
        SpectraAssets.CreateMaterials();

        var options = new BuildPlayerOptions
        {
            scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
            locationPathName = "Spectra.apk",
            target = BuildTarget.Android,
            options = BuildOptions.Development,
        };

        var report = BuildPipeline.BuildPlayer(options);
        Debug.Log($"[CliBuild] {report.summary.result}, {report.summary.totalSize / (1024 * 1024)} MB, ошибок: {report.summary.totalErrors}");
        if (Application.isBatchMode)
            EditorApplication.Exit(report.summary.result == BuildResult.Succeeded ? 0 : 1);
    }

    // Включает OpenXR и поддержку Meta Quest для Android (без этого игра в шлеме висит на загрузке).
    [MenuItem("Spectra/Настроить XR для Quest")]
    public static void SetupQuestXR()
    {
        const BuildTargetGroup android = BuildTargetGroup.Android;

        EditorBuildSettings.TryGetConfigObject(XRGeneralSettings.settingsKey, out XRGeneralSettingsPerBuildTarget perTarget);
        if (perTarget == null)
        {
            Debug.LogError("[CliBuild] Не найден XRGeneralSettingsPerBuildTarget");
            return;
        }

        if (!perTarget.HasManagerSettingsForBuildTarget(android))
            perTarget.CreateDefaultManagerSettingsForBuildTarget(android);

        var general = perTarget.SettingsForBuildTarget(android);
        general.InitManagerOnStart = true;
        var assigned = XRPackageMetadataStore.AssignLoader(general.Manager, "UnityEngine.XR.OpenXR.OpenXRLoader", android);
        Debug.Log($"[CliBuild] OpenXR для Android: {assigned}");

        string[] wanted =
        {
            "MetaQuestFeature",
            "OculusTouchControllerProfile",
            "MetaQuestTouchPlusControllerProfile",
            "MetaQuestTouchProControllerProfile",
        };
        var openxr = OpenXRSettings.GetSettingsForBuildTargetGroup(android);
        foreach (var feature in openxr.GetFeatures())
        {
            if (wanted.Contains(feature.GetType().Name) && !feature.enabled)
            {
                feature.enabled = true;
                EditorUtility.SetDirty(feature);
                Debug.Log($"[CliBuild] Включено: {feature.GetType().Name}");
            }
        }

        EditorUtility.SetDirty(general);
        EditorUtility.SetDirty(perTarget);
        AssetDatabase.SaveAssets();
    }
}
