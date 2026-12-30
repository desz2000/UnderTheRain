using NUnit.Framework;
using UnityEngine;
using UnderTheRain.World;

namespace UnderTheRain.Tests.EditMode
{
    public class RoomCamera2DTests
    {
        [Test]
        public void ClampCameraPosition_ClampsInsideLargerRoom()
        {
            var bounds = new Bounds(Vector3.zero, new Vector3(40f, 20f, 0f));
            Vector2 clamped = RoomCamera2D.ClampCameraPosition(new Vector2(30f, -15f), bounds, 9.6f, 5.4f);

            Assert.AreEqual(10.4f, clamped.x, 0.001f);
            Assert.AreEqual(-4.6f, clamped.y, 0.001f);
        }

        [Test]
        public void ClampCameraPosition_CentersAxis_WhenRoomSmallerThanViewport()
        {
            var bounds = new Bounds(new Vector3(5f, 2f, 0f), new Vector3(10f, 6f, 0f));
            Vector2 clamped = RoomCamera2D.ClampCameraPosition(new Vector2(100f, 100f), bounds, 9.6f, 5.4f);

            Assert.AreEqual(5f, clamped.x, 0.001f);
            Assert.AreEqual(2f, clamped.y, 0.001f);
        }

        [Test]
        public void ComputePerspectiveHalfExtents_24DegFovAt26_46Units_Frames20x11_25OnPlayPlane()
        {
            // art-bible.md §4: 20 x 11.25 visible area on Z = 0 play plane (640x360 @ 32 PPU)
            float distance = RoomCamera2D.ComputeCameraDistanceForHeight(24f, 11.25f);
            RoomCamera2D.ComputePerspectiveHalfExtents(24f, 16f / 9f, distance, out float halfW, out float halfH);

            Assert.AreEqual(5.625f, halfH, 0.001f, "Half-height at Z=0 must be 5.625 (11.25 total).");
            Assert.AreEqual(10.0f, halfW, 0.001f, "Half-width at 16:9 on Z=0 must be 10.0 (20.0 total).");
        }

        [Test]
        public void GetPlayPlaneHalfExtents_SupportsBothOrthographicAndPerspectiveCameras()
        {
            var go = new GameObject("Cam25DTest");
            try
            {
                var cam = go.AddComponent<Camera>();
                cam.aspect = 16f / 9f;

                cam.orthographic = true;
                cam.orthographicSize = 5.4f;
                RoomCamera2D.GetPlayPlaneHalfExtents(cam, -10f, out float orthoW, out float orthoH);
                Assert.AreEqual(5.4f, orthoH, 0.001f);
                Assert.AreEqual(9.6f, orthoW, 0.001f);

                cam.orthographic = false;
                cam.fieldOfView = 24f;
                float dist = RoomCamera2D.ComputeCameraDistanceForHeight(24f, 11.25f);
                RoomCamera2D.GetPlayPlaneHalfExtents(cam, -dist, out float perspW, out float perspH);
                Assert.AreEqual(5.625f, perspH, 0.001f);
                Assert.AreEqual(10.0f, perspW, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }
    }
}
