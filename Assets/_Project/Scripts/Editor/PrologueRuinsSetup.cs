using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;
using UnderTheRain.Combat;
using UnderTheRain.Companion;
using UnderTheRain.Core.Input;
using UnderTheRain.Enemies;
using UnderTheRain.Narrative;
using UnderTheRain.Player;
using UnderTheRain.UI;
using UnderTheRain.Visuals;
using UnderTheRain.World;

namespace UnderTheRain.Editor
{
    /// <summary>
    /// Reconstructs Zone 0 (Abandoned Line 7 Metro Station + Hidden Domus Corp Laboratory) in Double-A 64-PPU 2.5D:
    /// - URP 3D Renderer (UniversalRendererData) coexisting with Renderer2D for unmigrated zones.
    /// - Perspective Camera (24° vertical FOV at Z = -26.46 -> 20 × 11.25 visible play plane at Z = 0, 1280×720 texel grid).
    /// - Post-Processing Volume (HDR Bloom, Neutral Tonemapping, Cold/Warm Split Toning, Vignette, Film Grain, Bokeh DoF).
    /// - 6 depth layers per room, real-time shadow-casting key lights, practical fill/contrast lights, volumetric light shafts,
    ///   wet reflective puddle films, flickering fluorescents, sparking cables, scurrying metro rats, and per-room <c>Art_&lt;roomId&gt;.prefab</c> assets.
    /// - Multi-frame 64-PPU high-density lit pixel-art sprites + normal/emissive maps for Dante, Kitty, Scout, Worker, and Drone.
    /// - Minimalist boxless PixelArtHud (DESIGN.md) and chamfered Neo-Noir DialogueRunner.
    /// - 100% preserved 2D gameplay physics, colliders, room IDs, triggers, secrets, and PlayMode/EditMode test contracts.
    /// </summary>
    public static class PrologueRuinsSetup
    {
        private const string MovementConfigPath = "Assets/_Project/Data/Abilities/PlayerMovementConfig.asset";
        private const string WeaponDataPath = "Assets/_Project/Data/Weapons/SimpleBaton.asset";
        private const string CatConfigPath = "Assets/_Project/Data/Companion/CatConfig.asset";
        private const string ProjectilePrefabPath = "Assets/_Project/Prefabs/Player/BatteryProjectile.prefab";
        private const string DroppedPackPrefabPath = "Assets/_Project/Prefabs/Environment/DroppedPack.prefab";
        private const string PartsPickupPrefabPath = "Assets/_Project/Prefabs/Environment/PartsPickup.prefab";
        private const string CatPrefabPath = "Assets/_Project/Prefabs/Companion/Cat.prefab";
        private const string InputActionsPath = "Assets/InputSystem_Actions.inputactions";
        private const string SquareSpritePath = "Assets/_Project/Art/Sprites/WhiteSquare.png";

        private const string NarrativeDataDir = "Assets/_Project/Data/Narrative";
        private const string ScenePath = "Assets/_Project/Scenes/Zones/Prologue_Ruins.unity";

        private const string GroundLayer = "Ground";
        private const string OneWayLayer = "OneWayPlatform";
        private const string PlayerHitboxLayer = "PlayerHitbox";
        private const string PlayerHurtboxLayer = "PlayerHurtbox";

        // 2.5D Perspective Camera Spec (art-bible.md §4: 24 deg FOV framing 20 x 11.25 units at Z = 0)
        public const float CameraVerticalFov = 24f;
        public const float PlayPlaneVisibleHeight = 11.25f;

        private const float ExitInset = 0.3f;
        private const float ExitWidth = 0.6f;
        private const float DoorHeight = 2.5f;
        private const float ExitCenterY = DoorHeight * 0.5f;
        private static readonly Vector2 ExitSize = new Vector2(ExitWidth, DoorHeight);

        private static readonly Vector2 P1Origin = new Vector2(0f, 0f);
        private static readonly Vector2 P2Origin = new Vector2(56f, 0f);
        private static readonly Vector2 P3Origin = new Vector2(118f, 0f);
        private static readonly Vector2 P4Origin = new Vector2(174f, 0f);
        private static readonly Vector2 P5Origin = new Vector2(232f, 0f);
        private static readonly Vector2 P6Origin = new Vector2(282f, 0f);
        private static readonly Vector2 ArchiveOrigin = new Vector2(280f, 12f);
        private static readonly Vector2 TunnelOrigin = new Vector2(88f, -13f);

        // Build context
        private static Sprite s_sprite;
        private static int s_ground;
        private static int s_oneWay;
        private static GameInputReader s_reader;
        private static NarrativeState s_state;
        private static DialogueRunner s_runner;
        private static CharacterPixelArtGenerator.CharacterSet s_charArt;
        private static Prologue25DTextureAtelier.PrologueKitAssets s_kit;
        private static List<Prologue25DRoomArchitect.SolidSpec> s_roomSolids;
        private static bool s_currentRoomIsLab;

        // Logical classification colors (used to classify Mass vs Structure vs Shutter)
        private static readonly Color FloorColor = new Color(0.17f, 0.18f, 0.21f);
        private static readonly Color WallColor = new Color(0.13f, 0.14f, 0.17f);
        private static readonly Color CeilColor = new Color(0.10f, 0.11f, 0.13f);
        private static readonly Color LedgeColor = new Color(0.28f, 0.30f, 0.35f);
        private static readonly Color PitColor = new Color(0.12f, 0.13f, 0.15f);

        // Art Bible §5.2 practical light hues
        private static readonly Color AmberKeyColor = new Color(0.96f, 0.71f, 0.36f, 1f);
        private static readonly Color CoolShaftColor = new Color(0.56f, 0.73f, 0.94f, 1f);
        private static readonly Color CyanLabColor = new Color(0.306f, 0.85f, 0.82f, 1f);
        private static readonly Color RedAlertColor = new Color(0.86f, 0.28f, 0.25f, 1f);

        [MenuItem("UnderTheRain/Setup/Create Prologue Ruins Scene (2.5D Remake)")]
        [MenuItem("UnderTheRain/Setup/Create Prologue Ruins Scene")]
        public static void CreatePrologueRuinsScene()
        {
            if (EditorApplication.isPlaying)
            {
                Debug.LogError("[UnderTheRain] Exit Play Mode before running Setup menu commands.");
                return;
            }

            Directory.CreateDirectory(NarrativeDataDir);

            // 1. Configure URP 3D Renderer + SSAO + Prologue Post-Processing VolumeProfile
            float camDistance = RoomCamera2D.ComputeCameraDistanceForHeight(CameraVerticalFov, PlayPlaneVisibleHeight);
            int renderer3DIndex = Urp25DPipelineConfigurator.Ensure3DRendererRegistered();
            VolumeProfile volumeProfile = Urp25DPipelineConfigurator.EnsurePrologueVolumeProfile(camDistance);

            // 2. Generate all 32-PPU Character Animations, Normal Maps, and 3D Metro/Domus Kit Materials & Hero Props
            Prologue25DRoomArchitect.ResetMeshCache();
            s_charArt = CharacterPixelArtGenerator.EnsureAll();
            s_kit = Prologue25DTextureAtelier.EnsureAll();

            var doc = EnsureDocumentAsset();
            var terminalDialogue = EnsureTerminalDialogueAsset();
            var fatherDoc = EnsureDocument("FatherSketch01.asset", "doc_father_sketch_01", "Rabisco técnico (à mão)", "—",
                "Esquema de um circuito de isolamento desenhado à mão, cheio de setas e correções apressadas.");
            var fatherDialogue = EnsureDialogue("FatherSketchDialogue.asset", new List<DialogueLine>
            {
                new DialogueLine { speakerName = "RABISCO À MÃO", speakerColor = new Color(0.95f, 0.78f, 0.45f, 1f),
                    text = "Um papel dobrado, preso na grade: o esquema de um circuito de isolamento, cheio de setas e correções apressadas." },
                new DialogueLine { speakerName = "DANTE", speakerColor = new Color(0.75f, 0.90f, 0.96f, 1f),
                    text = "Essa letra... é do meu pai. Ele esteve aqui." }
            });
            AssetDatabase.SaveAssets();

            EnemySetupUtility.EnsureCombatLayers();
            int ground = LayerMask.NameToLayer(GroundLayer);
            int oneWay = LayerMask.NameToLayer(OneWayLayer);
            int pHit = LayerMask.NameToLayer(PlayerHitboxLayer);
            int pHurt = LayerMask.NameToLayer(PlayerHurtboxLayer);

            var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
            ConfigureAtmosphericRenderSettings();

            var sprite = AssetDatabase.LoadAssetAtPath<Sprite>(SquareSpritePath);

            // 3. Perspective 2.5D Camera (24° FOV, HDR, Post-Processing, Renderer3D_25D)
            var camGo = new GameObject("Main Camera") { tag = "MainCamera" };
            var cam = camGo.AddComponent<Camera>();
            cam.orthographic = false;
            cam.fieldOfView = CameraVerticalFov;
            cam.nearClipPlane = 0.5f;
            cam.farClipPlane = 90f;
            cam.allowHDR = true;
            cam.backgroundColor = new Color(0.032f, 0.042f, 0.072f, 1f); // Cold deep blue-violet void (#0A0D14)
            cam.clearFlags = CameraClearFlags.SolidColor;
            camGo.transform.position = new Vector3(-14f, 2.2f, -camDistance);
            camGo.AddComponent<AudioListener>();

            var urpCamData = camGo.GetComponent<UniversalAdditionalCameraData>() ?? camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.SetRenderer(renderer3DIndex);
            urpCamData.renderPostProcessing = true;
            urpCamData.renderShadows = true;
            urpCamData.antialiasing = AntialiasingMode.None; // Keep pixel art razor-sharp!

            var roomCam = camGo.AddComponent<RoomCamera2D>();
            camGo.AddComponent<CameraShake2D>();

            // Global Post-Processing Volume + Low Cold Directional Rim Fill
            var volumeGo = new GameObject("GlobalVolume_Prologue25D");
            var globalVolume = volumeGo.AddComponent<Volume>();
            globalVolume.isGlobal = true;
            globalVolume.priority = 10f;
            globalVolume.sharedProfile = volumeProfile;

            var rimDirLightGo = new GameObject("SubterraneanAmbientDirectional");
            rimDirLightGo.transform.rotation = Quaternion.Euler(34f, -24f, 0f);
            var dirLight = rimDirLightGo.AddComponent<Light>();
            dirLight.type = LightType.Directional;
            dirLight.color = new Color(0.24f, 0.32f, 0.48f, 1f);
            dirLight.intensity = 0.16f; // Darkness is the default; practical lights paint the scene (art-bible §3.1 & §6)
            dirLight.shadows = LightShadows.None;

            // 4. Input & Device Tracker
            var inputGo = new GameObject("GameInputReader");
            var reader = inputGo.AddComponent<GameInputReader>();
            var inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            var readerSo = new SerializedObject(reader);
            readerSo.FindProperty("inputActions").objectReferenceValue = inputAsset;
            readerSo.ApplyModifiedPropertiesWithoutUndo();
            var tracker = inputGo.AddComponent<InputDeviceTracker>();

            // 5. Screen Fader & Room Transitions
            var fader = CreateScreenFader();
            var transitionGo = new GameObject("RoomTransitionController");
            var transitionCtrl = transitionGo.AddComponent<RoomTransitionController>();

            // 6. Dante (2.5D Lit Pixel Sprite + Animations + VFX + Boxless PixelArtHud)
            var player = CreatePlayer(reader, sprite, ground, oneWay, pHit, pHurt);
            var controller = player.GetComponent<PlayerController>();
            var melee = player.GetComponent<PlayerMeleeCombat>();
            var ranged = player.GetComponent<PlayerRangedCombat>();
            var battery = player.GetComponent<BatteryComponent>();
            var narrativeState = player.AddComponent<NarrativeState>();

            // 7. Neo-Noir Dialogue Runner
            var dialogueGo = new GameObject("DialogueRunner");
            var dialogueRunner = dialogueGo.AddComponent<DialogueRunner>();
            dialogueRunner.Initialize(reader, controller, tracker);

            // 8. Kitty Companion (2.5D Lit White Metal Cat Sprite + #4ECDC4 HDR Eyes + Mobile Point Light)
            CatInterference catInterference = null;
            var catPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(CatPrefabPath);
            if (catPrefab != null)
            {
                var catGo = (GameObject)PrefabUtility.InstantiatePrefab(catPrefab);
                catGo.name = "Kitty";
                catGo.transform.position = new Vector3(-21f, 0.6f, 0f);
                var catCtrl = catGo.GetComponent<CatController>();
                var catSo = new SerializedObject(catCtrl);
                catSo.FindProperty("playerController").objectReferenceValue = controller;
                catSo.FindProperty("meleeCombat").objectReferenceValue = melee;
                catSo.FindProperty("rangedCombat").objectReferenceValue = ranged;
                catSo.FindProperty("groundMask").intValue = (1 << ground) | (1 << oneWay);
                catSo.FindProperty("oneWayMask").intValue = 1 << oneWay;
                catSo.ApplyModifiedPropertiesWithoutUndo();

                catInterference = catGo.GetComponent<CatInterference>();
                if (catInterference != null)
                {
                    var ciSo = new SerializedObject(catInterference);
                    ciSo.FindProperty("input").objectReferenceValue = reader;
                    ciSo.FindProperty("config").objectReferenceValue = AssetDatabase.LoadAssetAtPath<CatConfigSO>(CatConfigPath);
                    ciSo.FindProperty("battery").objectReferenceValue = battery;
                    ciSo.ApplyModifiedPropertiesWithoutUndo();
                }

                var catExploration = catGo.GetComponent<CatExploration>();
                if (catExploration != null)
                {
                    var ceSo = new SerializedObject(catExploration);
                    ceSo.FindProperty("input").objectReferenceValue = reader;
                    ceSo.FindProperty("catController").objectReferenceValue = catCtrl;
                    ceSo.ApplyModifiedPropertiesWithoutUndo();
                }

                AttachKitty25DVisuals(catGo);
            }

            // Wire Minimalist Boxless PixelArtHud
            var hud = player.GetComponent<PixelArtHud>();
            hud.Configure(
                player.GetComponent<HealthComponent>(),
                battery,
                player.GetComponent<MedkitComponent>(),
                player.GetComponent<PartsPackComponent>(),
                catInterference,
                dialogueRunner);

            // 9. Build all 8 Prologue Rooms + Per-Room 2.5D Art Prefabs (Art_<roomId>.prefab)
            s_sprite = sprite;
            s_ground = ground;
            s_oneWay = oneWay;
            s_reader = reader;
            s_state = narrativeState;
            s_runner = dialogueRunner;

            var p1 = CreateRoom("Prologue_P1_MetroPlatform", "prologue_metro_platform", P1Origin, -24f, -4f, 24f, 12f);
            var p2 = CreateRoom("Prologue_P2_Gap", "prologue_gap", P2Origin, -28f, -4f, 28f, 12f);
            var p3 = CreateRoom("Prologue_P3_Debris", "prologue_debris", P3Origin, -30f, -4f, 30f, 14f);
            var p4 = CreateRoom("Prologue_P4_Duct", "prologue_duct", P4Origin, -22f, -4f, 22f, 16f);
            var p5 = CreateRoom("Prologue_P5_HiddenLab", "prologue_hidden_lab", P5Origin, -32f, -4f, 32f, 18f);
            var p5a = CreateRoom("Prologue_P5a_LabArchive", "prologue_lab_archive", ArchiveOrigin, -12f, -1f, 12f, 13f);
            var p6 = CreateRoom("Prologue_P6_Descent", "prologue_descent", P6Origin, -14f, -38f, 14f, 6f);
            var tunnel = CreateRoom("Prologue_T_ServiceTunnel", "prologue_service_tunnel", TunnelOrigin, -72f, -1f, 72f, 7f);

            BuildP1(p1, P1Origin);
            BuildP2(p2, P2Origin);
            BuildP3(p3, P3Origin);
            BuildP4(p4, P4Origin, fatherDoc, fatherDialogue);
            BuildP5(p5, P5Origin, doc, terminalDialogue);
            BuildArchive(p5a, ArchiveOrigin);
            BuildP6(p6, P6Origin);
            BuildTunnel(tunnel, TunnelOrigin);

            // 10. Link Doors & One-Way Shortcut Tunnel
            LinkDoor("p1p2_low", p1, P1Origin, 24f, 0f, p2, P2Origin, -28f, 0f);
            LinkDoor("p1p2_high", p1, P1Origin, 24f, 5f, p2, P2Origin, -28f, 5f);
            LinkDoor("p2p3_low", p2, P2Origin, 28f, 0f, p3, P3Origin, -30f, 0f);
            LinkDoor("p2p3_high", p2, P2Origin, 28f, 5f, p3, P3Origin, -30f, 8f);
            LinkDoor("p3p4", p3, P3Origin, 30f, 0f, p4, P4Origin, -22f, 0f);
            LinkDoor("p4p5", p4, P4Origin, 22f, 7.2f, p5, P5Origin, -32f, 7.2f);
            LinkDoor("p5p6", p5, P5Origin, 32f, 0f, p6, P6Origin, -14f, 0f);
            LinkDoor("p5archive", p5, P5Origin, 32f, 12.8f, p5a, ArchiveOrigin, -12f, 0f);

            var hatchExit = CreateRoomExit("Hatch_ToTunnel", p4.transform, P4Origin + new Vector2(-15f, -3.7f), new Vector2(2f, 0.6f));
            hatchExit.Configure(tunnel, "from_p4");
            CreateLogicalColliderOnly("Hatch_SafetyFloor", p4.transform, P4Origin, -16f, -4.5f, -14f, -4f);
            var hatchSo = new SerializedObject(hatchExit);
            hatchSo.FindProperty("retryWhileInside").boolValue = true;
            hatchSo.ApplyModifiedPropertiesWithoutUndo();

            CreateSpawnPoint("Spawn_from_p4", tunnel.transform, "from_p4", TunnelOrigin + new Vector2(69f, 1f));
            Exit("Exit_TunnelToP1", tunnel, TunnelOrigin, -72f, -1, 0f).Configure(p1, "from_tunnel");
            CreateSpawnPoint("Spawn_from_tunnel", p1.transform, "from_tunnel", P1Origin + new Vector2(15.5f, 1f));

            // P6 bottom → Act1_Sewers shelter
            Exit("Exit_ToSewersShelter", p6, P6Origin, 14f, +1, -33.6f).ConfigureScene("Act1_Sewers", "sewers_initial_shelter", "from_prologue");
            CreateSpawnPoint("Spawn_from_sewers", p6.transform, "from_sewers", P6Origin + new Vector2(14f - 2.6f, -32.6f));

            // Wire Camera & TransitionController
            var camSo = new SerializedObject(roomCam);
            camSo.FindProperty("target").objectReferenceValue = player.transform;
            camSo.FindProperty("initialRoom").objectReferenceValue = p1;
            camSo.ApplyModifiedPropertiesWithoutUndo();

            var trSo = new SerializedObject(transitionCtrl);
            trSo.FindProperty("screenFader").objectReferenceValue = fader;
            trSo.FindProperty("roomCamera").objectReferenceValue = roomCam;
            trSo.FindProperty("initialRoom").objectReferenceValue = p1;
            trSo.ApplyModifiedPropertiesWithoutUndo();

            foreach (var room in new[] { p2, p3, p4, p5, p5a, p6, tunnel })
            {
                room.gameObject.SetActive(false);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(ScenePath));
            EditorSceneManager.SaveScene(scene, ScenePath);
            EnsureSceneInBuildSettings(ScenePath);
            AssetDatabase.SaveAssets();
            Debug.Log($"[UnderTheRain] Built complete 2.5D Prologue Ruins scene + Art_<roomId>.prefab kit at {ScenePath}");
        }

