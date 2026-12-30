using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnderTheRain.World;

namespace UnderTheRain.Editor
{
    /// <summary>
    /// Renders high-resolution 1080p game-view stills of the 2.5D Prologue rooms (with HDR + Post-Processing)
    /// to PNG files in <c>docs/art-review/prologue-25d/</c>, so zone art, perspective framing, lighting,
    /// and post-processing can be reviewed without entering Play Mode (also works via Unity CLI -executeMethod).
    /// </summary>
    internal static class ArtPreviewRenderer
    {
        private const string ScenePath = "Assets/_Project/Scenes/Zones/Prologue_Ruins.unity";
        private const string OutputDir = "docs/art-review/prologue-25d";
        private const int Width = 1920;
        private const int Height = 1080;

        private static readonly (string file, string room, Vector2 center)[] Shots =
        {
            ("01_p1_awakening_platform", "Prologue_P1_MetroPlatform", new Vector2(-13f, 3.2f)),
            ("02_p1_derailed_wagon_and_booth", "Prologue_P1_MetroPlatform", new Vector2(8.5f, 3.2f)),
            ("03_p2_trench_and_walkways", "Prologue_P2_Gap", new Vector2(54f, 2.8f)),
            ("04_p3_debris_slab_and_office", "Prologue_P3_Debris", new Vector2(118f, 4.4f)),
            ("05_p3_bridge_and_generator", "Prologue_P3_Debris", new Vector2(138f, 2.8f)),
            ("06_p4_kitty_ducts_and_chimney", "Prologue_P4_Duct", new Vector2(178f, 5.2f)),
            ("07_p5_domus_lab_war_carcass", "Prologue_P5_HiddenLab", new Vector2(236f, 4.2f)),
            ("08_p5_observation_deck", "Prologue_P5_HiddenLab", new Vector2(226f, 9.8f)),
            ("09_p5a_lab_archive", "Prologue_P5a_LabArchive", new Vector2(280f, 17f)),
            ("10_p6_shaft_descent", "Prologue_P6_Descent", new Vector2(282f, -14f)),
            ("11_service_tunnel", "Prologue_T_ServiceTunnel", new Vector2(100f, -10.2f))
        };

        [MenuItem("UnderTheRain/Art/Render Prologue 2.5D Previews (1080p)")]
        [MenuItem("UnderTheRain/Art/Render Prologue Previews")]
        public static void RenderProloguePreviews()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("[UnderTheRain] Exit Play Mode before rendering previews.");
                return;
            }

            var scene = EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
            Camera cam = null;
            foreach (var root in scene.GetRootGameObjects())
            {
                cam = root.GetComponentInChildren<Camera>(true);
                if (cam != null) break;
            }
            if (cam == null)
            {
                Debug.LogError("[UnderTheRain] No camera in the Prologue scene.");
                return;
            }

            // Preserve the camera's configured Z distance (e.g. -26.46 for 24 deg 2.5D perspective, or -10 for legacy 2D)
            float camZ = cam.orthographic
                ? -10f
                : -RoomCamera2D.ComputeCameraDistanceForHeight(cam.fieldOfView, PrologueRuinsSetup.PlayPlaneVisibleHeight);

            Directory.CreateDirectory(OutputDir);
            var target = new RenderTexture(Width, Height, 24, RenderTextureFormat.DefaultHDR);
            var srgbTarget = new RenderTexture(Width, Height, 0, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            var readback = new Texture2D(Width, Height, TextureFormat.RGB24, false);
            cam.targetTexture = target;

            foreach (var (file, roomName, center) in Shots)
            {
                foreach (var root in scene.GetRootGameObjects())
                {
                    if (root.GetComponent<RoomBounds>() != null) root.SetActive(root.name == roomName);
                }

                cam.transform.position = new Vector3(center.x, center.y, camZ);
                foreach (var root in scene.GetRootGameObjects())
                {
                    foreach (var layer in root.GetComponentsInChildren<ParallaxLayer>(false))
                    {
                        layer.ApplyFor(cam.transform.position);
                    }
                }
                cam.Render();

                Graphics.Blit(target, srgbTarget);
                RenderTexture.active = srgbTarget;
                readback.ReadPixels(new Rect(0, 0, Width, Height), 0, 0);
                readback.Apply();
                RenderTexture.active = null;
                File.WriteAllBytes($"{OutputDir}/{file}.png", readback.EncodeToPNG());
            }

            cam.targetTexture = null;
            Object.DestroyImmediate(target);
            Object.DestroyImmediate(srgbTarget);
            Object.DestroyImmediate(readback);
            Debug.Log($"[UnderTheRain] Rendered {Shots.Length} 1080p 2.5D previews to {OutputDir}");

            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }
    }
}
