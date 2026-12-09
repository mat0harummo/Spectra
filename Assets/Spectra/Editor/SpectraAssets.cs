using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

// Создаёт материалы, которыми игра красит свои объекты (см. Look.cs).
// Они лежат в Resources, поэтому шейдеры URP точно попадают в сборку.
public static class SpectraAssets
{
    private const string Folder = "Assets/Spectra/Resources";

    [MenuItem("Spectra/Создать материалы")]
    public static void CreateMaterials()
    {
        Directory.CreateDirectory(Folder);
        Make("SpectraLit", "Universal Render Pipeline/Lit", false);
        Make("SpectraUnlit", "Universal Render Pipeline/Unlit", false);
        Make("SpectraGlass", "Universal Render Pipeline/Unlit", true);
        AssetDatabase.SaveAssets();
    }

    private static void Make(string name, string shaderName, bool transparent)
    {
        string path = $"{Folder}/{name}.mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null)
            return;

        var material = new Material(Shader.Find(shaderName));
        if (transparent)
        {
            material.SetFloat("_Surface", 1f); // Transparent
            material.SetFloat("_Blend", 0f);   // Alpha
            material.SetFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
            material.SetFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_SrcBlendAlpha", (float)BlendMode.One);
            material.SetFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
            material.SetFloat("_ZWrite", 0f);
            material.SetOverrideTag("RenderType", "Transparent");
            material.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            material.renderQueue = (int)RenderQueue.Transparent;
        }
        AssetDatabase.CreateAsset(material, path);
        Debug.Log("[Spectra] Создан материал " + path);
    }
}