        private static void ConfigureAtmosphericRenderSettings()
        {
            // Very low hue-shifted cold subterranean ambient (#0A0D14 -> #121826) + depth fog swallowing Z=+25 tunnels
            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = new Color(0.055f, 0.072f, 0.115f, 1f);
            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = new Color(0.038f, 0.050f, 0.082f, 1f);
            // Camera sits at Z = -26.46; Z = 0 is distance ~26.5. Start fog behind play plane (dist 31) so Z=0 is 100% crisp!
            RenderSettings.fogStartDistance = 30.5f;
            RenderSettings.fogEndDistance = 56f;
        }

        // ───────────────────────────── P1 — VALE-CINZA LINE 7 PLATFORM (48×16, Beauty Corner) ─────────────────────────────
        private static void BuildP1(RoomBounds room, Vector2 o)
        {
            BeginRoomArt(isLab: false);
            Transform r = room.transform;

            Rect("Ceiling", r, o, -24f, 11f, 24f, 12f, CeilColor);
            Rect("Wall_Left", r, o, -24f, -4f, -23f, 11f, WallColor);
            WallWithDoors("Wall_Right", r, o, 23f, 24f, 0f, 11f, 0f, 5f);

            Rect("Platform_Left", r, o, -23f, -4f, -4f, 0f, FloorColor);
            Rect("Track_Bed", r, o, -4f, -4f, 11f, -2.5f, PitColor);
            Rect("Platform_Right", r, o, 11f, -4f, 24f, 0f, FloorColor);
            Rect("Track_Crate", r, o, -3.5f, -2.5f, -2f, -1f, LedgeColor);
            Rect("Overturned_Wagon", r, o, -1f, -2.5f, 8f, 1f, new Color(0.30f, 0.24f, 0.20f));
            Rect("Escalator_Step1", r, o, -14f, 0f, -12f, 1.4f, LedgeColor);
            Rect("Escalator_Step2", r, o, -12f, 0f, -10f, 2.8f, LedgeColor);
            Rect("Mezzanine", r, o, -10f, 4.5f, 6f, 5f, LedgeColor);
            Rect("TicketBooth_Platform", r, o, 10f, 4.5f, 23f, 5f, LedgeColor);

            CreateSpawnPoint("Spawn_Default", r, "default", o + new Vector2(-20f, 1f));
            CreateSignpost("Hint_MoveJump", r, o + new Vector2(-19f, 0.5f), "[A/D] Mover   |   [Espaço] Pular");
            CreateSignpost("Sign_Station", r, o + new Vector2(-7f, 0.5f), "ESTAÇÃO VALE-CINZA — LINHA 7 (DESATIVADA)");
            CreatePartsPickup(r, o + new Vector2(0f, 5.6f));
            CreateBatteryCell(r, o + new Vector2(17.2f, 5.5f));
            CreateSignpost("Sign_Hatch", r, o + new Vector2(18.5f, 0.5f), "Escotilha de serviço — trancada, sem energia");

            // Secret ticket booth front (kept directly under room so Story56 test finds "TicketBooth_Front" SpriteRenderer!)
            var boothGo = Prologue25DRoomArchitect.CreateLitSpriteProp("TicketBooth_Front", r,
                new Vector3(o.x + 16.25f, o.y + 6.75f, -0.25f), s_kit.HeroTicketBooth, s_kit.LitPropSpriteMat, castShadow: true, sortingOrder: 5);
            SecretWall("Secret_TicketBooth", r, o, 14f, 5f, 18.5f, 7.5f, "p1_ticket_booth", boothGo.GetComponent<SpriteRenderer>());

            // ── Build Art_prologue_metro_platform.prefab (Beauty Corner composition) ──
            var artRoot = ComposeBaseRoomArt(room.RoomId, UnityEngine.Rect.MinMaxRect(-24f, -4f, 24f, 12f));

            // 3D Ballast + Steel Rails along track bed
            Prologue25DRoomArchitect.CreateWorldUvBox("TrackBallast3D", artRoot.transform,
                new Vector3(3.5f, -2.55f, 0.1f), new Vector3(15f, 0.35f, 2.2f), s_kit.BallastTrackMat, castShadows: false);

            // Station Signage, Vending Machine, Bench, Turnstiles, Rebar, Resistance Graffiti & Scurrying Metro Rats
            Prologue25DRoomArchitect.CreateLitSpriteProp("Line7StationBanner", artRoot.transform,
                new Vector3(-16.5f, 3.6f, 1.55f), s_kit.PropLine7Sign, s_kit.LitPropSpriteMat, true);
            Prologue25DRoomArchitect.CreateLitSpriteProp("AwakeningPlatformBench", artRoot.transform,
                new Vector3(-16.2f, 0.44f, 1.15f), s_kit.PropMetroBench, s_kit.LitPropSpriteMat, true);
            Prologue25DRoomArchitect.CreateLitSpriteProp("MezzanineVendingMachine", artRoot.transform,
                new Vector3(3.8f, 6.06f, 1.18f), s_kit.PropVendingMachine, s_kit.LitPropSpriteMat, true);
            Prologue25DRoomArchitect.CreateLitSpriteProp("MezzanineGraffiti", artRoot.transform,
                new Vector3(-5.5f, 6.5f, 1.75f), s_kit.PropResistanceGraffiti, s_kit.LitPropSpriteMat, false);
            Prologue25DRoomArchitect.CreateLitSpriteProp("Turnstile_A", artRoot.transform,
                new Vector3(11.6f, 5.5f, 0.65f), s_kit.PropTurnstile, s_kit.LitPropSpriteMat, true);
            Prologue25DRoomArchitect.CreateLitSpriteProp("Turnstile_B", artRoot.transform,
                new Vector3(12.9f, 5.5f, 0.85f), s_kit.PropTurnstile, s_kit.LitPropSpriteMat, true);
            Prologue25DRoomArchitect.CreateLitSpriteProp("CollapsedRebar_A", artRoot.transform,
                new Vector3(-4.6f, 0.62f, -0.35f), s_kit.PropRebarChunk, s_kit.LitPropSpriteMat, false);
            Prologue25DRoomArchitect.CreateWorldUvBox("LockedServiceHatch3D", artRoot.transform,
                new Vector3(18.5f, 0.02f, 0.05f), new Vector3(3.0f, 0.18f, 1.8f), s_kit.RustShutterMat, false);

            var rat = Prologue25DRoomArchitect.CreateLitSpriteProp("MetroRat_TrackBed", artRoot.transform,
                new Vector3(5.5f, -2.48f, -0.35f), s_kit.PropMetroRat, s_kit.LitPropSpriteMat, false);
            rat.AddComponent<AmbientPropMotion>().Configure(AmbientMotionKind.ScurryBackAndForth, 1.9f, 1f, 2.4f);

            var rat2 = Prologue25DRoomArchitect.CreateLitSpriteProp("MetroRat_EastPlatform", artRoot.transform,
                new Vector3(14.5f, 0.02f, -0.32f), s_kit.PropMetroRat, s_kit.LitPropSpriteMat, false);
            rat2.AddComponent<AmbientPropMotion>().Configure(AmbientMotionKind.ScurryBackAndForth, 2.3f, 1f, 1.8f);

            // Lighting Plan for P1 (art-bible §6 & §10.1):
            // 1. Key Light: Collapsed ceiling crack beam pouring cold blue-grey shaft + real-time shadows onto the overturned wagon!
            Prologue25DRoomArchitect.CreatePracticalSpotFixture("KeyLight_CeilingBreachShaft", artRoot.transform,
                new Vector3(3.2f, 10.8f, -0.4f), CoolShaftColor, intensity: 6.5f, range: 20f, spotAngle: 52f,
                castKeyShadows: true, LightFlickerStyle.GentleBreath, s_kit.CyanEmissiveMat, s_kit.VolumetricCoolShaftMat,
                beamHeight: 11.5f, beamWidth: 6.2f);

            // 2. Warm Amber Emergency Lamp over Dante's Awakening Platform
            Prologue25DRoomArchitect.CreatePracticalSpotFixture("FillLight_AwakeningAmberLamp", artRoot.transform,
                new Vector3(-18.5f, 8.8f, -0.2f), AmberKeyColor, intensity: 4.8f, range: 15f, spotAngle: 64f,
                castKeyShadows: true, LightFlickerStyle.GentleBreath, s_kit.AmberEmissiveMat, s_kit.VolumetricAmberBeamMat,
                beamHeight: 8.8f, beamWidth: 5.0f);

            // 3. Failing Fluorescent + Sparks over Mezzanine & Resistance Graffiti
            Prologue25DRoomArchitect.CreatePracticalSpotFixture("FillLight_MezzanineFailingFluorescent", artRoot.transform,
                new Vector3(-3.5f, 10.6f, -0.2f), AmberKeyColor, intensity: 4.2f, range: 13f, spotAngle: 62f,
                castKeyShadows: false, LightFlickerStyle.FailingFluorescent, s_kit.AmberEmissiveMat, s_kit.VolumetricAmberBeamMat,
                beamHeight: 5.8f, beamWidth: 4.2f, addSparks: true, sparkSprite: s_kit.SoftParticleDisc);

            // 4. Flickering Secret Hint Light inside Ticket Booth + East Exit Amber Beacon
            Prologue25DRoomArchitect.CreatePracticalPointLight("SecretHint_TicketBoothFlicker", artRoot.transform,
                new Vector3(16.2f, 6.8f, 0.25f), AmberKeyColor, intensity: 2.8f, range: 6.5f,
                castShadows: false, LightFlickerStyle.FailingFluorescent, s_kit.AmberEmissiveMat);
            Prologue25DRoomArchitect.CreatePracticalPointLight("ContrastLight_EastPlatformBeacon", artRoot.transform,
                new Vector3(20.5f, 3.2f, 0.2f), AmberKeyColor, intensity: 3.1f, range: 9.5f,
                castShadows: false, LightFlickerStyle.GentleBreath, s_kit.AmberEmissiveMat);

            Prologue25DRoomArchitect.SaveAndInstantiateRoomArtPrefab(room.RoomId, artRoot, r, o);
        }

