using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnderTheRain.Visuals;

namespace UnderTheRain.Editor
{
    /// <summary>
    /// Builds modular 3D pixel-textured environments across 6 depth planes (Z = +26 down to Z = -3.8),
    /// dynamic 3D lighting (key shadow-casting lights, fill lights, cool/warm contrast lights),
    /// volumetric light shafts, suspended dust/spark particle systems, and saves each room's complete
    /// visual composition into its own prefab (<c>Assets/_Project/Prefabs/Art/Prologue/Art_&lt;roomId&gt;.prefab</c>)
    /// as mandated by docs/planning/art/art-bible.md §6–§10.
    /// </summary>
    public static class Prologue25DRoomArchitect
    {
        public const string ArtPrefabDir = "Assets/_Project/Prefabs/Art/Prologue";
        private const float TileWorldUnits = 2f; // 128px @ 64 PPU = 2.0 world units per UV repeat (AA 1280x720 play-plane density)

        public struct SolidSpec
        {
            public string Name;
            public Rect LocalRect;
            public bool IsLab;
            public SolidRole Role;
        }

        public enum SolidRole
        {
            Mass,
            PlatformFloor,
            StructureLedge,
            OneWayCatwalk,
            MetalShutter,
            HeroWagon,
            CrateBlock
        }

        private static int s_meshCounter;
        private static Material s_particleMat;

        public static void ResetMeshCache()
        {
            Directory.CreateDirectory(Prologue25DTextureAtelier.MeshDir);
            Directory.CreateDirectory(ArtPrefabDir);
            s_meshCounter = 0;
        }

        /// <summary>
        /// Saves the built room visual root as <c>Art_&lt;roomId&gt;.prefab</c> and instantiates it into the scene room
        /// so regenerating or tweaking logic never destroys art assets (art-bible §10).
        /// </summary>
        public static GameObject SaveAndInstantiateRoomArtPrefab(string roomId, GameObject artBuilderRoot, Transform roomParent, Vector2 roomOrigin)
        {
            string prefabPath = $"{ArtPrefabDir}/Art_{roomId}.prefab";
            artBuilderRoot.transform.position = Vector3.zero;
            var prefabAsset = PrefabUtility.SaveAsPrefabAsset(artBuilderRoot, prefabPath);
            Object.DestroyImmediate(artBuilderRoot);

            var instance = (GameObject)PrefabUtility.InstantiatePrefab(prefabAsset, roomParent);
            instance.name = $"Art_{roomId}";
            instance.transform.position = new Vector3(roomOrigin.x, roomOrigin.y, 0f);
            return instance;
        }

        // ───────────────────────────── WORLD-UV 3D BOX & QUAD GEOMETRY (64 TEXELS/UNIT) ─────────────────────────────

        /// <summary>
        /// Creates a 3D box mesh with world-scale UVs (1 UV repeat = 2x2 units = 128x128 texels @ 64 PPU)
        /// so pixel size is strictly uniform across every surface regardless of block dimensions!
        /// </summary>
        public static GameObject CreateWorldUvBox(
            string name,
            Transform parent,
            Vector3 localCenter,
            Vector3 size,
            Material material,
            bool castShadows = true,
            float bevelInsetTop = 0f)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localCenter;

            var mf = go.AddComponent<MeshFilter>();
            mf.sharedMesh = BuildBoxMeshAsset($"{name}_{s_meshCounter++}", size, localCenter, bevelInsetTop);

            var mr = go.AddComponent<MeshRenderer>();
            mr.sharedMaterial = material;
            mr.shadowCastingMode = castShadows ? ShadowCastingMode.On : ShadowCastingMode.Off;
            mr.receiveShadows = true;
            return go;
        }

