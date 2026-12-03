// HK Tenement Pack - render-pipeline material setup.
// The package ships materials for the Built-in pipeline (Standard shader). Each material also stores
// the URP (_BaseMap/_BaseColor) and HDRP (_BaseColorMap/_NormalMap/_MaskMap/_EmissiveColorMap) texture
// slots, so switching shader is lossless. On load this script detects URP/HDRP and converts the
// package's materials automatically (once). It can also be run from:
//   Tools > HK Tenement Pack > Convert Materials to Active Render Pipeline
//   Tools > HK Tenement Pack > Revert Materials to Built-in (Standard)
// No compile-time dependency on URP/HDRP packages.
using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace HKTenementPack.Editor
{
    [InitializeOnLoad]
    public static class HKTenementPipelineSetup
    {
        const string MaterialFolderToken = "/HKTenementPack/Materials";
        const string MenuRoot = "Tools/HK Tenement Pack/";

        enum Pipeline { BuiltIn, URP, HDRP }

        static HKTenementPipelineSetup()
        {
            EditorApplication.delayCall += AutoConvert;
        }

        static Pipeline Active()
        {
            var rp = GraphicsSettings.currentRenderPipeline;
            if (rp == null) return Pipeline.BuiltIn;
            var n = rp.GetType().FullName ?? "";
            if (n.Contains("HighDefinition")) return Pipeline.HDRP;
            if (n.Contains("Universal")) return Pipeline.URP;
            return Pipeline.BuiltIn;
        }

        static Material[] PackMaterials()
        {
            return AssetDatabase.FindAssets("t:Material")
                .Select(AssetDatabase.GUIDToAssetPath)
                .Where(p => p.Replace('\\', '/').Contains(MaterialFolderToken))
                .Select(AssetDatabase.LoadAssetAtPath<Material>)
                .Where(m => m != null).ToArray();
        }

        static void AutoConvert()
        {
            var p = Active();
            if (p == Pipeline.BuiltIn) return;
            var mats = PackMaterials();
            if (mats.Any(m => m.shader != null && (m.shader.name == "Standard" || m.shader.name.StartsWith("Hidden/InternalErrorShader"))))
            {
                Convert(p, mats);
                Debug.Log($"[HK Tenement Pack] Converted {mats.Length} materials to {p}. Use '{MenuRoot}' to re-run or revert.");
            }
        }

        [MenuItem(MenuRoot + "Convert Materials to Active Render Pipeline")]
        static void ConvertMenu() { Convert(Active(), PackMaterials()); }

        [MenuItem(MenuRoot + "Revert Materials to Built-in (Standard)")]
        static void RevertMenu() { Convert(Pipeline.BuiltIn, PackMaterials()); }

        static void Convert(Pipeline p, Material[] mats)
        {
            foreach (var m in mats)
            {
                Undo.RecordObject(m, "HK Tenement material conversion");
                // Shared data read from whichever slots are populated.
                Texture albedo = Tex(m, "_MainTex", "_BaseMap", "_BaseColorMap");
                Texture normal = Tex(m, "_BumpMap", "_NormalMap");
                Texture mask = Tex(m, "_MetallicGlossMap", "_MaskMap");
                Texture emis = Tex(m, "_EmissionMap", "_EmissiveColorMap");
                Vector2 st = TexScale(m, "_MainTex", "_BaseMap", "_BaseColorMap");
                Color tint = m.HasProperty("_Color") ? m.GetColor("_Color") : Color.white;
                Color emisCol = m.HasProperty("_EmissionColor") ? m.GetColor("_EmissionColor") : Color.black;
                bool cutout = m.name.IndexOf("Grille", StringComparison.OrdinalIgnoreCase) >= 0 || m.GetTag("RenderType", false) == "TransparentCutout";

                string shaderName = p == Pipeline.URP ? "Universal Render Pipeline/Lit"
                                  : p == Pipeline.HDRP ? "HDRP/Lit" : "Standard";
                var sh = Shader.Find(shaderName);
                if (sh == null) { Debug.LogWarning("[HK Tenement Pack] Shader not found: " + shaderName); return; }
                m.shader = sh;
                m.shaderKeywords = new string[0];

                Set(m, "_MainTex", albedo); Set(m, "_BaseMap", albedo); Set(m, "_BaseColorMap", albedo);
                Set(m, "_BumpMap", normal); Set(m, "_NormalMap", normal);
                Set(m, "_MetallicGlossMap", mask); Set(m, "_MaskMap", mask); Set(m, "_OcclusionMap", mask);
                Set(m, "_EmissionMap", emis); Set(m, "_EmissiveColorMap", emis);
                foreach (var n in new[] { "_MainTex", "_BaseMap", "_BaseColorMap", "_BumpMap", "_NormalMap", "_MetallicGlossMap", "_MaskMap", "_OcclusionMap", "_EmissionMap", "_EmissiveColorMap" })
                    if (m.HasProperty(n)) m.SetTextureScale(n, st);
                if (m.HasProperty("_Color")) m.SetColor("_Color", tint);
                if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", tint);

                switch (p)
                {
                    case Pipeline.BuiltIn:
                        F(m, "_GlossMapScale", 1); F(m, "_OcclusionStrength", 1);
                        if (normal) m.EnableKeyword("_NORMALMAP");
                        if (mask) m.EnableKeyword("_METALLICGLOSSMAP");
                        if (emis) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emisCol); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; }
                        if (cutout) { F(m, "_Mode", 1); m.EnableKeyword("_ALPHATEST_ON"); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)RenderQueue.AlphaTest; }
                        else { F(m, "_Mode", 0); m.SetOverrideTag("RenderType", ""); m.renderQueue = -1; }
                        break;

                    case Pipeline.URP:
                        F(m, "_WorkflowMode", 1); F(m, "_Smoothness", 1); F(m, "_OcclusionStrength", 1);
                        F(m, "_Surface", 0); F(m, "_Blend", 0); F(m, "_SrcBlend", 1); F(m, "_DstBlend", 0); F(m, "_ZWrite", 1);
                        F(m, "_Cull", 2);
                        if (normal) m.EnableKeyword("_NORMALMAP");
                        if (mask) { m.EnableKeyword("_METALLICSPECGLOSSMAP"); m.EnableKeyword("_OCCLUSIONMAP"); }
                        if (emis) { m.EnableKeyword("_EMISSION"); m.SetColor("_EmissionColor", emisCol); m.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive; }
                        F(m, "_AlphaClip", cutout ? 1 : 0);
                        if (cutout) { m.EnableKeyword("_ALPHATEST_ON"); m.SetOverrideTag("RenderType", "TransparentCutout"); m.renderQueue = (int)RenderQueue.AlphaTest; }
                        else { m.SetOverrideTag("RenderType", "Opaque"); m.renderQueue = (int)RenderQueue.Geometry; }
                        break;

                    case Pipeline.HDRP:
                        F(m, "_Metallic", 1); F(m, "_MetallicRemapMin", 0); F(m, "_MetallicRemapMax", 1); F(m, "_Smoothness", 1);
                        F(m, "_SmoothnessRemapMin", 0); F(m, "_SmoothnessRemapMax", 1);
                        F(m, "_AORemapMin", 0); F(m, "_AORemapMax", 1);
                        if (emis)
                        {
                            // HDRP emission is physical (nits): scale the LDR colour up.
                            Color c = emisCol.linear * 800f; c.a = 1f;
                            if (m.HasProperty("_EmissiveColor")) m.SetColor("_EmissiveColor", c);
                            if (m.HasProperty("_EmissiveColorLDR")) m.SetColor("_EmissiveColorLDR", emisCol);
                            F(m, "_EmissiveIntensity", 800f);
                        }
                        F(m, "_AlphaCutoffEnable", cutout ? 1 : 0);
                        F(m, "_DoubleSidedEnable", 0);
                        ValidateHdrp(m);
                        break;
                }
                EditorUtility.SetDirty(m);
            }
            AssetDatabase.SaveAssets();
        }

        static Texture Tex(Material m, params string[] names)
        {
            foreach (var n in names)
                if (m.HasProperty(n) && m.GetTexture(n) != null) return m.GetTexture(n);
            return null;
        }

        static Vector2 TexScale(Material m, params string[] names)
        {
            foreach (var n in names)
                if (m.HasProperty(n) && m.GetTexture(n) != null) return m.GetTextureScale(n);
            return Vector2.one;
        }

        static void Set(Material m, string n, Texture t) { if (m.HasProperty(n)) m.SetTexture(n, t); }
        static void F(Material m, string n, float v) { if (m.HasProperty(n)) m.SetFloat(n, v); }

        static void ValidateHdrp(Material m)
        {
            // HDShaderUtils.ResetMaterialKeywords(Material) – called via reflection so the pack compiles without HDRP.
            var t = Type.GetType("UnityEditor.Rendering.HighDefinition.HDShaderUtils, Unity.RenderPipelines.HighDefinition.Editor");
            var mi = t?.GetMethod("ResetMaterialKeywords", System.Reflection.BindingFlags.Static | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.NonPublic,
                                  null, new[] { typeof(Material) }, null);
            if (mi != null) mi.Invoke(null, new object[] { m });
            else
            {
                if (m.GetTexture("_NormalMap")) m.EnableKeyword("_NORMALMAP");
                if (m.GetTexture("_MaskMap")) m.EnableKeyword("_MASKMAP");
                if (m.HasProperty("_EmissiveColorMap") && m.GetTexture("_EmissiveColorMap")) m.EnableKeyword("_EMISSIVE_COLOR_MAP");
                if (m.HasProperty("_AlphaCutoffEnable") && m.GetFloat("_AlphaCutoffEnable") > 0.5f) m.EnableKeyword("_ALPHATEST_ON");
            }
        }
    }
}