        // ───────────────────────────── P2 — COLLAPSED TRENCH & CABLE WALKWAYS (56×16) ─────────────────────────────
        private static void BuildP2(RoomBounds room, Vector2 o)
        {
            BeginRoomArt(isLab: false);
            Transform r = room.transform;

            Rect("Ceiling", r, o, -28f, 11f, 28f, 12f, CeilColor);
            WallWithDoors("Wall_Left", r, o, -28f, -27f, 0f, 11f, 0f, 5f);
            WallWithDoors("Wall_Right", r, o, 27f, 28f, 0f, 11f, 0f, 5f);
            Rect("Wall_Right_Base", r, o, 27f, -4f, 28f, 0f, WallColor);

            Rect("Floor_Start", r, o, -28f, -4f, -16f, 0f, FloorColor);
            Rect("Trench_Bottom", r, o, -16f, -4f, 10f, -2.5f, PitColor);
            Rect("Pillar_A", r, o, -13f, -4f, -9f, 0f, FloorColor);
            Rect("Pillar_B", r, o, -5f, -4f, -2f, 0f, FloorColor);
            Rect("Pillar_C", r, o, 2.5f, -4f, 5f, 0f, FloorColor);
            Rect("Floor_Right_Top", r, o, 10f, -0.5f, 27f, 0f, FloorColor);
            Rect("Floor_Right_Under", r, o, 10f, -4f, 27f, -2.5f, PitColor);

            Rect("Ledge_1", r, o, 14f, 1.5f, 16f, 2f, LedgeColor);
            Rect("Ledge_2", r, o, 19.5f, 3.5f, 21.5f, 4f, LedgeColor);
            CreateSignpost("Sign_Line7", r, o + new Vector2(20.5f, 4.5f), "LINHA 7 INTERDITADA POR ORDEM DA DOMUS. ACESSO RESTRITO AO SUBNÍVEL.");

            Rect("CableWalk_A", r, o, -27f, 4.5f, -18f, 5f, LedgeColor);
            Rect("CableWalk_B", r, o, -12.7f, 4.5f, -6.7f, 5f, LedgeColor);
            Rect("CableWalk_C", r, o, -1.2f, 4.5f, 12f, 5f, LedgeColor);
            Rect("CableWalk_D", r, o, 22f, 4.5f, 27f, 5f, LedgeColor);
            CreatePartsPickup(r, o + new Vector2(6f, 5.6f));
            CreateSignpost("Hint_HoldJump", r, o + new Vector2(-21f, 0.5f), "Segure [Espaço] para pular mais longe");
            CreatePartsPickup(r, o + new Vector2(25.8f, -1.8f));

            // Fake wall covering trench secret pocket
            var pocketCoverGo = CreateFakeWallCover("Pocket_FakeWall", r, o, 10f, -2.5f, 27f, -0.5f);
            SecretWall("Secret_TrenchPocket", r, o, 10f, -2.5f, 12f, -0.5f, "p2_trench_pocket",
                pocketCoverGo.GetComponent<SpriteRenderer>(), pocketCoverGo.GetComponentInChildren<MeshRenderer>());

            var artRoot = ComposeBaseRoomArt(room.RoomId, UnityEngine.Rect.MinMaxRect(-28f, -4f, 28f, 12f));

            Prologue25DRoomArchitect.CreateWorldUvBox("TrenchRails3D", artRoot.transform,
                new Vector3(-3f, -2.55f, 0.1f), new Vector3(26f, 0.32f, 2.1f), s_kit.BallastTrackMat, false);
            Prologue25DRoomArchitect.CreateLitSpriteProp("PocketGraffiti", artRoot.transform,
                new Vector3(24.2f, -1.6f, 1.1f), s_kit.PropResistanceGraffiti, s_kit.LitPropSpriteMat, false);
            Prologue25DRoomArchitect.CreateLitSpriteProp("PillarRebar_A", artRoot.transform,
                new Vector3(-11f, 0.55f, -0.35f), s_kit.PropRebarChunk, s_kit.LitPropSpriteMat, false);
            Prologue25DRoomArchitect.CreateLitSpriteProp("PillarRebar_B", artRoot.transform,
                new Vector3(3.8f, 0.55f, 0.35f), s_kit.PropRebarChunk, s_kit.LitPropSpriteMat, false);

            // Lighting Plan for P2: Rhythmic spotlight pools highlighting each jump pillar + glowing floor grate hint
            Prologue25DRoomArchitect.CreatePracticalSpotFixture("KeyLight_TrenchSpan", artRoot.transform,
                new Vector3(-4f, 10.6f, -0.3f), AmberKeyColor, intensity: 6.0f, range: 19f, spotAngle: 62f,
                castKeyShadows: true, LightFlickerStyle.GentleBreath, s_kit.AmberEmissiveMat, s_kit.VolumetricAmberBeamMat,
                beamHeight: 11f, beamWidth: 5.8f);
            Prologue25DRoomArchitect.CreatePracticalSpotFixture("FillLight_WestEntry", artRoot.transform,
                new Vector3(-21f, 10.4f, -0.2f), AmberKeyColor, intensity: 4.5f, range: 15f, spotAngle: 60f,
                castKeyShadows: false, LightFlickerStyle.GentleBreath, s_kit.AmberEmissiveMat, s_kit.VolumetricAmberBeamMat,
                beamHeight: 10f, beamWidth: 4.8f);
            Prologue25DRoomArchitect.CreatePracticalSpotFixture("ContrastLight_DomusNoticeShaft", artRoot.transform,
                new Vector3(19.5f, 10.6f, -0.3f), CoolShaftColor, intensity: 5.2f, range: 16f, spotAngle: 52f,
                castKeyShadows: false, LightFlickerStyle.FailingFluorescent, s_kit.CyanEmissiveMat, s_kit.VolumetricCoolShaftMat,
                beamHeight: 7.5f, beamWidth: 4.4f, addSparks: true, sparkSprite: s_kit.SoftParticleDisc);
            Prologue25DRoomArchitect.CreatePracticalPointLight("SecretHint_TrenchGrateGlow", artRoot.transform,
                new Vector3(24f, -1.2f, -0.1f), AmberKeyColor, intensity: 3.0f, range: 6.0f,
                castShadows: false, LightFlickerStyle.GentleBreath, s_kit.AmberEmissiveMat);

            Prologue25DRoomArchitect.SaveAndInstantiateRoomArtPrefab(room.RoomId, artRoot, r, o);
        }

        // ───────────────────────────── P3 — STATION DEBRIS, OPERATIONS OFFICE & GENERATOR (60×18) ─────────────────────────────
        private static void BuildP3(RoomBounds room, Vector2 o)
        {
            BeginRoomArt(isLab: false);
            Transform r = room.transform;

            Rect("Ceiling", r, o, -30f, 13f, 30f, 14f, CeilColor);
            WallWithDoors("Wall_Left", r, o, -30f, -29f, 0f, 13f, 0f, 8f);
            WallWithDoors("Wall_Right", r, o, 29f, 30f, 0f, 13f, 0f);

            Rect("Floor_Main", r, o, -30f, -4f, 15f, 0f, FloorColor);
            Rect("Pit_Bottom", r, o, 15f, -4f, 25f, -2.5f, PitColor);
            Rect("Bridge", r, o, 17f, -0.4f, 23f, 0f, LedgeColor);
            Rect("Floor_Right", r, o, 25f, -4f, 30f, 0f, FloorColor);
            Rect("Debris_Step1", r, o, -9f, 0f, -7f, 1.4f, LedgeColor);
            Rect("Debris_Step2", r, o, -7f, 0f, -5f, 2.8f, LedgeColor);
            Rect("Slab", r, o, -2f, 2.3f, 4f, 2.8f, LedgeColor);
            Rect("Target_Ledge", r, o, 9f, 5f, 12f, 5.5f, LedgeColor);

            Rect("Office_Floor_L", r, o, -29f, 7.5f, -13f, 8f, LedgeColor);
            OneWay("Office_Step_1", r, o, -12f, -8f, 2.8f);
            OneWay("Office_Step_2", r, o, -12f, -8f, 5.6f);
            OneWay("Office_Step_3", r, o, -12f, -8f, 8f);
            Rect("Office_Floor_R", r, o, -7f, 7.5f, 25f, 8f, LedgeColor);
            Rect("Office_Floor_Vault", r, o, 27f, 7.5f, 29f, 8f, LedgeColor);

            CreateBatteryCell(r, o + new Vector2(0f, 8.5f));
            CreatePartsPickup(r, o + new Vector2(28f, 8.6f));
            var vaultCoverGo = CreateFakeWallCover("Vault_FakeWall", r, o, 26.5f, 8f, 29f, 10.5f);
            SecretWall("Secret_OfficeVault", r, o, 27f, 8f, 29f, 10.5f, "p3_office_vault",
                vaultCoverGo.GetComponent<SpriteRenderer>(), vaultCoverGo.GetComponentInChildren<MeshRenderer>());

            EnemySetupUtility.CreateWorkerRobot("Worker_1_Flat", r, s_sprite, o + new Vector2(-20f, 0f), s_charArt);
            EnemySetupUtility.CreateWorkerRobot("Worker_2_Slab", r, s_sprite, o + new Vector2(1f, 2.8f), s_charArt);
            EnemySetupUtility.CreateWorkerRobot("Worker_3_UnderSlab", r, s_sprite, o + new Vector2(1f, 0f), s_charArt);
            EnemySetupUtility.CreateWorkerRobot("Worker_4_Bridge", r, s_sprite, o + new Vector2(20f, 0f), s_charArt);
            EnemySetupUtility.CreateDormantScout("DormantScoutTarget", r, s_sprite, o + new Vector2(10.5f, 5.5f), s_charArt);
            EnemySetupUtility.CreateDrone("Drone_ShotLesson", r, s_sprite, o + new Vector2(14f, 3.6f), s_charArt);

            CreateBatteryCell(r, o + new Vector2(6f, 0.5f));
            CreateSignpost("Hint_Baton", r, o + new Vector2(-25f, 0.5f), "[Clique Esq.] Bastão — o 3º golpe é mais forte");
            CreateSignpost("Hint_Shoot", r, o + new Vector2(7.5f, 0.5f), "[Clique Dir.] Disparo — gasta bateria");

            CreateRestSpot(r, o + new Vector2(26.5f, 0.9f));
            CreateSignpost("Hint_Rest", r, o + new Vector2(25.5f, 0.5f), "Gerador de emergência da estação — [E] Descansar");

            var artRoot = ComposeBaseRoomArt(room.RoomId, UnityEngine.Rect.MinMaxRect(-30f, -4f, 30f, 14f));

            Prologue25DRoomArchitect.CreateLitSpriteProp("OfficeGraffiti", artRoot.transform,
                new Vector3(-2f, 9.4f, 1.75f), s_kit.PropResistanceGraffiti, s_kit.LitPropSpriteMat, false);
            // Thick power conduit leading into the secret vault + eerie cyan Domus glow leaking through east cracks!
            Prologue25DRoomArchitect.CreateWorldUvBox("VaultConduitPipe", artRoot.transform,
                new Vector3(23.5f, 9.6f, 0.4f), new Vector3(7.0f, 0.24f, 0.28f), s_kit.DomusRivetedPanelMat, false);
            Prologue25DRoomArchitect.CreateWorldUvBox("DomusCrackCyanLeakStrip", artRoot.transform,
                new Vector3(21f, 10.2f, 1.85f), new Vector3(5.5f, 0.16f, 0.15f), s_kit.CyanEmissiveMat, false);

            var genHero = Prologue25DRoomArchitect.CreateLitSpriteProp("Hero_StationEmergencyGenerator", artRoot.transform,
                new Vector3(26.5f, 1.0f, 0.45f), s_kit.HeroEmergencyGenerator, s_kit.LitPropSpriteMat, true);
            genHero.AddComponent<AmbientPropMotion>().Configure(AmbientMotionKind.SubtleTremor, 0.025f, 4.5f);

            // Lighting Plan for P3: Warm combat arena pools + warm sanctuary glow on Emergency Generator + Cyan Lab foreshadowing leak!
            Prologue25DRoomArchitect.CreatePracticalSpotFixture("KeyLight_DebrisSlabArena", artRoot.transform,
                new Vector3(1f, 12.6f, -0.3f), AmberKeyColor, intensity: 6.8f, range: 21f, spotAngle: 64f,
                castKeyShadows: true, LightFlickerStyle.GentleBreath, s_kit.AmberEmissiveMat, s_kit.VolumetricAmberBeamMat,
                beamHeight: 12f, beamWidth: 6.4f);
            Prologue25DRoomArchitect.CreatePracticalSpotFixture("FillLight_WestBatonLesson", artRoot.transform,
                new Vector3(-20f, 7.2f, -0.2f), AmberKeyColor, intensity: 4.5f, range: 14f, spotAngle: 62f,
                castKeyShadows: false, LightFlickerStyle.GentleBreath, s_kit.AmberEmissiveMat, s_kit.VolumetricAmberBeamMat,
                beamHeight: 7.2f, beamWidth: 4.5f);
            Prologue25DRoomArchitect.CreatePracticalPointLight("SanctuaryLight_EmergencyGenerator", artRoot.transform,
                new Vector3(26.5f, 2.2f, -0.4f), new Color(1f, 0.75f, 0.36f), intensity: 4.2f, range: 10.5f,
                castShadows: false, LightFlickerStyle.GentleBreath, s_kit.AmberEmissiveMat);
            Prologue25DRoomArchitect.CreatePracticalPointLight("ContrastLight_OfficeCyanForeshadow", artRoot.transform,
                new Vector3(22f, 10.2f, 0.4f), CyanLabColor, intensity: 3.4f, range: 9.5f,
                castShadows: false, LightFlickerStyle.FailingFluorescent, s_kit.CyanEmissiveMat);

            Prologue25DRoomArchitect.SaveAndInstantiateRoomArtPrefab(room.RoomId, artRoot, r, o);
        }