        private static Mesh BuildBoxMeshAsset(string key, Vector3 size, Vector3 uvAnchor, float topBevel)
        {
            float hx = size.x * 0.5f;
            float hy = size.y * 0.5f;
            float hz = size.z * 0.5f;
            float bx = Mathf.Max(0.05f, hx - topBevel);

            Vector3 p0 = new Vector3(-hx, -hy, -hz);
            Vector3 p1 = new Vector3( hx, -hy, -hz);
            Vector3 p2 = new Vector3( bx,  hy, -hz);
            Vector3 p3 = new Vector3(-bx,  hy, -hz);

            Vector3 p4 = new Vector3(-hx, -hy,  hz);
            Vector3 p5 = new Vector3( hx, -hy,  hz);
            Vector3 p6 = new Vector3( bx,  hy,  hz);
            Vector3 p7 = new Vector3(-bx,  hy,  hz);

            var verts = new List<Vector3>(24);
            var norms = new List<Vector3>(24);
            var uvs = new List<Vector2>(24);
            var tris = new List<int>(36);

            // Front (-Z facing camera!)
            AddQuad(verts, norms, uvs, tris, p0, p1, p2, p3, Vector3.back, uvAnchor, PlanarAxis.XY);
            // Back (+Z)
            AddQuad(verts, norms, uvs, tris, p5, p4, p7, p6, Vector3.forward, uvAnchor, PlanarAxis.XY);
            // Top (+Y)
            AddQuad(verts, norms, uvs, tris, p3, p2, p6, p7, Vector3.up, uvAnchor, PlanarAxis.XZ);
            // Bottom (-Y)
            AddQuad(verts, norms, uvs, tris, p4, p5, p1, p0, Vector3.down, uvAnchor, PlanarAxis.XZ);
            // Left (-X)
            AddQuad(verts, norms, uvs, tris, p4, p0, p3, p7, Vector3.left, uvAnchor, PlanarAxis.ZY);
            // Right (+X)
            AddQuad(verts, norms, uvs, tris, p1, p5, p6, p2, Vector3.right, uvAnchor, PlanarAxis.ZY);

            var mesh = new Mesh { name = $"Mesh_{key}" };
            mesh.SetVertices(verts);
            mesh.SetNormals(norms);
            mesh.SetUVs(0, uvs);
            mesh.SetTriangles(tris, 0);
            mesh.RecalculateTangents();
            mesh.RecalculateBounds();

            string assetPath = $"{Prologue25DTextureAtelier.MeshDir}/Mesh_{Sanitize(key)}.asset";
            var existing = AssetDatabase.LoadAssetAtPath<Mesh>(assetPath);
            if (existing != null)
            {
                EditorUtility.CopySerialized(mesh, existing);
                Object.DestroyImmediate(mesh);
                return existing;
            }
            AssetDatabase.CreateAsset(mesh, assetPath);
            return mesh;
        }

        private enum PlanarAxis { XY, XZ, ZY }

        private static void AddQuad(
            List<Vector3> verts,
            List<Vector3> norms,
            List<Vector2> uvs,
            List<int> tris,
            Vector3 a,
            Vector3 b,
            Vector3 c,
            Vector3 d,
            Vector3 normal,
            Vector3 anchor,
            PlanarAxis axis)
        {
            int start = verts.Count;
            verts.Add(a); verts.Add(b); verts.Add(c); verts.Add(d);
            norms.Add(normal); norms.Add(normal); norms.Add(normal); norms.Add(normal);
            uvs.Add(ProjectUv(a + anchor, axis));
            uvs.Add(ProjectUv(b + anchor, axis));
            uvs.Add(ProjectUv(c + anchor, axis));
            uvs.Add(ProjectUv(d + anchor, anchor == Vector3.zero ? axis : axis));
            tris.Add(start + 0); tris.Add(start + 2); tris.Add(start + 1);
            tris.Add(start + 0); tris.Add(start + 3); tris.Add(start + 2);
        }

        private static Vector2 ProjectUv(Vector3 p, PlanarAxis axis)
        {
            return axis switch
            {
                PlanarAxis.XZ => new Vector2(p.x / TileWorldUnits, p.z / TileWorldUnits),
                PlanarAxis.ZY => new Vector2(p.z / TileWorldUnits, p.y / TileWorldUnits),
                _ => new Vector2(p.x / TileWorldUnits, p.y / TileWorldUnits)
            };
        }

        // ───────────────────────────── SOLID DRESSING (BREAKING THE COLLISION GRID) ─────────────────────────────

