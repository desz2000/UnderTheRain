using System.IO;
using System.Reflection;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace UnderTheRain.Editor
{
    /// <summary>
    /// Ensures the URP 3D renderer (UniversalRendererData) is registered alongside Renderer2D on UniversalRP.asset
    /// so migrated 2.5D scenes (like Prologue_Ruins) get real-time 3D lighting, additional light shadows, HDR,
    /// and post-processing Volumes while legacy 2D scenes (Act1_Sewers, test rooms) keep using Renderer2D at index 0.
    /// </summary>
    public static class Urp25DPipelineConfigurator
    {
        public const string UrpAssetPath = "Assets/Settings/UniversalRP.asset";
        public const string Renderer3DPath = "Assets/Settings/Renderer3D_25D.asset";
        public const string PrologueVolumeProfilePath = "Assets/_Project/Settings/PrologueVolumeProfile.asset";

        /// <summary>
        /// Ensures Renderer3D_25D exists, is registered on UniversalRP.asset, enables additional-light shadows & HDR,
        /// and returns the renderer index to assign via UniversalAdditionalCameraData.SetRenderer(index).
        /// </summary>
        public static int Ensure3DRendererRegistered()
        {
            var urp = AssetDatabase.LoadAssetAtPath<UniversalRenderPipelineAsset>(UrpAssetPath);
            if (urp == null)
            {
                Debug.LogError($"[Urp25D] UniversalRenderPipelineAsset not found at {UrpAssetPath}");
                return 0;
            }

            var renderer3D = EnsureUniversalRendererAsset();

            var urpSo = new SerializedObject(urp);
            urpSo.FindProperty("m_SupportsHDR").boolValue = true;
            urpSo.FindProperty("m_AdditionalLightsRenderingMode").intValue = 1; // PerPixel
            urpSo.FindProperty("m_AdditionalLightsPerObjectLimit").intValue = 8;
            urpSo.FindProperty("m_AdditionalLightShadowsSupported").boolValue = true;
            urpSo.FindProperty("m_AdditionalLightsShadowmapResolution").intValue = 2048;
            urpSo.FindProperty("m_SoftShadowsSupported").boolValue = true;
            urpSo.FindProperty("m_ShadowDistance").floatValue = 65f;

            var listProp = urpSo.FindProperty("m_RendererDataList");
            int rendererIndex = -1;
            for (int i = 0; i < listProp.arraySize; i++)
            {
                if (listProp.GetArrayElementAtIndex(i).objectReferenceValue == renderer3D)
                {
                    rendererIndex = i;
                    break;
                }
            }

            if (rendererIndex < 0)
            {
                rendererIndex = listProp.arraySize;
                listProp.InsertArrayElementAtIndex(rendererIndex);
                listProp.GetArrayElementAtIndex(rendererIndex).objectReferenceValue = renderer3D;
            }

            // Keep index 0 (Renderer2D) as the default so unmigrated 2D scenes keep working untouched.
            urpSo.FindProperty("m_DefaultRendererIndex").intValue = 0;
            urpSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(urp);
            AssetDatabase.SaveAssets();
            return rendererIndex;
        }

        private static UniversalRendererData EnsureUniversalRendererAsset()
        {
            Directory.CreateDirectory(Path.GetDirectoryName(Renderer3DPath));
            var data = AssetDatabase.LoadAssetAtPath<UniversalRendererData>(Renderer3DPath);
            if (data == null)
            {
                data = ScriptableObject.CreateInstance<UniversalRendererData>();
                ResourceReloader.ReloadAllNullIn(data, UniversalRenderPipelineAsset.packagePath);
                AssetDatabase.CreateAsset(data, Renderer3DPath);
            }
            else
            {
                ResourceReloader.ReloadAllNullIn(data, UniversalRenderPipelineAsset.packagePath);
            }

            var so = new SerializedObject(data);
            var postProp = so.FindProperty("postProcessData");
            if (postProp != null && postProp.objectReferenceValue == null)
            {
                var renderer2D = AssetDatabase.LoadAssetAtPath<ScriptableRendererData>("Assets/Settings/Renderer2D.asset");
                if (renderer2D != null)
                {
                    var r2dSo = new SerializedObject(renderer2D);
                    var r2dPost = r2dSo.FindProperty("m_PostProcessData");
                    if (r2dPost != null && r2dPost.objectReferenceValue != null)
                    {
                        postProp.objectReferenceValue = r2dPost.objectReferenceValue;
                    }
                }
            }
            so.ApplyModifiedPropertiesWithoutUndo();

            EnsureSsaoFeature(data);

            EditorUtility.SetDirty(data);
            return data;
        }

        private static void EnsureSsaoFeature(UniversalRendererData data)
        {
            foreach (var feature in data.rendererFeatures)
            {
                if (feature != null && feature.GetType().Name.Contains("ScreenSpaceAmbientOcclusion"))
                {
                    feature.SetActive(true);
                    return;
                }
            }

            var ssaoType = typeof(UniversalRendererData).Assembly.GetType(
                "UnityEngine.Rendering.Universal.ScreenSpaceAmbientOcclusion");
            if (ssaoType == null) return;

            var ssao = ScriptableObject.CreateInstance(ssaoType) as ScriptableRendererFeature;
            if (ssao == null) return;
            ssao.name = "SSAO_25D";
            AssetDatabase.AddObjectToAsset(ssao, data);

            // Subtle ambient occlusion per art-bible §6 to ground props & corners without dirtying pixel art.
            var ssaoSo = new SerializedObject(ssao);
            var settings = ssaoSo.FindProperty("m_Settings");
            if (settings != null)
            {
                var intensity = settings.FindPropertyRelative("Intensity");
                if (intensity != null) intensity.floatValue = 0.55f;
                var radius = settings.FindPropertyRelative("Radius");
                if (radius != null) radius.floatValue = 0.35f;
            }
            ssaoSo.ApplyModifiedPropertiesWithoutUndo();

            data.rendererFeatures.Add(ssao);
            var dataSo = new SerializedObject(data);
            var mapProp = dataSo.FindProperty("m_RendererFeatureMap");
            if (mapProp != null)
            {
                mapProp.arraySize = data.rendererFeatures.Count;
                for (int i = 0; i < data.rendererFeatures.Count; i++)
                {
                    if (AssetDatabase.TryGetGUIDAndLocalFileIdentifier(data.rendererFeatures[i], out _, out long localId))
                    {
                        mapProp.GetArrayElementAtIndex(i).longValue = localId;
                    }
                }
            }
            dataSo.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>
        /// Builds or updates the Prologue 2.5D VolumeProfile following art-bible §6:
        /// HDR Bloom, ACES/Neutral Tonemapping, Color Adjustments, Vignette, fine Film Grain,
        /// Split Toning (cold blue-violet shadows / warm amber highlights), and Depth of Field focused on Z = 0.
        /// </summary>
        public static VolumeProfile EnsurePrologueVolumeProfile(float focusDistanceToPlayPlane)
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PrologueVolumeProfilePath));
            var profile = AssetDatabase.LoadAssetAtPath<VolumeProfile>(PrologueVolumeProfilePath);
            if (profile == null)
            {
                profile = ScriptableObject.CreateInstance<VolumeProfile>();
                AssetDatabase.CreateAsset(profile, PrologueVolumeProfilePath);
            }

            // 1. Bloom (threshold 0.92, intensity 0.95, scatter 0.68)
            var bloom = GetOrAdd<Bloom>(profile);
            bloom.threshold.Override(0.92f);
            bloom.intensity.Override(0.95f);
            bloom.scatter.Override(0.68f);
            bloom.highQualityFiltering.Override(true);

            // 2. Tonemapping (Neutral for crisp pixel ramp preservation while taming HDR emissives)
            var tonemapping = GetOrAdd<Tonemapping>(profile);
            tonemapping.mode.Override(TonemappingMode.Neutral);

            // 3. Color Adjustments (contrast +16, subtle neo-noir saturation boost)
            var colorAdj = GetOrAdd<ColorAdjustments>(profile);
            colorAdj.postExposure.Override(0.12f);
            colorAdj.contrast.Override(16f);
            colorAdj.saturation.Override(6f);

            // 4. Split Toning (hue-shifted cold shadows #121826, warm amber highlights #F0B45C)
            var split = GetOrAdd<SplitToning>(profile);
            split.shadows.Override(new Color(0.32f, 0.38f, 0.54f, 1f));
            split.highlights.Override(new Color(0.62f, 0.54f, 0.42f, 1f));
            split.balance.Override(-12f);

            // 5. Vignette (0.30)
            var vignette = GetOrAdd<Vignette>(profile);
            vignette.color.Override(new Color(0.02f, 0.03f, 0.05f, 1f));
            vignette.intensity.Override(0.30f);
            vignette.smoothness.Override(0.38f);

            // 6. Film Grain (Thin1, 0.18)
            var grain = GetOrAdd<FilmGrain>(profile);
            grain.type.Override(FilmGrainLookup.Thin1);
            grain.intensity.Override(0.18f);
            grain.response.Override(0.75f);

            // 7. Depth of Field (Bokeh focused directly on Z = 0 play plane; distant tunnel & foreground cables softly blur)
            var dof = GetOrAdd<DepthOfField>(profile);
            dof.mode.Override(DepthOfFieldMode.Bokeh);
            dof.focusDistance.Override(focusDistanceToPlayPlane);
            dof.focalLength.Override(58f);
            dof.aperture.Override(4.2f);
            dof.bladeCount.Override(6);

            EditorUtility.SetDirty(profile);
            AssetDatabase.SaveAssets();
            return profile;
        }

        private static T GetOrAdd<T>(VolumeProfile profile) where T : VolumeComponent
        {
            if (!profile.TryGet(out T component))
            {
                component = profile.Add<T>(overrides: true);
                component.active = true;
            }
            component.active = true;
            return component;
        }
    }
}