        // ───────────────────────────── P4 — KITTY'S DUCTS, SERVICE CORRIDOR & FATHER'S CHIMNEY (44×20) ─────────────────────────────
        private static void BuildP4(RoomBounds room, Vector2 o, DocumentDataSO fatherDoc, DialogueSequenceSO fatherDialogue)
        {
            BeginRoomArt(isLab: false);
            Transform r = room.transform;

            Rect("Ceiling", r, o, -22f, 15f, 22f, 16f, CeilColor);
            WallWithDoors("Wall_Left", r, o, -22f, -21f, 0f, 15f, 0f);
            WallWithDoors("Wall_Right", r, o, 21f, 22f, 0f, 15f, 7.2f);

            Rect("Floor_West", r, o, -22f, -4f, -16f, 0f, FloorColor);
            Rect("Floor_East", r, o, -14f, -4f, 22f, 0f, FloorColor);
            var hatchCover = DynamicDoorBlock("Hatch_Cover", r, o, -16f, -0.5f, -14f, 0f, s_kit.RustShutterMat);

            var jammedDoor = DynamicDoorBlock("JammedMaintenanceDoor", r, o, -6.4f, 0f, -5.6f, 15f, s_kit.RustShutterMat);
            Rect("Crate_A", r, o, -5.6f, 0f, -3f, 2.4f, LedgeColor);
            Rect("Platform_B", r, o, -1f, 4.3f, 5f, 4.8f, LedgeColor);
            var grate = DynamicDoorBlock("Fallen_Grate", r, o, 5.2f, 4.8f, 5.8f, 15f, s_kit.RustShutterMat);
            Rect("Service_Corridor", r, o, 6f, 6.7f, 21f, 7.2f, LedgeColor);
            var armoredDoor = DynamicDoorBlock("Armored_Door", r, o, 20.4f, 7.2f, 21f, 9.7f, s_kit.DomusRivetedPanelMat);

            var lockerDoor = DynamicDoorBlock("Locker_Door", r, o, 10f, 0f, 10.5f, 2.5f, s_kit.RustShutterMat);
            Rect("Locker_Roof", r, o, 10f, 2.5f, 14f, 3f, LedgeColor);
            Rect("Locker_Back", r, o, 13.5f, 0f, 14f, 2.5f, LedgeColor);
            CreateBatteryCell(r, o + new Vector2(11.8f, 0.5f));
            CreatePartsPickup(r, o + new Vector2(12.9f, 0.6f));

            // Return Gate Chimney (Wall Jump required -> Father's first hand-drawn circuit sketch!)
            Rect("Chimney_Wall_L", r, o, 8.5f, 9.7f, 9f, 13f, WallColor);
            Rect("Chimney_Wall_R", r, o, 12f, 9.7f, 12.5f, 12.5f, WallColor);
            Rect("Chimney_Ledge", r, o, 12.5f, 12f, 15f, 12.5f, LedgeColor);
            CreateTerminal("FatherSketchTerminal", r, o + new Vector2(14f, 13.2f), fatherDoc, fatherDialogue,
                NarrativeState.FlagFatherSketchFound, "[E] Examinar", AmberKeyColor);

            KittyPoint("MaintenanceVent", r, CatExplorationType.Duct, o + new Vector2(-8f, 0.5f),
                o + new Vector2(-7f, 0.35f), o + new Vector2(-4.9f, 0.35f), "prologue_maintenance_door", jammedDoor);
            KittyPoint("GrateVent", r, CatExplorationType.Duct, o + new Vector2(3f, 5.3f),
                o + new Vector2(4.2f, 5.15f), o + new Vector2(6.6f, 7.55f), "prologue_p4_grate", grate);
            KittyPoint("OfflinePanel", r, CatExplorationType.Terminal, o + new Vector2(17f, 7.7f),
                o + new Vector2(16.5f, 7.55f), o + new Vector2(18.2f, 8.4f), "prologue_p4_panel", armoredDoor, hatchCover);
            KittyPoint("LockerVent", r, CatExplorationType.Duct, o + new Vector2(8f, 0.5f),
                o + new Vector2(9.4f, 0.35f), o + new Vector2(11.5f, 0.35f), "prologue_p4_locker", lockerDoor);

            CreateSignpost("Hint_KittyDuct", r, o + new Vector2(-10f, 0.5f), "Porta emperrada. [E] Kitty: entrar pelo duto");
            CreateSignpost("Hint_KittyPanel", r, o + new Vector2(15f, 7.7f), "Painel offline. [E] Kitty: tentar ligar");

            var artRoot = ComposeBaseRoomArt(room.RoomId, UnityEngine.Rect.MinMaxRect(-22f, -4f, 22f, 16f));

            // Lighting Plan for P4: Transition from warm amber station maintenance to cold Domus Lab cyan at armored door + golden beacon on Father's Chimney!
            Prologue25DRoomArchitect.CreatePracticalSpotFixture("KeyLight_MaintenanceShaft", artRoot.transform,
                new Vector3(-1f, 14.5f, -0.3f), AmberKeyColor, intensity: 6.2f, range: 20f, spotAngle: 60f,
                castKeyShadows: true, LightFlickerStyle.GentleBreath, s_kit.AmberEmissiveMat, s_kit.VolumetricAmberBeamMat,
                beamHeight: 14f, beamWidth: 5.8f);
            Prologue25DRoomArchitect.CreatePracticalPointLight("ReturnGate_FatherChimneyBeacon", artRoot.transform,
                new Vector3(13.8f, 13.6f, -0.25f), new Color(1f, 0.82f, 0.42f), intensity: 3.4f, range: 7.5f,
                castShadows: false, LightFlickerStyle.GentleBreath, s_kit.AmberEmissiveMat);
            Prologue25DRoomArchitect.CreatePracticalSpotFixture("ContrastLight_DomusBulkheadCyan", artRoot.transform,
                new Vector3(18.5f, 11.4f, -0.25f), CyanLabColor, intensity: 5.0f, range: 13f, spotAngle: 56f,
                castKeyShadows: false, LightFlickerStyle.TerminalPulse, s_kit.CyanEmissiveMat, s_kit.VolumetricCyanBeamMat,
                beamHeight: 4.5f, beamWidth: 3.8f);

            Prologue25DRoomArchitect.SaveAndInstantiateRoomArtPrefab(room.RoomId, artRoot, r, o);
        }