        public static void DressPlayPlaneSolids(Transform artRoot, List<SolidSpec> solids, Prologue25DTextureAtelier.PrologueKitAssets kit)
        {
            var group = new GameObject("Layer5_PlayPlane3D").transform;
            group.SetParent(artRoot, false);

            foreach (var s in solids)
            {
                Rect r = s.LocalRect;
                Vector3 center = new Vector3(r.center.x, r.center.y, 0.08f);

                switch (s.Role)
                {
                    case SolidRole.HeroWagon:
                    {
                        // Derailed Line 7 metro railcar hero prop + subtle 3D roof slab + warm interior point light!
                        CreateLitSpriteProp("Hero_DerailedMetroWagon", group, new Vector3(r.center.x, r.center.y, -0.05f),
                            kit.HeroDerailWagon, kit.LitPropSpriteMat, castShadow: true);
                        CreateWorldUvBox("Wagon_3DHull", group, new Vector3(r.center.x, r.center.y - 0.1f, 0.68f),
                            new Vector3(r.width * 0.96f, r.height * 0.90f, 1.35f), kit.DomusRivetedPanelMat, castShadows: true);
                        // Lit interior glow bleeding through broken passenger windows (art-bible §10.1)
                        CreatePracticalPointLight("Wagon_InteriorEmergencyLight", group,
                            new Vector3(r.center.x - 0.5f, r.center.y + 0.35f, -0.35f),
                            new Color(0.96f, 0.64f, 0.26f), intensity: 2.8f, range: 7.8f,
                            castShadows: false, LightFlickerStyle.FailingFluorescent);
                        break;
                    }

                    case SolidRole.OneWayCatwalk:
                    {
                        CreateWorldUvBox($"{s.Name}_Catwalk3D", group, new Vector3(r.center.x, r.yMax - 0.15f, 0.05f),
                            new Vector3(r.width + 0.10f, 0.30f, 1.38f), kit.SteelCatwalkMat, castShadows: true);
                        // Anchor brackets underneath catwalk ends so thin platforms feel structurally grounded
                        if (r.width >= 3.2f)
                        {
                            CreateWorldUvBox($"{s.Name}_BracketL", group, new Vector3(r.xMin + 0.22f, r.yMax - 0.42f, 0.48f),
                                new Vector3(0.24f, 0.36f, 0.55f), kit.DomusRivetedPanelMat, castShadows: false);
                            CreateWorldUvBox($"{s.Name}_BracketR", group, new Vector3(r.xMax - 0.22f, r.yMax - 0.42f, 0.48f),
                                new Vector3(0.24f, 0.36f, 0.55f), kit.DomusRivetedPanelMat, castShadows: false);
                        }
                        break;
                    }

                    case SolidRole.MetalShutter:
                    {
                        CreateWorldUvBox($"{s.Name}_Shutter3D", group, new Vector3(r.center.x, r.center.y, 0.0f),
                            new Vector3(r.width, r.height, 1.15f), kit.RustShutterMat, castShadows: true);
                        break;
                    }

                    case SolidRole.CrateBlock:
                    {
                        CreateWorldUvBox($"{s.Name}_Crate3D", group, new Vector3(r.center.x, r.center.y, 0.1f),
                            new Vector3(r.width, r.height, 1.5f), kit.DomusRivetedPanelMat, castShadows: true, bevelInsetTop: 0.05f);
                        break;
                    }

                    case SolidRole.StructureLedge:
                    {
                        Material bodyMat = s.IsLab ? kit.DomusRivetedPanelMat : kit.CrackedConcreteStructureMat;
                        Material capMat = s.IsLab ? kit.DomusFloorGrateMat : kit.MetroPlatformCapMat;
                        CreateWorldUvBox($"{s.Name}_Ledge3D", group, center,
                            new Vector3(r.width, r.height, 1.85f), bodyMat, castShadows: true);
                        // Overhanging platform lip to break rectangular silhouette
                        if (r.width >= 1.8f && r.height <= 3.2f)
                        {
                            CreateWorldUvBox($"{s.Name}_Cap3D", group,
                                new Vector3(r.center.x, r.yMax - 0.14f, 0.02f),
                                new Vector3(r.width + 0.14f, 0.28f, 2.05f), capMat, castShadows: true);
                        }
                        break;
                    }

                    default:
                    {
                        // Deep structural mass (floors, outer walls, ceilings, pits)
                        Material massMat = s.IsLab ? kit.DomusRivetedPanelMat : kit.DarkMassConcreteMat;
                        CreateWorldUvBox($"{s.Name}_Mass3D", group, new Vector3(r.center.x, r.center.y, 0.35f),
                            new Vector3(r.width, r.height, 2.7f), massMat, castShadows: true);

                        // Walkable floor cap (tactile Line 7 strip in metro, steel grating in Domus Lab) + wet puddles + rubble edge breakers
                        bool isWalkableTop = r.width >= 2.5f && r.yMax <= 9.5f && !s.Name.Contains("Ceiling") && !s.Name.Contains("Wall");
                        if (isWalkableTop)
                        {
                            Material topMat = s.IsLab ? kit.DomusFloorGrateMat : kit.MetroPlatformCapMat;
                            CreateWorldUvBox($"{s.Name}_TopLip3D", group,
                                new Vector3(r.center.x, r.yMax - 0.18f, 0.12f),
                                new Vector3(r.width + 0.10f, 0.36f, 2.35f), topMat, castShadows: true);

                            // High-smoothness wet puddle film catching real-time specular sheen from overhead lamps & robot cores!
                            if (kit.WetReflectiveFloorMat != null && r.width >= 7f)
                            {
                                float puddleW = Mathf.Min(r.width * 0.42f, 7.5f);
                                CreateWorldUvBox($"{s.Name}_WetPuddleSheen", group,
                                    new Vector3(r.center.x + (s.IsLab ? -0.8f : 0.9f), r.yMax + 0.008f, -0.05f),
                                    new Vector3(puddleW, 0.018f, 1.35f), kit.WetReflectiveFloorMat, castShadows: false);
                            }

                            // Organic silhouette-breaking rubble piles & rebar chunks along floors (art-bible §7: "Quebrar a grade")
                            if (!s.IsLab && r.width >= 8f)
                            {
                                CreateLitSpriteProp($"{s.Name}_RubbleL", group,
                                    new Vector3(r.xMin + 1.8f, r.yMax + 0.42f, -0.35f), kit.PropRubblePileB, kit.LitPropSpriteMat, false);
                                CreateLitSpriteProp($"{s.Name}_RubbleR", group,
                                    new Vector3(r.xMax - 2.2f, r.yMax + 0.42f, 0.45f), kit.PropRubblePileA, kit.LitPropSpriteMat, false);
                            }
                        }
                        break;
                    }
                }
            }
        }

