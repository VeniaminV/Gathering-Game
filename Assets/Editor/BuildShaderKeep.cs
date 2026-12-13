#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;
using UnityEngine.Rendering;

// v0.42: a phone or Steam build only keeps the shaders (and shader variants) that some asset in the build uses.
// The game makes every material in code, so nothing did: in a build Shader.Find("Standard") could come back null
// (pink or missing world), the glow and see-through fade variants could be stripped, and the fog that DayNight turns
// on in code had no shader variants left (Unity strips fog modes the scene doesn't use). The Editor keeps everything,
// so none of this shows when you press Play.
// This makes a few small reference materials in Assets/Resources/ShaderKeep (anything in Resources goes into the
// build with its variants) and sets Graphics > Fog Modes to keep Linear. It runs when the Editor loads and before
// every build; it only writes what's missing.
[InitializeOnLoad]
public class BuildShaderKeep : IPreprocessBuildWithReport
{
    const string Dir = "Assets/Resources/ShaderKeep";
    public int callbackOrder => 0;

    static BuildShaderKeep() { EditorApplication.delayCall += Ensure; }
    public void OnPreprocessBuild(BuildReport report) { Ensure(); }

    static void Ensure()
    {
        if (!AssetDatabase.IsValidFolder("Assets/Resources")) AssetDatabase.CreateFolder("Assets", "Resources");
        if (!AssetDatabase.IsValidFolder(Dir)) AssetDatabase.CreateFolder("Assets/Resources", "ShaderKeep");

        var std = Shader.Find("Standard");
        if (std != null)
        {
            Make("StandardOpaque", std, m => { });
            Make("StandardGlow", std, m =>
            {
                m.EnableKeyword("_EMISSION");
                m.SetColor("_EmissionColor", Color.white);
                m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.RealtimeEmissive;
            });
            Make("StandardFade", std, m =>
            {
                m.SetFloat("_Mode", 2f);
                m.SetOverrideTag("RenderType", "Transparent");
                m.EnableKeyword("_ALPHABLEND_ON");
                m.renderQueue = (int)RenderQueue.Transparent;
            });
        }
        var model = Shader.Find("SurvivalCraft/Model");
        if (model != null) Make("Model", model, m => { });
        var modelFade = Shader.Find("SurvivalCraft/ModelFade");
        if (modelFade != null) Make("ModelFade", modelFade, m => { });

        // fog is switched on from code (linear): keep its variants even though the scene has no fog
        var gs = new SerializedObject(GraphicsSettings.GetGraphicsSettings());
        var strip = gs.FindProperty("m_FogStripping");
        var linear = gs.FindProperty("m_FogKeepLinear");
        if (strip != null && linear != null && (strip.intValue != 1 || !linear.boolValue))
        {
            strip.intValue = 1; // custom
            linear.boolValue = true;
            gs.ApplyModifiedProperties();
            AssetDatabase.SaveAssets();
        }
    }

    static void Make(string name, Shader shader, System.Action<Material> setup)
    {
        string path = Dir + "/" + name + ".mat";
        if (AssetDatabase.LoadAssetAtPath<Material>(path) != null) return;
        var m = new Material(shader) { enableInstancing = true }; // keeps the instancing variants too (NewArt turns instancing on)
        setup(m);
        AssetDatabase.CreateAsset(m, path);
        AssetDatabase.SaveAssets();
    }
}
#endif