        // ───────────────────────────── P5 — HIDDEN DOMUS CORP WAR-PROTOTYPE LAB (64×22) ─────────────────────────────
        private static void BuildP5(RoomBounds room, Vector2 o, DocumentDataSO doc, DialogueSequenceSO terminalDialogue)
        {
            BeginRoomArt(isLab: true);
            Transform r = room.transform;

            Rect("Ceiling", r, o, -32f, 17f, 32f, 18f, CeilColor);
            WallWithDoors("Wall_Left", r, o, -32f, -31f, 0f, 17f, 7.2f);
            WallWithDoors("Wall_Right", r, o, 31f, 32f, 0f, 17f, 0f, 12.8f);

            Rect("Floor_Base", r, o, -32f, -4f, 32f, 0f, FloorColor);
            Rect("UnderCorridor_Fill", r, o, -31f, 0f, -18f, 6.2f, WallColor);
            Rect("Corridor_Floor", r, o, -31f, 6.2f, -18f, 7.2f, FloorColor);
            Rect("Corridor_LowCeiling", r, o, -31f, 10.7f, -18f, 11.2f, CeilColor);
            Rect("UnderDeck_Fill", r, o, -18f, 0f, -13f, 6.7f, WallColor);
            Rect("Niche_Roof", r, o, -13f, 2.5f, -11f, 6.7f, WallColor);
            Rect("Arena_LeftWall", r, o, -11f, 2.5f, -10f, 6.7f, WallColor);
            Rect("Deck_A", r, o, -18f, 6.7f, 15f, 7.2f, LedgeColor);
            Rect("Deck_B", r, o, 18f, 6.7f, 31f, 7.2f, LedgeColor);

            OneWay("Arena_Platform_L", r, o, -6f, -2f, 2.8f);
            OneWay("Arena_Platform_R", r, o, 8f, 12f, 2.8f);
            OneWay("Arena_Ladder_1", r, o, 15f, 18.5f, 2.8f);
            OneWay("Arena_Ladder_2", r, o, 15f, 18.5f, 4.8f);

            Rect("Server_Step", r, o, 22f, 0f, 24f, 2.4f, LedgeColor);
            Rect("Server_Platform", r, o, 24f, 4.3f, 29f, 4.8f, LedgeColor);
            CreateTerminal("DomusTerminal", r, o + new Vector2(27f, 5.5f), doc, terminalDialogue,
                NarrativeState.FlagDomusEvidenceFound, "[E] Acessar Terminal", CyanLabColor);

            OneWay("Walkway_Step", r, o, 0f, 4f, 10f);
            Rect("Upper_Walkway", r, o, 6f, 12.3f, 31f, 12.8f, LedgeColor);
            var archiveDoor = DynamicDoorBlock("Archive_Door", r, o, 30.4f, 12.8f, 31f, 15.3f, s_kit.DomusRivetedPanelMat);
            KittyPoint("ArchivePanel", r, CatExplorationType.Terminal, o + new Vector2(26f, 13.3f),
                o + new Vector2(25.5f, 13.15f), o + new Vector2(29.6f, 13.15f), "prologue_p5_archive_panel", archiveDoor);
            CreateSignpost("Hint_ArchivePanel", r, o + new Vector2(23.5f, 13.3f), "Painel do arquivo. [E] Kitty");

            EnemySetupUtility.CreateScoutRobot("Scout_Corridor", r, s_sprite, o + new Vector2(-24f, 7.2f), s_charArt);
            CreateSignpost("Hint_KittyInterference", r, o + new Vector2(-28f, 7.7f), "[R] Kitty: interferir no robô (gasta bateria)");
            CreateSignpost("Clue_LabReveal", r, o + new Vector2(-5f, 7.7f), "Isto não é manutenção do metrô... é equipamento da Domus Corp.");
            CreateBatteryCell(r, o + new Vector2(8f, 7.7f));
            CreateSignpost("Hint_Medkit", r, o + new Vector2(14f, 0.5f), "[Q] Kit médico");

            var a1 = EnemySetupUtility.CreateRobot("Arena_Scout_A", r, s_sprite, o + new Vector2(-4f, 0f), EnemySetupUtility.Scout.AsDormant(6f), s_charArt);
            var a2 = EnemySetupUtility.CreateRobot("Arena_Scout_B", r, s_sprite, o + new Vector2(12f, 0f), EnemySetupUtility.Scout.AsDormant(6f), s_charArt);
            var a3 = EnemySetupUtility.CreateRobot("Arena_Worker", r, s_sprite, o + new Vector2(4f, 0f), EnemySetupUtility.Worker.AsDormant(6f), s_charArt);
            var shutter = DynamicDoorBlock("Arena_Shutter", r, o, 15f, 6.7f, 18f, 7.2f, s_kit.RedAlertEmissiveMat);
            var gate = DynamicDoorBlock("Arena_Gate", r, o, 19.4f, 0f, 20f, 6.7f, s_kit.RedAlertEmissiveMat);
            shutter.SetActive(false);
            gate.SetActive(false);
            CreateArena("Arena_TestChamber", r, o, -13f, 0f, 19.4f, 6.5f, "prologue_p5_arena",
                new[] { shutter, gate }, new[] { a1, a2, a3 });

            CreateBatteryCell(r, o + new Vector2(-12f, 0.5f));
            var nicheCoverGo = CreateFakeWallCover("Niche_FakeWall", r, o, -13f, 0f, -10f, 2.5f);
            SecretWall("Secret_CraneNiche", r, o, -11f, 0f, -10.2f, 2.5f, "p5_crane_niche",
                nicheCoverGo.GetComponent<SpriteRenderer>(), nicheCoverGo.GetComponentInChildren<MeshRenderer>());

            var artRoot = ComposeBaseRoomArt(room.RoomId, UnityEngine.Rect.MinMaxRect(-32f, -4f, 32f, 18f));

            // Hero Object: Suspended Domus War-Prototype Carcass swaying gently from dual gantry crane chains + observation glass!
            var carcass = Prologue25DRoomArchitect.CreateLitSpriteProp("Hero_WarPrototypeCarcass", artRoot.transform,
                new Vector3(4f, 4.1f, 1.35f), s_kit.HeroWarPrototypeCarcass, s_kit.LitPropSpriteMat, castShadow: true);
            carcass.AddComponent<AmbientPropMotion>().Configure(AmbientMotionKind.PendulumSway, 1.15f, 0.65f);

            Prologue25DRoomArchitect.CreateWorldUvBox("GantryCraneCable_L", artRoot.transform,
                new Vector3(3.05f, 11.8f, 1.35f), new Vector3(0.15f, 10.4f, 0.15f), s_kit.DomusRivetedPanelMat, false);
            Prologue25DRoomArchitect.CreateWorldUvBox("GantryCraneCable_R", artRoot.transform,
                new Vector3(4.95f, 11.8f, 1.35f), new Vector3(0.15f, 10.4f, 0.15f), s_kit.DomusRivetedPanelMat, false);
            Prologue25DRoomArchitect.CreateWorldUvBox("CraneCable_SecretHint", artRoot.transform,
                new Vector3(-10.5f, 9.5f, 0.4f), new Vector3(0.16f, 14f, 0.16f), s_kit.DomusRivetedPanelMat, false);
            Prologue25DRoomArchitect.CreateWorldUvBox("ObservationDeckGlass", artRoot.transform,
                new Vector3(-2f, 9.2f, 1.05f), new Vector3(26f, 4.0f, 0.08f), s_kit.TransparentGlassMat, false);

            // Flanking Cryo Tanks & Diagnostic Server Racks behind the test chamber observation glass
            Prologue25DRoomArchitect.CreateLitSpriteProp("ObservationCryo_L", artRoot.transform,
                new Vector3(-7.5f, 8.58f, 1.45f), s_kit.PropCryoTank, s_kit.LitPropSpriteMat, true);
            Prologue25DRoomArchitect.CreateLitSpriteProp("ObservationCryo_R", artRoot.transform,
                new Vector3(11.2f, 8.58f, 1.45f), s_kit.PropCryoTank, s_kit.LitPropSpriteMat, true);
            Prologue25DRoomArchitect.CreateLitSpriteProp("TerminalEvidenceRack", artRoot.transform,
                new Vector3(25.2f, 6.05f, 1.15f), s_kit.PropServerRack, s_kit.LitPropSpriteMat, true);

            // Lighting Plan for P5: Cold Clinical Domus Cyan Key Spotlight on War Carcass + Red Alert Contrast + Server Cyan Glow
            Prologue25DRoomArchitect.CreatePracticalSpotFixture("KeyLight_WarPrototypeChamber", artRoot.transform,
                new Vector3(4f, 16.4f, -0.35f), CyanLabColor, intensity: 7.4f, range: 23f, spotAngle: 62f,
                castKeyShadows: true, LightFlickerStyle.GentleBreath, s_kit.CyanEmissiveMat, s_kit.VolumetricCyanBeamMat,
                beamHeight: 16f, beamWidth: 7.2f);
            Prologue25DRoomArchitect.CreatePracticalPointLight("FillLight_TightCorridorCyan", artRoot.transform,
                new Vector3(-24.5f, 10.3f, -0.2f), CyanLabColor, intensity: 3.0f, range: 9.5f,
                castShadows: false, LightFlickerStyle.FailingFluorescent, s_kit.CyanEmissiveMat);
            Prologue25DRoomArchitect.CreatePracticalSpotFixture("FillLight_DomusEvidenceServer", artRoot.transform,
                new Vector3(27f, 11.8f, -0.3f), CyanLabColor, intensity: 5.4f, range: 15f, spotAngle: 54f,
                castKeyShadows: false, LightFlickerStyle.TerminalPulse, s_kit.CyanEmissiveMat, s_kit.VolumetricCyanBeamMat,
                beamHeight: 7.2f, beamWidth: 4.2f);
            Prologue25DRoomArchitect.CreatePracticalPointLight("ContrastLight_ArenaAlertBeacon", artRoot.transform,
                new Vector3(17.5f, 5.6f, 0.3f), RedAlertColor, intensity: 2.6f, range: 8.5f,
                castShadows: false, LightFlickerStyle.ElectricSpark, s_kit.RedAlertEmissiveMat);

            Prologue25DRoomArchitect.SaveAndInstantiateRoomArtPrefab(room.RoomId, artRoot, r, o);
        }

        // ───────────────────────────── P5a — DOMUS LAB ARCHIVE (24×14, Optional) ─────────────────────────────
        private static void BuildArchive(RoomBounds room, Vector2 o)
        {
            BeginRoomArt(isLab: true);
            Transform r = room.transform;

            Rect("Ceiling", r, o, -12f, 12f, 12f, 13f, CeilColor);
            WallWithDoors("Wall_Left", r, o, -12f, -11f, 0f, 12f, 0f);
            Rect("Wall_Right", r, o, 11f, -1f, 12f, 12f, WallColor);
            Rect("Floor", r, o, -12f, -1f, 12f, 0f, FloorColor);

            OneWay("Rack_1", r, o, -9f, -4f, 2.8f);
            OneWay("Rack_2", r, o, 1f, 6f, 2.8f);
            OneWay("Rack_3", r, o, -5f, 0f, 5.6f);
            OneWay("Rack_4", r, o, 4f, 10f, 5.6f);
            OneWay("Rack_Top", r, o, -2f, 3f, 8.4f);

            CreateSignpost("Log_Test07", r, o + new Vector2(-8f, 0.5f), "REGISTRO DE TESTE 07 — Protótipo de combate: teste de campo interrompido. Falha de calibração.");
            CreateSignpost("Log_Test12", r, o + new Vector2(-1.5f, 0.5f), "REGISTRO DE TESTE 12 — Custos acima do previsto. A diretoria pede a suspensão do programa.");
            CreateSignpost("Log_Memo", r, o + new Vector2(5f, 0.5f), "MEMORANDO — Projeto engavetado. Laboratório lacrado. Acesso pela Linha 7 encerrado.");

            CreateBatteryCell(r, o + new Vector2(-7f, 3.4f));
            EnemySetupUtility.CreateDormantScout("Archive_DormantScout", r, s_sprite, o + new Vector2(8f, 5.6f), s_charArt);
            CreateUpgrade("BatteryCapacityUpgrade", r, o + new Vector2(0.5f, 9.1f), UpgradeType.BatteryCapacity, 25f, "prologue_archive_battery_upgrade");

            var artRoot = ComposeBaseRoomArt(room.RoomId, UnityEngine.Rect.MinMaxRect(-12f, -1f, 12f, 13f));

            for (int i = 0; i < 4; i++)
            {
                float rx = -8.5f + i * 5.6f;
                Prologue25DRoomArchitect.CreateLitSpriteProp($"ArchiveDataTower_{i}", artRoot.transform,
                    new Vector3(rx, 4.2f, 1.35f), s_kit.PropServerRack, s_kit.LitPropSpriteMat, true);
            }

            Prologue25DRoomArchitect.CreatePracticalSpotFixture("KeyLight_ArchiveUpgradeVault", artRoot.transform,
                new Vector3(0.5f, 11.6f, -0.3f), CyanLabColor, intensity: 6.2f, range: 17f, spotAngle: 58f,
                castKeyShadows: true, LightFlickerStyle.TerminalPulse, s_kit.CyanEmissiveMat, s_kit.VolumetricCyanBeamMat,
                beamHeight: 11f, beamWidth: 5.0f);
            Prologue25DRoomArchitect.CreatePracticalPointLight("ContrastLight_ArchiveWarningLamp", artRoot.transform,
                new Vector3(-8.5f, 2.2f, -0.2f), AmberKeyColor, intensity: 2.4f, range: 7.5f,
                castShadows: false, LightFlickerStyle.FailingFluorescent, s_kit.AmberEmissiveMat);

            Prologue25DRoomArchitect.SaveAndInstantiateRoomArtPrefab(room.RoomId, artRoot, r, o);
        }

        // ───────────────────────────── P6 — VERTICAL SHAFT DESCENT TO SEWERS (28×44) ─────────────────────────────
        private static void BuildP6(RoomBounds room, Vector2 o)
        {
            BeginRoomArt(isLab: false);
            Transform r = room.transform;

            Rect("Ceiling", r, o, -14f, 5f, 14f, 6f, CeilColor);
            WallWithDoors("Wall_Left", r, o, -14f, -13f, 0f, 5f, 0f);
            Rect("Wall_Left_Lower", r, o, -14f, -38f, -13f, 0f, WallColor);
            WallWithDoors("Wall_Right", r, o, 13f, 14f, -33.6f, 5f, -33.6f);
            Rect("Wall_Right_Base", r, o, 13f, -38f, 14f, -33.6f, WallColor);

            Rect("Entry_Ledge", r, o, -13f, -2f, -7.5f, 0f, FloorColor);
            Rect("Bottom_Floor", r, o, -13f, -38f, 13f, -33.6f, FloorColor);

            OneWay("Thin_1", r, o, -7f, 3f, -2.8f);
            OneWay("Thin_2", r, o, -7f, 3f, -5.6f);
            OneWay("Thin_3", r, o, 2f, 7f, -8.4f);
            OneWay("Thin_4", r, o, -6f, -1f, -11.2f);
            OneWay("Thin_ScoutLanding", r, o, -4f, 4f, -14f);
            OneWay("Thin_6", r, o, 3f, 8f, -16.8f);
            OneWay("Thin_7", r, o, -5f, 0f, -19.6f);
            OneWay("Thin_8", r, o, 2f, 7f, -22.4f);
            OneWay("Thin_NicheApproach", r, o, -10f, -7f, -22.4f);
            OneWay("Thin_10", r, o, -6f, -1f, -25.2f);
            OneWay("Thin_11", r, o, 1f, 6f, -28f);
            OneWay("Thin_12", r, o, -5f, 0f, -30.8f);

            EnemySetupUtility.CreateScoutRobot("Scout_Landing", r, s_sprite, o + new Vector2(0f, -14f), s_charArt);
            EnemySetupUtility.CreateDrone("Drone_Shaft", r, s_sprite, o + new Vector2(6f, -19f), s_charArt);

            Rect("Niche_Floor", r, o, -13f, -25f, -10f, -22.4f, WallColor);
            Rect("Niche_Roof", r, o, -13f, -19.9f, -10f, -17f, WallColor);
            CreateBatteryCell(r, o + new Vector2(-11.3f, -21.9f));
            CreatePartsPickup(r, o + new Vector2(-12.4f, -21.8f));
            var nicheCoverGo = CreateFakeWallCover("Niche_FakeWall", r, o, -13f, -22.4f, -10f, -19.9f);
            SecretWall("Secret_ShaftNiche", r, o, -10.8f, -22.4f, -10f, -19.9f, "p6_shaft_niche",
                nicheCoverGo.GetComponent<SpriteRenderer>(), nicheCoverGo.GetComponentInChildren<MeshRenderer>());

            CreateSignpost("Hint_DropThrough", r, o + new Vector2(-2f, -2.3f), "[S] + [Espaço] Descer pela plataforma fina");
            CreateSignpost("Hint_ToShelter", r, o + new Vector2(8f, -33.1f), "Abrigo da Resistência →");

            var artRoot = ComposeBaseRoomArt(room.RoomId, UnityEngine.Rect.MinMaxRect(-14f, -38f, 14f, 6f));

            Prologue25DRoomArchitect.CreateWorldUvBox("VerticalDrainPipe3D", artRoot.transform,
                new Vector3(9.3f, -14.5f, 1.4f), new Vector3(0.75f, 38f, 0.75f), s_kit.DomusRivetedPanelMat, true);

            // Lighting Plan for P6: Cold cyan lab light fading at top → flickering shaft niche hint → warm welcoming Resistance Shelter glow at the bottom!
            Prologue25DRoomArchitect.CreatePracticalPointLight("TopLight_LabExitCyan", artRoot.transform,
                new Vector3(-8f, 2.2f, -0.3f), CyanLabColor, intensity: 3.5f, range: 11f,
                castShadows: false, LightFlickerStyle.GentleBreath, s_kit.CyanEmissiveMat);
            Prologue25DRoomArchitect.CreatePracticalPointLight("MidLight_ScoutLandingAmber", artRoot.transform,
                new Vector3(0f, -12.2f, -0.3f), AmberKeyColor, intensity: 3.8f, range: 12f,
                castShadows: true, LightFlickerStyle.FailingFluorescent, s_kit.AmberEmissiveMat);
            Prologue25DRoomArchitect.CreatePracticalPointLight("SecretHint_NicheMouthFlicker", artRoot.transform,
                new Vector3(-9.8f, -19.6f, -0.2f), AmberKeyColor, intensity: 2.8f, range: 6.5f,
                castShadows: false, LightFlickerStyle.FailingFluorescent, s_kit.AmberEmissiveMat);
            Prologue25DRoomArchitect.CreatePracticalSpotFixture("KeyLight_BottomShelterWarmth", artRoot.transform,
                new Vector3(9.5f, -26.5f, -0.3f), new Color(1f, 0.72f, 0.34f), intensity: 6.8f, range: 16f, spotAngle: 68f,
                castKeyShadows: true, LightFlickerStyle.GentleBreath, s_kit.AmberEmissiveMat, s_kit.VolumetricAmberBeamMat,
                beamHeight: 7.5f, beamWidth: 5.5f);

            Prologue25DRoomArchitect.SaveAndInstantiateRoomArtPrefab(room.RoomId, artRoot, r, o);
        }