        // ───────────────────────────── 6-LAYER 3D ARCHITECTURAL BACKDROP & FOREGROUND ─────────────────────────────

        /// <summary>
        /// Populates all 6 depth planes required by art-bible §7:
        /// Layer 1 (Z +22..+28): Deep receding subway tunnel / Domus megastructure Shaft with distant signal lights.
        /// Layer 2 (Z +8..+15): Opposite platform, concrete support columns, overhead pipes & girders.
        /// Layer 3 (Z +4..+12): Drifting atmospheric dust/mist particle volume.
        /// Layer 4 (Z +1.6..+3.2): Near tiled Line 7 wall / riveted Domus bulkhead receiving real-time shadows + decals.
        /// Layer 5 (Z 0): Play plane (dressed solids + hero props).
        /// Layer 6 (Z -1.8..-4.2): Foreground silhouette steel I-beams, swaying cables, and bokeh-blurred beams.
        /// </summary>
        public static void BuildMultiDepthBackdrop(
            Transform artRoot,
            Rect localRoomBounds,
            bool isLab,
            Prologue25DTextureAtelier.PrologueKitAssets kit)
        {
            float padX = 16f;
            float padY = 10f;
            float minX = localRoomBounds.xMin - padX;
            float maxX = localRoomBounds.xMax + padX;
            float minY = localRoomBounds.yMin - padY;
            float maxY = localRoomBounds.yMax + padY;
            float spanW = maxX - minX;
            float spanH = maxY - minY;
            float cx = localRoomBounds.center.x;
            float cy = localRoomBounds.center.y;

            // ── LAYER 1: Far Distant Tunnel / Megastructure (Z = +22..+26) ──
            var layer1 = new GameObject("Layer1_FarTunnel_Z24").transform;
            layer1.SetParent(artRoot, false);

            CreateWorldUvBox("FarTunnelBackWall", layer1, new Vector3(cx, cy, 25f),
                new Vector3(spanW + 24f, spanH + 16f, 1f), kit.DarkMassConcreteMat, castShadows: false);

            // Distant tunnel arch ribs & tiny receding tunnel signal lights in the dark (art-bible §10.1)
            for (float x = localRoomBounds.xMin - 6f; x <= localRoomBounds.xMax + 6f; x += 12f)
            {
                CreateWorldUvBox($"FarArchRib_{x:0}", layer1, new Vector3(x, cy, 21.5f),
                    new Vector3(1.4f, spanH + 8f, 2.5f), kit.DarkMassConcreteMat, castShadows: false);

                Material distantLedMat = isLab ? kit.CyanEmissiveMat : ((Mathf.Abs(Mathf.RoundToInt(x)) % 24 == 0) ? kit.RedAlertEmissiveMat : kit.AmberEmissiveMat);
                CreateWorldUvBox($"DistantSignalLight_{x:0}", layer1, new Vector3(x + 4.5f, localRoomBounds.yMin + 5.5f, 22.8f),
                    new Vector3(0.32f, 0.32f, 0.32f), distantLedMat, castShadows: false);
            }

            // ── LAYER 2: Mid-Background Columns, Opposite Platform & Overhead Ducts (Z = +7..+14) ──
            var layer2 = new GameObject("Layer2_MidStructure_Z10").transform;
            layer2.SetParent(artRoot, false);

            // Opposite metro platform / subterranean gallery ledge at Z = +11
            CreateWorldUvBox("MidOppositeGallery", layer2, new Vector3(cx, localRoomBounds.yMin + 2.8f, 11.5f),
                new Vector3(spanW + 12f, 2.2f, 3.5f), isLab ? kit.DomusRivetedPanelMat : kit.MetroPlatformCapMat, castShadows: false);

            // Overhead steel conduit duct run + secondary lower cable tray at Z = +8.5..+9.8
            CreateWorldUvBox("MidOverheadDuct", layer2, new Vector3(cx, localRoomBounds.yMax - 2.4f, 8.5f),
                new Vector3(spanW + 10f, 1.1f, 1.6f), kit.DomusRivetedPanelMat, castShadows: false);
            CreateWorldUvBox("MidSecondaryPipeRun", layer2, new Vector3(cx, localRoomBounds.yMax - 4.1f, 9.8f),
                new Vector3(spanW + 10f, 0.42f, 0.52f), kit.SteelCatwalkMat, castShadows: false);

            for (float x = localRoomBounds.xMin + 3f; x <= localRoomBounds.xMax - 2f; x += 9.5f)
            {
                CreateWorldUvBox($"MidSupportPillar_{x:0}", layer2, new Vector3(x, cy, 9.2f),
                    new Vector3(1.5f, spanH, 1.6f), isLab ? kit.DomusRivetedPanelMat : kit.CrackedConcreteStructureMat, castShadows: true);
            }

            // ── LAYER 4: Near Wall with recesses & Tunnel Openings (Z = +2.2..+3.0) ──
            var layer4 = new GameObject("Layer4_NearWall_Z2_4").transform;
            layer4.SetParent(artRoot, false);

            // Alternate solid near-wall bays with deep open bays revealing the receding dark tunnel at Z=+11..+25!
            Material nearMat = isLab ? kit.DomusRivetedPanelMat : kit.MetroTileWallMat;
            int bayIdx = 0;
            for (float x = localRoomBounds.xMin - 4f; x < localRoomBounds.xMax + 4f; x += 14f, bayIdx++)
            {
                bool openTunnelArch = (bayIdx % 2 == 1);
                if (!openTunnelArch)
                {
                    CreateWorldUvBox($"NearWallBay_{bayIdx}", layer4, new Vector3(x + 4.8f, cy, 2.4f),
                        new Vector3(9.6f, spanH, 0.8f), nearMat, castShadows: false);

                    // Populate near wall bay with dense AA props (posters, network map, clock, benches, vending machines, cryo tanks)
                    float wallFaceZ = 1.92f;
                    float py = Mathf.Clamp(0f, localRoomBounds.yMin + 3f, localRoomBounds.yMax - 4f);
                    if (!isLab)
                    {
                        CreateLitSpriteProp($"PosterA_{bayIdx}", layer4, new Vector3(x + 2.1f, py + 2.4f, wallFaceZ),
                            kit.PropTornPosterA, kit.LitPropSpriteMat, false);
                        CreateLitSpriteProp($"PosterB_{bayIdx}", layer4, new Vector3(x + 3.2f, py + 2.2f, wallFaceZ),
                            kit.PropTornPosterB, kit.LitPropSpriteMat, false);
                        if (bayIdx % 4 == 0)
                        {
                            CreateLitSpriteProp($"NetworkMap_{bayIdx}", layer4, new Vector3(x + 6.4f, py + 2.5f, wallFaceZ),
                                kit.PropNetworkMap, kit.LitPropSpriteMat, false);
                            CreateLitSpriteProp($"MetroBench_{bayIdx}", layer4, new Vector3(x + 5.6f, py + 0.44f, 1.45f),
                                kit.PropMetroBench, kit.LitPropSpriteMat, true);
                        }
                        else
                        {
                            CreateLitSpriteProp($"StoppedClock_{bayIdx}", layer4, new Vector3(x + 6.8f, py + 4.2f, wallFaceZ),
                                kit.PropStationClock, kit.LitPropSpriteMat, false);
                            if (kit.PropVendingMachine != null)
                            {
                                CreateLitSpriteProp($"VendingMachine_{bayIdx}", layer4, new Vector3(x + 7.2f, py + 1.06f, 1.55f),
                                    kit.PropVendingMachine, kit.LitPropSpriteMat, true);
                            }
                        }
                    }
                    else
                    {
                        CreateLitSpriteProp($"ServerRack_{bayIdx}", layer4, new Vector3(x + 2.8f, py + 1.25f, 1.65f),
                            kit.PropServerRack, kit.LitPropSpriteMat, true);
                        CreateLitSpriteProp($"CryoTank_{bayIdx}", layer4, new Vector3(x + 6.8f, py + 1.38f, 1.65f),
                            kit.PropCryoTank, kit.LitPropSpriteMat, true);
                        // Domus dado cyan fiber-optic conduit strip across lab bulkhead bays
                        CreateWorldUvBox($"LabCyanConduit_{bayIdx}", layer4, new Vector3(x + 4.8f, py + 3.3f, 1.96f),
                            new Vector3(8.8f, 0.09f, 0.10f), kit.CyanEmissiveMat, castShadows: false);
                    }
                }
                else
                {
                    // Upper lintel beam over the open tunnel bay so the arch frames the deep background
                    CreateWorldUvBox($"NearArchHeader_{bayIdx}", layer4, new Vector3(x + 2.2f, localRoomBounds.yMax - 1.5f, 2.3f),
                        new Vector3(4.8f, 4.2f, 1.0f), nearMat, castShadows: true);
                }
            }

            // ── LAYER 3: Atmospheric Dust Motes & Mist Particle System ──
            CreateAtmosphericDustParticles("Layer3_AtmosphericDust", artRoot, localRoomBounds, isLab, kit.SoftParticleDisc);

            // ── LAYER 6: Foreground Silhouettes & Swaying Cables (Z = -2.0..-4.6) ──
            var layer6 = new GameObject("Layer6_ForegroundSilhouettes_ZNeg3").transform;
            layer6.SetParent(artRoot, false);

            int fgIdx = 0;
            for (float x = localRoomBounds.xMin + 5.5f; x < localRoomBounds.xMax - 5f; x += 14.5f, fgIdx++)
            {
                // Swaying foreground cables hanging from ceiling (animated!)
                var cable = CreateLitSpriteProp($"FgSwayingCable_{fgIdx}", layer6,
                    new Vector3(x, localRoomBounds.yMax - 0.8f, -2.2f),
                    kit.PropHangingCable, kit.LitPropSpriteMat, castShadow: false);
                cable.AddComponent<AmbientPropMotion>().Configure(AmbientMotionKind.PendulumSway, 3.2f + (fgIdx % 3), 0.9f + (fgIdx % 2) * 0.35f);

                // Every ~29 units, a dramatic dark foreground girder column at Z = -4.4 (softly blurred by Bokeh DoF!)
                if (fgIdx % 2 == 1)
                {
                    CreateWorldUvBox($"FgBlurGirder_{fgIdx}", layer6,
                        new Vector3(x + 4.8f, localRoomBounds.yMax - 2.2f, -4.4f),
                        new Vector3(0.65f, 4.6f, 0.45f), kit.ForegroundSilhouetteMat, castShadows: false);
                }
            }
        }

