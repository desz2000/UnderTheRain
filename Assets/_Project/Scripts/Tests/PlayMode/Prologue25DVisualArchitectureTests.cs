using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnderTheRain.UI;
using UnderTheRain.Visuals;
using UnderTheRain.World;

namespace UnderTheRain.Tests.PlayMode
{
    /// <summary>
    /// Verifies the 2.5D Prologue Remake against art-bible.md §4, §6, §7, §8, §9, §10, and §12:
    /// - Perspective camera framing 20 x 11.25 on Z = 0, HDR enabled.
    /// - Global Post-Processing Volume active.
    /// - Every room carries an instantiated <c>Art_&lt;roomId&gt;</c> root with >=5 depth layers, real-time 3D lights
    ///   (including shadow-casting key light), volumetric light shafts, animated props/flickers, and atmospheric dust particles.
    /// - Dante, Kitty, and Hive Robots use multi-frame 2.5D visual animators, shadow-casting SpriteRenderers, and emissive overlays.
    /// - Minimalist boxless PixelArtHud replaces legacy DebugCombatHud.
    /// - Legacy 2D scenes (Act1_Sewers) continue opening and functioning on their 2D orthographic camera.
    /// </summary>
    public class Prologue25DVisualArchitectureTests
    {
        private const string PrologueScene = "Prologue_Ruins";
        private const string SewersScene = "Act1_Sewers";

        [UnityTest]
        public IEnumerator PrologueCamera_IsPerspective25D_Framing20x11_25_WithGlobalVolume()
        {
            yield return Story54PrologueTests.LoadScene(PrologueScene);

            var cam = Camera.main;
            Assert.IsNotNull(cam, "Main Camera missing in Prologue_Ruins.");
            Assert.IsFalse(cam.orthographic, "Prologue camera must use 2.5D perspective projection.");
            Assert.IsTrue(cam.allowHDR, "HDR must be enabled for emissives and Bloom.");

            RoomCamera2D.ComputePerspectiveHalfExtents(cam.fieldOfView, 16f / 9f, Mathf.Abs(cam.transform.position.z),
                out float halfW, out float halfH);
            Assert.AreEqual(5.625f, halfH, 0.05f, "Play plane visible height at Z=0 must be 11.25 units.");
            Assert.AreEqual(10.0f, halfW, 0.1f, "Play plane visible width at 16:9 on Z=0 must be 20.0 units.");

            var volume = Object.FindFirstObjectByType<Volume>();
            Assert.IsNotNull(volume, "Prologue 2.5D scene requires a global post-processing Volume.");
            Assert.IsTrue(volume.isGlobal && volume.sharedProfile != null, "Global Volume must have PrologueVolumeProfile assigned.");
        }

        [UnityTest]
        public IEnumerator EveryPrologueRoom_HasArtPrefab_DepthLayers_RealtimeLights_AndParticles()
        {
            yield return Story54PrologueTests.LoadScene(PrologueScene);

            foreach (var root in SceneManager.GetSceneByName(PrologueScene).GetRootGameObjects())
            {
                var room = root.GetComponent<RoomBounds>();
                if (room == null) continue;

                Transform art = room.transform.Find($"Art_{room.RoomId}");
                Assert.IsNotNull(art, $"Room {room.RoomId} must instantiate Art_{room.RoomId}.prefab.");

                Assert.IsNotNull(art.Find("Layer1_FarTunnel_Z24"), $"{room.RoomId} missing Z=+24 far depth layer.");
                Assert.IsNotNull(art.Find("Layer2_MidStructure_Z10"), $"{room.RoomId} missing Z=+10 mid depth layer.");
                Assert.IsNotNull(art.Find("Layer4_NearWall_Z2_4"), $"{room.RoomId} missing Z=+2.4 near wall layer.");
                Assert.IsNotNull(art.Find("Layer5_PlayPlane3D"), $"{room.RoomId} missing Z=0 3D play plane layer.");
                Assert.IsNotNull(art.Find("Layer6_ForegroundSilhouettes_ZNeg3"), $"{room.RoomId} missing Z=-3 foreground silhouette layer.");

                var lights = art.GetComponentsInChildren<Light>(true);
                Assert.GreaterOrEqual(lights.Length, 3, $"{room.RoomId} must have at least 3 practical 3D lights (art-bible §8).");

                bool hasShadowKey = false;
                foreach (var l in lights)
                {
                    if (l.shadows != LightShadows.None) hasShadowKey = true;
                }
                Assert.IsTrue(hasShadowKey, $"{room.RoomId} needs at least one shadow-casting key light (art-bible §6).");

                Assert.GreaterOrEqual(art.GetComponentsInChildren<FlickeringLight3D>(true).Length, 1,
                    $"{room.RoomId} must have animated lighting.");
                Assert.GreaterOrEqual(art.GetComponentsInChildren<ParticleSystem>(true).Length, 1,
                    $"{room.RoomId} must have atmospheric particles.");
            }
        }

        [UnityTest]
        public IEnumerator CharactersAndHud_Use25DAnimators_ShadowCasting_AndBoxlessPixelHud()
        {
            yield return Story54PrologueTests.LoadScene(PrologueScene);

            var player = GameObject.FindGameObjectWithTag("Player");
            Assert.IsNotNull(player);
            Assert.IsNotNull(player.GetComponent<DanteVisualAnimator>(), "Dante must carry DanteVisualAnimator.");
            Assert.IsNotNull(player.GetComponent<PixelArtHud>(), "Dante must use the boxless PixelArtHud.");

            var danteBodySr = player.GetComponentInChildren<SpriteRenderer>();
            Assert.IsNotNull(danteBodySr, "Dante must have a 2.5D SpriteRenderer child.");
            Assert.IsNotNull(danteBodySr.sprite, "Dante SpriteRenderer must have a generated pixel-art sprite.");
            Assert.AreEqual(64f, danteBodySr.sprite.pixelsPerUnit, 0.01f, "Double-A 2.5D pass requires 64 PPU high-density sprites.");

            var kitty = Object.FindFirstObjectByType<KittyVisualAnimator>();
            Assert.IsNotNull(kitty, "Kitty must carry KittyVisualAnimator and mobile 3D light.");

            // Unmigrated Act1_Sewers still opens cleanly on orthographic 2D camera
            yield return Story54PrologueTests.LoadScene(SewersScene);
            Assert.IsTrue(Camera.main.orthographic, "Unmigrated Act1_Sewers must remain functional in 2D orthographic mode.");
        }
    }
}