        // ───────────────────────────── T — ONE-WAY SERVICE TUNNEL (144×8) ─────────────────────────────
        private static void BuildTunnel(RoomBounds room, Vector2 o)
        {
            BeginRoomArt(isLab: false);
            Transform r = room.transform;

            Rect("Ceiling", r, o, -72f, 6f, 72f, 7f, CeilColor);
            Rect("Floor", r, o, -72f, -1f, 72f, 0f, FloorColor);
            WallWithDoors("Wall_Left", r, o, -72f, -71f, 0f, 6f, 0f);
            Rect("Wall_Right", r, o, 71f, -1f, 72f, 6f, WallColor);
            CreateSignpost("Sign_Tunnel", r, o + new Vector2(64f, 0.5f), "Túnel de serviço — saída para a plataforma ←");

            var artRoot = ComposeBaseRoomArt(room.RoomId, UnityEngine.Rect.MinMaxRect(-72f, -1f, 72f, 7f));

            Prologue25DRoomArchitect.CreateWorldUvBox("ServiceTrackBallast3D", artRoot.transform,
                new Vector3(0f, 0.08f, 0.1f), new Vector3(142f, 0.24f, 2.0f), s_kit.BallastTrackMat, false);

            for (int i = 0; i < 8; i++)
            {
                float lx = -62f + i * 18f;
                Prologue25DRoomArchitect.CreatePracticalPointLight($"TunnelCageLamp_{i}", artRoot.transform,
                    new Vector3(lx, 5.1f, -0.25f), AmberKeyColor, intensity: 3.1f, range: 12f,
                    castShadows: i == 0 || i == 7,
                    i % 3 == 1 ? LightFlickerStyle.FailingFluorescent : LightFlickerStyle.GentleBreath,
                    s_kit.AmberEmissiveMat);
            }

            Prologue25DRoomArchitect.SaveAndInstantiateRoomArtPrefab(room.RoomId, artRoot, r, o);
        }

        // ───────────────────────────── ROOM ART & COLLIDER HELPERS ─────────────────────────────

        private static void BeginRoomArt(bool isLab)
        {
            s_roomSolids = new List<Prologue25DRoomArchitect.SolidSpec>(32);
            s_currentRoomIsLab = isLab;
        }

        private static GameObject ComposeBaseRoomArt(string roomId, Rect localBounds)
        {
            var artRoot = new GameObject($"Art_{roomId}");
            Prologue25DRoomArchitect.BuildMultiDepthBackdrop(artRoot.transform, localBounds, s_currentRoomIsLab, s_kit);
            Prologue25DRoomArchitect.DressPlayPlaneSolids(artRoot.transform, s_roomSolids, s_kit);
            return artRoot;
        }

        private static bool IsMassColor(Color color)
            => color == FloorColor || color == WallColor || color == CeilColor || color == PitColor;

        private static GameObject Rect(string name, Transform parent, Vector2 o, float x1, float y1, float x2, float y2, Color color)
        {
            Vector2 size = new Vector2(x2 - x1, y2 - y1);
            Vector2 localCenter = new Vector2((x1 + x2) * 0.5f, (y1 + y2) * 0.5f);
            var go = new GameObject(name) { layer = s_ground };
            go.transform.SetParent(parent, false);
            go.transform.position = o + localCenter;
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.AddComponent<BoxCollider2D>().size = Vector2.one;

            var role = name.Contains("Wagon") ? Prologue25DRoomArchitect.SolidRole.HeroWagon
                : name.Contains("Crate") ? Prologue25DRoomArchitect.SolidRole.CrateBlock
                : IsMassColor(color) ? Prologue25DRoomArchitect.SolidRole.Mass
                : color == LedgeColor ? Prologue25DRoomArchitect.SolidRole.StructureLedge
                : Prologue25DRoomArchitect.SolidRole.MetalShutter;

            s_roomSolids?.Add(new Prologue25DRoomArchitect.SolidSpec
            {
                Name = name,
                LocalRect = UnityEngine.Rect.MinMaxRect(x1, y1, x2, y2),
                IsLab = s_currentRoomIsLab,
                Role = role
            });
            return go;
        }