        // ───────────────────────────── PRACTICAL 3D LIGHTS, VOLUMETRICS & SPARKS ─────────────────────────────

        public static GameObject CreatePracticalSpotFixture(
            string name,
            Transform parent,
            Vector3 localPos,
            Color lightColor,
            float intensity,
            float range,
            float spotAngle,
            bool castKeyShadows,
            LightFlickerStyle flickerStyle,
            Material fixtureEmissiveMat,
            Material volumetricMat,
            float beamHeight = 7.5f,
            float beamWidth = 4.5f,
            bool addSparks = false,
            Sprite sparkSprite = null)
        {
            var root = new GameObject(name);
            root.transform.SetParent(parent, false);
            root.transform.localPosition = localPos;

            // Physical lamp housing + HDR glowing tube so EVERY light has a visible source (art-bible §3.1)
            var housing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            housing.name = "FixtureHousing";
            Object.DestroyImmediate(housing.GetComponent<Collider>());
            housing.transform.SetParent(root.transform, false);
            housing.transform.localPosition = new Vector3(0f, 0.14f, 0f);
            housing.transform.localScale = new Vector3(1.35f, 0.16f, 0.42f);

            var tube = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tube.name = "EmissiveTube";
            Object.DestroyImmediate(tube.GetComponent<Collider>());
            tube.transform.SetParent(root.transform, false);
            tube.transform.localPosition = Vector3.zero;
            tube.transform.localScale = new Vector3(1.15f, 0.10f, 0.24f);
            var tubeRenderer = tube.GetComponent<MeshRenderer>();
            tubeRenderer.sharedMaterial = fixtureEmissiveMat;
            tubeRenderer.shadowCastingMode = ShadowCastingMode.Off;

            // Real-time 3D URP Spot Light angled slightly into Z=0 play plane from Z=-1.1
            var lightGo = new GameObject("SpotLight3D");
            lightGo.transform.SetParent(root.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, -0.12f, -0.95f);
            lightGo.transform.localRotation = Quaternion.Euler(78f, 0f, 0f);
            var light = lightGo.AddComponent<Light>();
            light.type = LightType.Spot;
            light.color = lightColor;
            light.intensity = intensity;
            light.range = range;
            light.spotAngle = spotAngle;
            light.innerSpotAngle = spotAngle * 0.55f;
            light.shadows = castKeyShadows ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength = 0.82f;
            light.shadowBias = 0.04f;

            // Soft point fill halo right under fixture so ceiling & walls catch bounce light
            var bounceGo = new GameObject("BounceFillPoint3D");
            bounceGo.transform.SetParent(root.transform, false);
            bounceGo.transform.localPosition = new Vector3(0f, -0.45f, -0.6f);
            var bounce = bounceGo.AddComponent<Light>();
            bounce.type = LightType.Point;
            bounce.color = lightColor;
            bounce.intensity = intensity * 0.32f;
            bounce.range = range * 0.55f;
            bounce.shadows = LightShadows.None;

            // Volumetric light cone quad with dust shimmer
            if (volumetricMat != null && beamHeight > 0.5f)
            {
                var cone = GameObject.CreatePrimitive(PrimitiveType.Quad);
                cone.name = "VolumetricBeam";
                Object.DestroyImmediate(cone.GetComponent<Collider>());
                cone.transform.SetParent(root.transform, false);
                cone.transform.localPosition = new Vector3(0f, -beamHeight * 0.5f, 0.25f);
                cone.transform.localScale = new Vector3(beamWidth, beamHeight, 1f);
                var coneMr = cone.GetComponent<MeshRenderer>();
                coneMr.sharedMaterial = volumetricMat;
                coneMr.shadowCastingMode = ShadowCastingMode.Off;
                coneMr.receiveShadows = false;
            }

            ParticleSystem sparks = null;
            if (addSparks)
            {
                sparks = CreateElectricSparkParticles("LampSparks", root.transform, Vector3.down * 0.15f, lightColor, sparkSprite);
            }

            var flicker = root.AddComponent<FlickeringLight3D>();
            flicker.Configure(light, tubeRenderer, flickerStyle, intensity,
                flickerStyle == LightFlickerStyle.GentleBreath ? 0.14f : 0.35f,
                flickerStyle == LightFlickerStyle.GentleBreath ? 1.8f : 3.2f,
                lightColor, sparks);

            return root;
        }

        public static Light CreatePracticalPointLight(
            string name,
            Transform parent,
            Vector3 localPos,
            Color color,
            float intensity,
            float range,
            bool castShadows,
            LightFlickerStyle flickerStyle,
            Material bulbEmissiveMat = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            Renderer bulbRenderer = null;
            if (bulbEmissiveMat != null)
            {
                var bulb = GameObject.CreatePrimitive(PrimitiveType.Cube);
                bulb.name = "BeaconBulb";
                Object.DestroyImmediate(bulb.GetComponent<Collider>());
                bulb.transform.SetParent(go.transform, false);
                bulb.transform.localPosition = new Vector3(0f, 0f, 0.55f);
                bulb.transform.localScale = new Vector3(0.28f, 0.22f, 0.18f);
                bulbRenderer = bulb.GetComponent<MeshRenderer>();
                bulbRenderer.sharedMaterial = bulbEmissiveMat;
                bulbRenderer.shadowCastingMode = ShadowCastingMode.Off;
            }

            var light = go.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = color;
            light.intensity = intensity;
            light.range = range;
            light.shadows = castShadows ? LightShadows.Soft : LightShadows.None;
            light.shadowStrength = 0.78f;

            var flicker = go.AddComponent<FlickeringLight3D>();
            flicker.Configure(light, bulbRenderer, flickerStyle, intensity, 0.22f, 2.3f, color);
            return light;
        }