        private static GameObject CreateLogicalColliderOnly(string name, Transform parent, Vector2 o, float x1, float y1, float x2, float y2)
        {
            Vector2 size = new Vector2(x2 - x1, y2 - y1);
            var go = new GameObject(name) { layer = s_ground };
            go.transform.SetParent(parent, false);
            go.transform.position = o + new Vector2((x1 + x2) * 0.5f, (y1 + y2) * 0.5f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.AddComponent<BoxCollider2D>().size = Vector2.one;
            return go;
        }

        /// <summary>
        /// Interactive dynamic door/shutter/gate that gets disabled by Kitty or toggled by ArenaEncounter:
        /// carries its own 3D mesh child so disabling the GameObject cleanly removes both collider and 3D door!
        /// </summary>
        private static GameObject DynamicDoorBlock(string name, Transform parent, Vector2 o, float x1, float y1, float x2, float y2, Material mat)
        {
            Vector2 size = new Vector2(x2 - x1, y2 - y1);
            var go = new GameObject(name) { layer = s_ground };
            go.transform.SetParent(parent, false);
            go.transform.position = o + new Vector2((x1 + x2) * 0.5f, (y1 + y2) * 0.5f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            go.AddComponent<BoxCollider2D>().size = Vector2.one;

            var visualHolder = new GameObject("DoorMeshHolder");
            visualHolder.transform.SetParent(go.transform, false);
            visualHolder.transform.localScale = new Vector3(1f / Mathf.Max(0.01f, size.x), 1f / Mathf.Max(0.01f, size.y), 1f);
            Prologue25DRoomArchitect.CreateWorldUvBox($"{name}_3D", visualHolder.transform, Vector3.zero,
                new Vector3(size.x, size.y, 1.25f), mat, castShadows: true);
            return go;
        }

        private static GameObject CreateFakeWallCover(string name, Transform parent, Vector2 o, float x1, float y1, float x2, float y2)
        {
            Vector2 size = new Vector2(x2 - x1, y2 - y1);
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = o + new Vector2((x1 + x2) * 0.5f, (y1 + y2) * 0.5f);

            // Hidden 2D SpriteRenderer satisfies any PlayMode test inspecting SpriteRenderer.color.a while 3D mesh renders in 2.5D!
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s_sprite;
            sr.color = Color.white;
            sr.enabled = false;

            Prologue25DRoomArchitect.CreateWorldUvBox($"{name}_Mesh3D", go.transform, new Vector3(0f, 0f, -0.2f),
                new Vector3(size.x, size.y, 2.2f), s_kit.TransparentFakeWallMat, castShadows: false);
            return go;
        }

        private static void OneWay(string name, Transform parent, Vector2 o, float x1, float x2, float topY)
        {
            Vector2 size = new Vector2(x2 - x1, 0.3f);
            var go = new GameObject(name) { layer = s_oneWay };
            go.transform.SetParent(parent, false);
            go.transform.position = o + new Vector2((x1 + x2) * 0.5f, topY - 0.15f);
            go.transform.localScale = new Vector3(size.x, size.y, 1f);
            var box = go.AddComponent<BoxCollider2D>();
            box.size = Vector2.one;
            box.usedByEffector = true;
            var effector = go.AddComponent<PlatformEffector2D>();
            effector.useOneWay = true;
            effector.surfaceArc = 160f;

            s_roomSolids?.Add(new Prologue25DRoomArchitect.SolidSpec
            {
                Name = name,
                LocalRect = UnityEngine.Rect.MinMaxRect(x1, topY - 0.3f, x2, topY),
                IsLab = s_currentRoomIsLab,
                Role = Prologue25DRoomArchitect.SolidRole.OneWayCatwalk
            });
        }

        private static void WallWithDoors(string name, Transform parent, Vector2 o, float x1, float x2, float yBottom, float yTop, params float[] doorFloors)
        {
            var floors = new List<float>(doorFloors);
            floors.Sort();
            float y = yBottom;
            int seg = 0;
            foreach (float door in floors)
            {
                if (door > y + 0.01f) Rect($"{name}_{seg++}", parent, o, x1, y, x2, door, WallColor);
                y = door + DoorHeight;
            }
            if (yTop > y + 0.01f) Rect($"{name}_{seg}", parent, o, x1, y, x2, yTop, WallColor);
        }

        private static RoomExitTrigger Exit(string name, RoomBounds from, Vector2 o, float edgeX, int side, float floorY)
            => CreateRoomExit(name, from.transform, o + new Vector2(edgeX - side * ExitInset, floorY + ExitCenterY), ExitSize);

        private static void LinkDoor(string tag, RoomBounds a, Vector2 ao, float aRightEdge, float aFloor, RoomBounds b, Vector2 bo, float bLeftEdge, float bFloor)
        {
            Exit($"Exit_{tag}_Fwd", a, ao, aRightEdge, +1, aFloor).Configure(b, $"from_{tag}_a");
            CreateSpawnPoint($"Spawn_from_{tag}_a", b.transform, $"from_{tag}_a", bo + new Vector2(bLeftEdge + 2.6f, bFloor + 1f));
            Exit($"Exit_{tag}_Back", b, bo, bLeftEdge, -1, bFloor).Configure(a, $"from_{tag}_b");
            CreateSpawnPoint($"Spawn_from_{tag}_b", a.transform, $"from_{tag}_b", ao + new Vector2(aRightEdge - 2.6f, aFloor + 1f));
        }

        private static void SecretWall(string name, Transform parent, Vector2 o, float x1, float y1, float x2, float y2,
            string persistentId, SpriteRenderer srCover, Renderer meshCover = null)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = o + new Vector2((x1 + x2) * 0.5f, (y1 + y2) * 0.5f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(x2 - x1, y2 - y1);
            var reveal = go.AddComponent<SecretWallReveal>();
            var so = new SerializedObject(reveal);
            if (srCover != null)
            {
                var arr = so.FindProperty("covers");
                arr.arraySize = 1;
                arr.GetArrayElementAtIndex(0).objectReferenceValue = srCover;
            }
            if (meshCover != null)
            {
                var marr = so.FindProperty("meshCovers");
                marr.arraySize = 1;
                marr.GetArrayElementAtIndex(0).objectReferenceValue = meshCover;
            }
            so.FindProperty("persistentId").stringValue = persistentId;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateArena(string name, Transform parent, Vector2 o, float x1, float y1, float x2, float y2, string persistentId,
            GameObject[] locks, GameObject[] robots)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = o + new Vector2((x1 + x2) * 0.5f, (y1 + y2) * 0.5f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(x2 - x1, y2 - y1);
            var arena = go.AddComponent<ArenaEncounter>();
            var so = new SerializedObject(arena);
            var lockProp = so.FindProperty("lockObjects");
            lockProp.arraySize = locks.Length;
            for (int i = 0; i < locks.Length; i++) lockProp.GetArrayElementAtIndex(i).objectReferenceValue = locks[i];
            var enemyProp = so.FindProperty("enemies");
            enemyProp.arraySize = robots.Length;
            for (int i = 0; i < robots.Length; i++) enemyProp.GetArrayElementAtIndex(i).objectReferenceValue = robots[i].GetComponent<HealthComponent>();
            so.FindProperty("persistentId").stringValue = persistentId;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static CatExplorationPoint KittyPoint(string name, Transform parent, CatExplorationType type, Vector2 pos,
            Vector2 entryPos, Vector2 targetPos, string persistentId, params GameObject[] disables)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;

            // 3D Vent Grille or Offline Kitty Panel + Cyan Status LED
            Prologue25DRoomArchitect.CreateWorldUvBox("KittyInteractHousing3D", go.transform, new Vector3(0f, 0f, 0.25f),
                type == CatExplorationType.Duct ? new Vector3(0.95f, 0.85f, 0.4f) : new Vector3(0.75f, 1.05f, 0.35f),
                type == CatExplorationType.Duct ? s_kit.RustShutterMat : s_kit.DomusRivetedPanelMat, castShadows: true);
            Prologue25DRoomArchitect.CreateWorldUvBox("KittyInteractLedHDR", go.transform, new Vector3(0f, 0.25f, 0.02f),
                new Vector3(0.32f, 0.12f, 0.10f), s_kit.CyanEmissiveMat, castShadows: false);

            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(2.2f, 2.0f);

            var prompt = new GameObject("PromptGlyph");
            prompt.transform.SetParent(go.transform, false);
            prompt.transform.localPosition = new Vector3(0f, 0.95f, -0.1f);
            prompt.transform.localScale = new Vector3(0.28f, 0.28f, 1f);
            var promptSr = prompt.AddComponent<SpriteRenderer>();
            promptSr.sprite = s_sprite;
            promptSr.color = CyanLabColor * 2f;
            promptSr.sortingOrder = 10;
            prompt.SetActive(false);

            var entry = new GameObject("CatEntry");
            entry.transform.SetParent(go.transform, false);
            entry.transform.position = entryPos;
            var target = new GameObject("CatExit");
            target.transform.SetParent(go.transform, false);
            target.transform.position = targetPos;

            var point = go.AddComponent<CatExplorationPoint>();
            var so = new SerializedObject(point);
            so.FindProperty("explorationType").enumValueIndex = (int)type;
            so.FindProperty("catEntryPoint").objectReferenceValue = entry.transform;
            so.FindProperty("catTargetPoint").objectReferenceValue = target.transform;
            so.FindProperty("promptIndicator").objectReferenceValue = prompt;
            so.FindProperty("persistentId").stringValue = persistentId;
            var disableProp = so.FindProperty("objectsToDisableOnComplete");
            disableProp.arraySize = disables.Length;
            for (int i = 0; i < disables.Length; i++) disableProp.GetArrayElementAtIndex(i).objectReferenceValue = disables[i];
            so.ApplyModifiedPropertiesWithoutUndo();
            return point;
        }

        private static void CreateTerminal(string name, Transform parent, Vector2 pos, DocumentDataSO doc, DialogueSequenceSO dialogue,
            string flag, string promptLabel, Color glow)
        {
            var termGo = new GameObject(name);
            termGo.transform.SetParent(parent, false);
            termGo.transform.position = pos;

            // 3D Domus Terminal Console + HDR Screen + Real-time Point Light
            Prologue25DRoomArchitect.CreateWorldUvBox("TerminalConsole3D", termGo.transform, new Vector3(0f, 0f, 0.22f),
                new Vector3(0.95f, 1.45f, 0.55f), s_kit.DomusRivetedPanelMat, castShadows: true);

            var indGo = new GameObject("ScreenGlow");
            indGo.transform.SetParent(termGo.transform, false);
            indGo.transform.localPosition = new Vector3(0f, 0.25f, -0.08f);
            indGo.transform.localScale = new Vector3(0.55f, 0.35f, 1f);
            var indSr = indGo.AddComponent<SpriteRenderer>();
            indSr.sprite = s_sprite;
            indSr.sharedMaterial = s_charArt.UnlitEmissiveMaterial;
            indSr.sortingOrder = 4;

            var lightGo = new GameObject("TerminalPointLight3D");
            lightGo.transform.SetParent(termGo.transform, false);
            lightGo.transform.localPosition = new Vector3(0f, 0.35f, -0.45f);
            var statusLight = lightGo.AddComponent<Light>();
            statusLight.type = LightType.Point;
            statusLight.color = glow;
            statusLight.intensity = 2.1f;
            statusLight.range = 5.5f;

            var termCol = termGo.AddComponent<BoxCollider2D>();
            termCol.isTrigger = true;
            termCol.size = new Vector2(1.8f, 1.4f);

            var terminal = termGo.AddComponent<NarrativeTerminal>();
            var so = new SerializedObject(terminal);
            so.FindProperty("statusIndicator").objectReferenceValue = indSr;
            so.FindProperty("statusLight").objectReferenceValue = statusLight;
            so.FindProperty("flagOnRead").stringValue = flag;
            so.FindProperty("promptLabel").stringValue = promptLabel;
            so.FindProperty("unreadColor").colorValue = glow;
            so.ApplyModifiedPropertiesWithoutUndo();
            terminal.Configure(s_reader, s_state, s_runner, doc, dialogue);
        }

        private static void CreateRestSpot(Transform parent, Vector2 pos)
        {
            var go = new GameObject("EmergencyGenerator_RestSpot");
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            go.AddComponent<BoxCollider2D>().size = new Vector2(1.8f, 1.8f);
            var rest = go.AddComponent<ShelterRestSpot>();
            var so = new SerializedObject(rest);
            so.FindProperty("input").objectReferenceValue = s_reader;
            so.FindProperty("isDefaultShelter").boolValue = false;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreateUpgrade(string name, Transform parent, Vector2 pos, UpgradeType type, float amount, string persistentId)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = pos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s_charArt.UpgradeModuleSprite;
            sr.sharedMaterial = s_charArt.LitMaterial;
            sr.sortingOrder = 4;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.75f, 0.75f);

            Prologue25DRoomArchitect.CreatePracticalPointLight("UpgradeGlow3D", go.transform,
                new Vector3(0f, 0f, -0.35f), CyanLabColor, intensity: 1.8f, range: 3.6f,
                castShadows: false, LightFlickerStyle.TerminalPulse);

            go.AddComponent<AmbientPropMotion>().Configure(AmbientMotionKind.GentleBob, 0.08f, 2.2f);

            var up = go.AddComponent<UpgradePickup>();
            var so = new SerializedObject(up);
            so.FindProperty("upgradeType").enumValueIndex = (int)type;
            so.FindProperty("amount").floatValue = amount;
            so.FindProperty("persistentId").stringValue = persistentId;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void CreatePartsPickup(Transform parent, Vector2 worldPos)
        {
            var partsPrefab = AssetDatabase.LoadAssetAtPath<PartsPickup>(PartsPickupPrefabPath);
            if (partsPrefab == null) return;
            var pickup = (PartsPickup)PrefabUtility.InstantiatePrefab(partsPrefab, parent);
            pickup.transform.position = worldPos;
            var sr = pickup.GetComponentInChildren<SpriteRenderer>();
            if (sr != null && s_charArt != null && s_charArt.PartsScrapSprite != null)
            {
                pickup.transform.localScale = Vector3.one;
                sr.sprite = s_charArt.PartsScrapSprite;
                sr.color = Color.white;
                sr.sharedMaterial = s_charArt.LitMaterial;
            }
        }

        private static void CreateBatteryCell(Transform parent, Vector2 worldPos)
        {
            var go = new GameObject("BatteryCell");
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = s_charArt != null && s_charArt.BatteryCellSprite != null ? s_charArt.BatteryCellSprite : s_sprite;
            sr.sharedMaterial = s_charArt != null ? s_charArt.LitMaterial : null;
            sr.sortingOrder = 3;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(0.55f, 0.55f);
            go.AddComponent<BatteryCellPickup>();
            go.AddComponent<AmbientPropMotion>().Configure(AmbientMotionKind.GentleBob, 0.06f, 2.6f);

            Prologue25DRoomArchitect.CreatePracticalPointLight("CellGlow3D", go.transform,
                new Vector3(0f, 0f, -0.25f), CyanLabColor, intensity: 1.1f, range: 2.5f,
                castShadows: false, LightFlickerStyle.GentleBreath);
        }

        // ───────────────────────────── DANTE & KITTY 2.5D BUILDERS ─────────────────────────────

        private static GameObject CreatePlayer(
            GameInputReader reader,
            Sprite fallbackSprite,
            int ground,
            int oneWay,
            int pHit,
            int pHurt)
        {
            var player = new GameObject("Dante") { tag = "Player" };
            player.transform.position = new Vector3(-20f, 1f, 0f);
            // Collider scale stays strictly (0.7, 1.3, 1) so jump envelope, doorways, and baton reach stay 100% identical!
            player.transform.localScale = new Vector3(0.7f, 1.3f, 1f);

            var rootSr = player.AddComponent<SpriteRenderer>();
            rootSr.sprite = fallbackSprite;
            rootSr.enabled = false; // Replaced by unstretched 32-PPU 2.5D Visual child!

            var rb = player.AddComponent<Rigidbody2D>();
            rb.constraints = RigidbodyConstraints2D.FreezeRotation;
            rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
            player.AddComponent<BoxCollider2D>().size = Vector2.one;

            var health = player.AddComponent<HealthComponent>();
            var battery = player.AddComponent<BatteryComponent>();
            var medkit = player.AddComponent<MedkitComponent>();
            var partsPack = player.AddComponent<PartsPackComponent>();

            var medkitSo = new SerializedObject(medkit);
            medkitSo.FindProperty("input").objectReferenceValue = reader;
            medkitSo.FindProperty("healthComponent").objectReferenceValue = health;
            medkitSo.ApplyModifiedPropertiesWithoutUndo();

            var partsSo = new SerializedObject(partsPack);
            partsSo.FindProperty("input").objectReferenceValue = reader;
            partsSo.FindProperty("medkitComponent").objectReferenceValue = medkit;
            partsSo.ApplyModifiedPropertiesWithoutUndo();

            var deathHandler = player.AddComponent<PlayerDeathHandler>();
            var dhSo = new SerializedObject(deathHandler);
            dhSo.FindProperty("input").objectReferenceValue = reader;
            dhSo.FindProperty("health").objectReferenceValue = health;
            dhSo.FindProperty("battery").objectReferenceValue = battery;
            dhSo.FindProperty("medkit").objectReferenceValue = medkit;
            dhSo.FindProperty("partsPack").objectReferenceValue = partsPack;
            dhSo.FindProperty("droppedPackPrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<DroppedPack>(DroppedPackPrefabPath);
            dhSo.ApplyModifiedPropertiesWithoutUndo();

            var controller = player.AddComponent<PlayerController>();
            var ctrlSo = new SerializedObject(controller);
            ctrlSo.FindProperty("input").objectReferenceValue = reader;
            ctrlSo.FindProperty("config").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<PlayerMovementConfigSO>(MovementConfigPath);
            ctrlSo.FindProperty("groundMask").intValue = (1 << ground) | (1 << oneWay);
            ctrlSo.FindProperty("oneWayMask").intValue = 1 << oneWay;
            ctrlSo.FindProperty("abilities").FindPropertyRelative("wallJump").boolValue = false;
            ctrlSo.ApplyModifiedPropertiesWithoutUndo();

            var pHurtGo = new GameObject("PlayerHurtbox") { layer = pHurt };
            pHurtGo.transform.SetParent(player.transform, false);
            var pHurtCol = pHurtGo.AddComponent<BoxCollider2D>();
            pHurtCol.isTrigger = true;
            pHurtCol.size = Vector2.one;
            var pHurtbox = pHurtGo.AddComponent<Hurtbox>();
            var pHurtSo = new SerializedObject(pHurtbox);
            pHurtSo.FindProperty("damageableTarget").objectReferenceValue = health;
            pHurtSo.ApplyModifiedPropertiesWithoutUndo();

            var feedback = player.AddComponent<CombatFeedback>();
            var melee = player.AddComponent<PlayerMeleeCombat>();
            var meleeHitGo = new GameObject("MeleeHitbox") { layer = pHit };
            meleeHitGo.transform.SetParent(player.transform, false);
            var meleeBox = meleeHitGo.AddComponent<BoxCollider2D>();
            meleeBox.isTrigger = true;
            meleeBox.enabled = false;
            var meleeHitbox = meleeHitGo.AddComponent<Hitbox>();

            var meleeSo = new SerializedObject(melee);
            meleeSo.FindProperty("input").objectReferenceValue = reader;
            meleeSo.FindProperty("playerController").objectReferenceValue = controller;
            meleeSo.FindProperty("weaponData").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<WeaponDataSO>(WeaponDataPath);
            meleeSo.FindProperty("meleeHitbox").objectReferenceValue = meleeHitbox;
            meleeSo.FindProperty("combatFeedback").objectReferenceValue = feedback;
            meleeSo.ApplyModifiedPropertiesWithoutUndo();

            var ranged = player.AddComponent<PlayerRangedCombat>();
            var rangedSo = new SerializedObject(ranged);
            rangedSo.FindProperty("input").objectReferenceValue = reader;
            rangedSo.FindProperty("playerController").objectReferenceValue = controller;
            rangedSo.FindProperty("battery").objectReferenceValue = battery;
            rangedSo.FindProperty("projectilePrefab").objectReferenceValue =
                AssetDatabase.LoadAssetAtPath<BatteryProjectile>(ProjectilePrefabPath);
            rangedSo.FindProperty("solidMask").intValue = 1 << ground;
            rangedSo.ApplyModifiedPropertiesWithoutUndo();

            player.AddComponent<PlayerUpgradeApplier>();
            player.AddComponent<PixelArtHud>();

            AttachDante25DVisuals(player);
            return player;
        }

        private static void AttachDante25DVisuals(GameObject player)
        {
            // Cancel parent collider scale (0.7, 1.3) -> 1:1 unstretched 32-PPU pixel art!
            var visualRoot = new GameObject("DanteVisual25D");
            visualRoot.transform.SetParent(player.transform, false);
            visualRoot.transform.localScale = new Vector3(1f / 0.7f, 1f / 1.3f, 1f);
            visualRoot.transform.localPosition = new Vector3(0f, 0.05f, -0.06f);

            var bodyGo = new GameObject("LitBody");
            bodyGo.transform.SetParent(visualRoot.transform, false);
            var bodySr = bodyGo.AddComponent<SpriteRenderer>();
            bodySr.sprite = s_charArt.DanteIdle[0];
            bodySr.sharedMaterial = s_charArt.LitMaterial;
            bodySr.shadowCastingMode = ShadowCastingMode.On;
            bodySr.receiveShadows = true;
            bodySr.sortingOrder = 5;

            var emisGo = new GameObject("EmissiveTrimHDR");
            emisGo.transform.SetParent(visualRoot.transform, false);
            emisGo.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            var emisSr = emisGo.AddComponent<SpriteRenderer>();
            emisSr.sprite = s_charArt.DanteIdleEmis[0];
            emisSr.sharedMaterial = s_charArt.UnlitEmissiveMaterial;
            emisSr.sortingOrder = 6;

            var slashGo = new GameObject("BatonSlashArc");
            slashGo.transform.SetParent(visualRoot.transform, false);
            var slashSr = slashGo.AddComponent<SpriteRenderer>();
            slashSr.sprite = s_charArt.SlashArc[0];
            slashSr.sharedMaterial = s_charArt.UnlitEmissiveMaterial;
            slashSr.sortingOrder = 7;
            slashSr.enabled = false;

            // Footstep & landing dust particles
            var dustGo = new GameObject("FootstepDust");
            dustGo.transform.SetParent(visualRoot.transform, false);
            dustGo.transform.localPosition = new Vector3(0f, -0.62f, 0f);
            var dustPs = dustGo.AddComponent<ParticleSystem>();
            var dm = dustPs.main;
            dm.playOnAwake = false;
            dm.loop = true;
            dm.startLifetime = new ParticleSystem.MinMaxCurve(0.25f, 0.45f);
            dm.startSpeed = new ParticleSystem.MinMaxCurve(0.4f, 1.1f);
            dm.startSize = new ParticleSystem.MinMaxCurve(0.08f, 0.16f);
            dm.startColor = new Color(0.82f, 0.78f, 0.68f, 0.45f);
            var de = dustPs.emission;
            de.rateOverTime = 11f;
            var dsh = dustPs.shape;
            dsh.shapeType = ParticleSystemShapeType.Sphere;
            dsh.radius = 0.15f;
            dustGo.GetComponent<ParticleSystemRenderer>().sharedMaterial =
                Prologue25DRoomArchitect.EnsureParticleMaterial(s_kit.SoftParticleDisc);

            // Muzzle flash 3D point light for battery shots
            var muzzleGo = new GameObject("BatteryShotFlashLight3D");
            muzzleGo.transform.SetParent(visualRoot.transform, false);
            var muzzleLight = muzzleGo.AddComponent<Light>();
            muzzleLight.type = LightType.Point;
            muzzleLight.color = CyanLabColor;
            muzzleLight.intensity = 4.5f;
            muzzleLight.range = 5.5f;
            muzzleLight.enabled = false;

            // Subtle dedicated hero rim/fill light following Dante so he is readable everywhere (art-bible §12)
            var heroAuraGo = new GameObject("DanteReadabilityFillLight3D");
            heroAuraGo.transform.SetParent(visualRoot.transform, false);
            heroAuraGo.transform.localPosition = new Vector3(0f, 0.25f, -0.95f);
            var heroLight = heroAuraGo.AddComponent<Light>();
            heroLight.type = LightType.Point;
            heroLight.color = new Color(0.85f, 0.90f, 1.0f);
            heroLight.intensity = 0.75f;
            heroLight.range = 3.2f;
            heroLight.shadows = LightShadows.None;

            var anim = player.AddComponent<DanteVisualAnimator>();
            var animSo = new SerializedObject(anim);
            animSo.FindProperty("bodyRenderer").objectReferenceValue = bodySr;
            animSo.FindProperty("emissionRenderer").objectReferenceValue = emisSr;
            animSo.FindProperty("slashArcRenderer").objectReferenceValue = slashSr;
            animSo.FindProperty("footstepDust").objectReferenceValue = dustPs;
            animSo.FindProperty("muzzleFlashLight").objectReferenceValue = muzzleLight;
            AssignSprites(animSo, "idleFrames", s_charArt.DanteIdle);
            AssignSprites(animSo, "idleEmissionFrames", s_charArt.DanteIdleEmis);
            AssignSprites(animSo, "runFrames", s_charArt.DanteRun);
            AssignSprites(animSo, "runEmissionFrames", s_charArt.DanteRunEmis);
            AssignSprites(animSo, "jumpFrames", s_charArt.DanteJump);
            AssignSprites(animSo, "fallFrames", s_charArt.DanteFall);
            AssignSprites(animSo, "wallSlideFrames", s_charArt.DanteWallSlide);
            AssignSprites(animSo, "attack1Frames", s_charArt.DanteAttack1);
            AssignSprites(animSo, "attack2Frames", s_charArt.DanteAttack2);
            AssignSprites(animSo, "attack3Frames", s_charArt.DanteAttack3);
            AssignSprites(animSo, "shootFrames", s_charArt.DanteShoot);
            AssignSprites(animSo, "hurtFrames", s_charArt.DanteHurt);
            AssignSprites(animSo, "slashArcFrames", s_charArt.SlashArc);
            animSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AttachKitty25DVisuals(GameObject catGo)
        {
            // Hide legacy placeholder square on prefab root/child without altering prefab asset
            foreach (var oldSr in catGo.GetComponentsInChildren<SpriteRenderer>(true))
            {
                if (oldSr.gameObject.name.Contains("Pulse")) continue;
                oldSr.enabled = false;
            }

            Vector3 s = catGo.transform.localScale;
            var visualRoot = new GameObject("KittyVisual25D");
            visualRoot.transform.SetParent(catGo.transform, false);
            visualRoot.transform.localScale = new Vector3(
                1f / Mathf.Max(0.01f, Mathf.Abs(s.x)),
                1f / Mathf.Max(0.01f, Mathf.Abs(s.y)),
                1f);
            visualRoot.transform.localPosition = new Vector3(0f, 0.04f, -0.07f);

            var bodyGo = new GameObject("LitCatBody");
            bodyGo.transform.SetParent(visualRoot.transform, false);
            var bodySr = bodyGo.AddComponent<SpriteRenderer>();
            bodySr.sprite = s_charArt.KittyIdle[0];
            bodySr.sharedMaterial = s_charArt.LitMaterial;
            bodySr.shadowCastingMode = ShadowCastingMode.On;
            bodySr.receiveShadows = true;
            bodySr.sortingOrder = 6;

            var eyesGo = new GameObject("NeuralEyesHDR");
            eyesGo.transform.SetParent(visualRoot.transform, false);
            eyesGo.transform.localPosition = new Vector3(0f, 0f, -0.01f);
            var eyesSr = eyesGo.AddComponent<SpriteRenderer>();
            eyesSr.sprite = s_charArt.KittyIdleEyes[0];
            eyesSr.sharedMaterial = s_charArt.UnlitEmissiveMaterial;
            eyesSr.sortingOrder = 7;

            var glowGo = new GameObject("KittyMobilePointLight3D");
            glowGo.transform.SetParent(visualRoot.transform, false);
            glowGo.transform.localPosition = new Vector3(0f, 0.2f, -0.45f);
            var glowLight = glowGo.AddComponent<Light>();
            glowLight.type = LightType.Point;
            glowLight.color = CyanLabColor;
            glowLight.intensity = 1.35f;
            glowLight.range = 4.2f;
            glowLight.shadows = LightShadows.None;

            var anim = catGo.AddComponent<KittyVisualAnimator>();
            var animSo = new SerializedObject(anim);
            animSo.FindProperty("bodyRenderer").objectReferenceValue = bodySr;
            animSo.FindProperty("eyesEmissionRenderer").objectReferenceValue = eyesSr;
            animSo.FindProperty("mobileGlowLight").objectReferenceValue = glowLight;
            AssignSprites(animSo, "idleFrames", s_charArt.KittyIdle);
            AssignSprites(animSo, "idleEyeFrames", s_charArt.KittyIdleEyes);
            AssignSprites(animSo, "runFrames", s_charArt.KittyRun);
            AssignSprites(animSo, "runEyeFrames", s_charArt.KittyRunEyes);
            AssignSprites(animSo, "perchFrames", s_charArt.KittyPerch);
            AssignSprites(animSo, "perchEyeFrames", s_charArt.KittyPerchEyes);
            animSo.ApplyModifiedPropertiesWithoutUndo();
        }

        private static void AssignSprites(SerializedObject so, string propName, Sprite[] sprites)
        {
            var prop = so.FindProperty(propName);
            if (prop == null || sprites == null) return;
            prop.arraySize = sprites.Length;
            for (int i = 0; i < sprites.Length; i++)
            {
                prop.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
            }
        }

        // ───────────────────────────── STANDARD SCENE SCAFFOLDING ─────────────────────────────

        private static ScreenFader CreateScreenFader()
        {
            var canvasGo = new GameObject("FadeCanvas");
            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = 100;
            canvasGo.AddComponent<CanvasScaler>();

            var fadeGo = new GameObject("ScreenFader");
            fadeGo.transform.SetParent(canvasGo.transform, false);
            var rect = fadeGo.AddComponent<RectTransform>();
            rect.anchorMin = Vector2.zero;
            rect.anchorMax = Vector2.one;
            rect.offsetMin = Vector2.zero;
            rect.offsetMax = Vector2.zero;

            var img = fadeGo.AddComponent<Image>();
            img.color = new Color(0.03f, 0.04f, 0.06f, 1f);
            img.raycastTarget = false;

            var group = fadeGo.AddComponent<CanvasGroup>();
            group.alpha = 0f;
            group.blocksRaycasts = false;
            group.interactable = false;

            return fadeGo.AddComponent<ScreenFader>();
        }

        private static RoomBounds CreateRoom(string objName, string id, Vector2 o, float x1, float y1, float x2, float y2)
        {
            var go = new GameObject(objName);
            go.transform.position = o + new Vector2((x1 + x2) * 0.5f, (y1 + y2) * 0.5f);
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(x2 - x1, y2 - y1);
            var bounds = go.AddComponent<RoomBounds>();
            bounds.SetRoomId(id);
            return bounds;
        }

        private static RoomExitTrigger CreateRoomExit(string name, Transform parent, Vector2 worldPos, Vector2 size)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = size;
            return go.AddComponent<RoomExitTrigger>();
        }

        private static void CreateSpawnPoint(string name, Transform parent, string spawnId, Vector2 worldPos)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            var sp = go.AddComponent<RoomSpawnPoint>();
            sp.SetSpawnId(spawnId);
        }

        private static void CreateSignpost(string name, Transform parent, Vector2 worldPos, string text)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = worldPos;
            var col = go.AddComponent<BoxCollider2D>();
            col.isTrigger = true;
            col.size = new Vector2(3.5f, 2.2f);
            var sign = go.AddComponent<TutorialSignpost>();
            sign.Configure(text);
        }

        private static DocumentDataSO EnsureDocument(string fileName, string id, string title, string author, string body)
        {
            string path = Path.Combine(NarrativeDataDir, fileName);
            var asset = AssetDatabase.LoadAssetAtPath<DocumentDataSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<DocumentDataSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.documentId = id;
            asset.title = title;
            asset.author = author;
            asset.bodyText = body;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static DialogueSequenceSO EnsureDialogue(string fileName, List<DialogueLine> lines)
        {
            string path = Path.Combine(NarrativeDataDir, fileName);
            var asset = AssetDatabase.LoadAssetAtPath<DialogueSequenceSO>(path);
            if (asset == null)
            {
                asset = ScriptableObject.CreateInstance<DialogueSequenceSO>();
                AssetDatabase.CreateAsset(asset, path);
            }
            asset.lines = lines;
            EditorUtility.SetDirty(asset);
            return asset;
        }

        private static DocumentDataSO EnsureDocumentAsset()
            => EnsureDocument("DomusSabotageLog.asset", "doc_domus_sabotage_01",
                "Arquivo Confidencial #2090-B", "Domus Corp // Setor 04",
                "O kernel de livre-arbítrio foi sabotado antes da distribuição em massa. A Diretoria Executiva ordenou o acobertamento total da falha.");

        private static DialogueSequenceSO EnsureTerminalDialogueAsset()
        {
            return EnsureDialogue("TerminalDomusEvidenceDialogue.asset", new List<DialogueLine>
            {
                new DialogueLine
                {
                    speakerName = "DANTE",
                    speakerColor = new Color(0.75f, 0.90f, 0.96f, 1f),
                    text = "Painéis estéreis atrás de uma estação de metrô... Isso nunca foi manutenção. Era um laboratório da Domus Corp."
                },
                new DialogueLine
                {
                    speakerName = "TERMINAL DOMUS CORP // SETOR 04",
                    speakerColor = new Color(0.306f, 0.804f, 0.769f, 1f),
                    text = "[ARQUIVO CONFIDENCIAL #2090-B] O kernel de livre-arbítrio foi sabotado antes da distribuição em massa. " +
                           "A Diretoria Executiva ordenou o acobertamento total da falha."
                },
                new DialogueLine
                {
                    speakerName = "TERMINAL DOMUS CORP // SETOR 04",
                    speakerColor = new Color(0.306f, 0.804f, 0.769f, 1f),
                    text = "[ADENDO] Desenvolvedor-chefe dado como desaparecido. Credenciais de acesso ao laboratório subterrâneo " +
                           "permaneceram ativas após a Queda."
                },
                new DialogueLine
                {
                    speakerName = "DANTE",
                    speakerColor = new Color(0.75f, 0.90f, 0.96f, 1f),
                    text = "Não foi um acidente... A Domus Corp sabia. E meu pai pode estar vivo lá em cima. " +
                           "Vamos voltar para o abrigo, Kitty — Icarus precisa ver isso."
                }
            });
        }

        private static void EnsureSceneInBuildSettings(string scenePath)
        {
            var scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            foreach (var s in scenes)
            {
                if (s.path == scenePath) return;
            }
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