        public static GameObject CreateLitSpriteProp(
            string name,
            Transform parent,
            Vector3 localPos,
            Sprite sprite,
            Material litSpriteMat,
            bool castShadow,
            int sortingOrder = 0)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.sharedMaterial = litSpriteMat;
            sr.sortingOrder = sortingOrder;
            sr.shadowCastingMode = castShadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            sr.receiveShadows = true;
            return go;
        }

        // ───────────────────────────── ATMOSPHERIC PARTICLES (URP-SAFE SPRITE MATERIAL) ─────────────────────────────

        public static Material EnsureParticleMaterial(Sprite softDisc)
        {
            if (s_particleMat != null) return s_particleMat;
            string path = $"{Prologue25DTextureAtelier.MatDir}/Mat_AtmosphericParticle25D.mat";
            var shader = Shader.Find("Sprites/Default");
            s_particleMat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (s_particleMat == null)
            {
                s_particleMat = new Material(shader);
                AssetDatabase.CreateAsset(s_particleMat, path);
            }
            if (softDisc != null && softDisc.texture != null)
            {
                s_particleMat.mainTexture = softDisc.texture;
            }
            EditorUtility.SetDirty(s_particleMat);
            return s_particleMat;
        }

        public static ParticleSystem CreateAtmosphericDustParticles(string name, Transform parent, Rect localBounds, bool isLab, Sprite softDisc)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = new Vector3(localBounds.center.x, localBounds.center.y, 1.2f);

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 11f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(0.06f, 0.22f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.05f, 0.13f);
            main.maxParticles = 140;
            main.simulationSpace = ParticleSystemSimulationSpace.Local;
            main.startColor = isLab
                ? new Color(0.45f, 0.88f, 0.86f, 0.28f)
                : new Color(0.92f, 0.78f, 0.56f, 0.26f);

            var emission = ps.emission;
            emission.rateOverTime = Mathf.Clamp(localBounds.width * 0.45f, 10f, 26f);

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(localBounds.width, localBounds.height, 8f);

            var vel = ps.velocityOverLifetime;
            vel.enabled = true;
            vel.x = new ParticleSystem.MinMaxCurve(-0.12f, 0.15f);
            vel.y = new ParticleSystem.MinMaxCurve(0.03f, 0.14f);
            vel.z = new ParticleSystem.MinMaxCurve(-0.04f, 0.04f);

            var colLife = ps.colorOverLifetime;
            colLife.enabled = true;
            var grad = new Gradient();
            grad.SetKeys(
                new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[]
                {
                    new GradientAlphaKey(0f, 0f),
                    new GradientAlphaKey(1f, 0.25f),
                    new GradientAlphaKey(1f, 0.75f),
                    new GradientAlphaKey(0f, 1f)
                });
            colLife.color = new ParticleSystem.MinMaxGradient(grad);

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = EnsureParticleMaterial(softDisc);
            psr.shadowCastingMode = ShadowCastingMode.Off;
            psr.receiveShadows = false;
            return ps;
        }

        public static ParticleSystem CreateElectricSparkParticles(string name, Transform parent, Vector3 localPos, Color sparkColor, Sprite softDisc)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.localPosition = localPos;

            var ps = go.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.loop = true;
            main.startLifetime = new ParticleSystem.MinMaxCurve(0.22f, 0.55f);
            main.startSpeed = new ParticleSystem.MinMaxCurve(1.4f, 3.8f);
            main.startSize = new ParticleSystem.MinMaxCurve(0.04f, 0.09f);
            main.gravityModifier = 1.6f;
            main.maxParticles = 24;
            main.startColor = Color.Lerp(sparkColor, Color.white, 0.4f);

            var emission = ps.emission;
            emission.rateOverTime = 0.8f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Cone;
            shape.angle = 35f;
            shape.radius = 0.08f;
            go.transform.localRotation = Quaternion.Euler(90f, 0f, 0f);

            var psr = go.GetComponent<ParticleSystemRenderer>();
            psr.sharedMaterial = EnsureParticleMaterial(softDisc);
            psr.shadowCastingMode = ShadowCastingMode.Off;
            return ps;
        }

        private static string Sanitize(string raw)
        {
            char[] arr = raw.ToCharArray();
            for (int i = 0; i < arr.Length; i++)
            {
                char c = arr[i];
                if (!char.IsLetterOrDigit(c) && c != '_') arr[i] = '_';
            }
            return new string(arr);
        }
    }
}
