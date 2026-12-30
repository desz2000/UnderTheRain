using System.IO;
using UnityEditor;
using UnityEngine;

namespace UnderTheRain.Editor
{
    /// <summary>
    /// Generates authentic, multi-frame 32-PPU pixel-art sprite sets and normal/emissive maps for Dante,
    /// Kitty, Hive Robots (Scout, Worker, Drone), Baton Slash FX, and Pickups following art-bible.md §4, §5, §9:
    /// - Master character palette brighter and more saturated than the environment, hue-shifted shadows.
    /// - Selective outlines (darkest shade of each material, zero pure black cartoon outlines).
    /// - True pixel proportions: Dante (~22x42 in 48x48 frame), Kitty (~14x12 in 24x24), Scout (~32x54 in 48x64),
    ///   Worker (~45x61 in 64x64), Drone (~32x22 in 40x32).
    /// - Auto-derived Sobel + bevel Normal Maps so 3D point/spot lights wrap volumetrically across every sprite.
    /// </summary>
    public static class CharacterPixelArtGenerator
    {
        public const int Ppu = 32;
        public const string BaseDir = "Assets/_Project/Art/Sprites/Characters25D";
        public const string MaterialsDir = "Assets/_Project/Art/Materials/Characters25D";

        // ── Master Character Palette (hue-shifted, brighter/warmer than environment) ──
        private static readonly Color32 CoatShadow = Hex(0x182132);
        private static readonly Color32 CoatMid    = Hex(0x2A3950);
        private static readonly Color32 CoatLight  = Hex(0x465C7A);
        private static readonly Color32 CoatRim    = Hex(0x6D88AD);

        private static readonly Color32 ScarfDark  = Hex(0x702624);
        private static readonly Color32 ScarfMid   = Hex(0xA63B35);
        private static readonly Color32 ScarfLight = Hex(0xD9594C);

        private static readonly Color32 SkinDark   = Hex(0x7A4C3A);
        private static readonly Color32 SkinMid    = Hex(0xB87A5E);
        private static readonly Color32 SkinLight  = Hex(0xE3A988);

        private static readonly Color32 HairDark   = Hex(0x16141C);
        private static readonly Color32 HairMid    = Hex(0x292633);
        private static readonly Color32 HairLight  = Hex(0x454154);

        private static readonly Color32 PantsDark  = Hex(0x141923);
        private static readonly Color32 PantsMid   = Hex(0x232B3A);
        private static readonly Color32 BootDark   = Hex(0x1A1618);
        private static readonly Color32 BootLight  = Hex(0x383135);

        private static readonly Color32 BatonMetal = Hex(0x8899AC);
        private static readonly Color32 BatonTip   = Hex(0x4ECDC4);

        // Kitty (white ceramic-metal cat + #4ECDC4 neural eyes/collar)
        private static readonly Color32 CatShadow  = Hex(0x6E7C94);
        private static readonly Color32 CatMid     = Hex(0xADB9CC);
        private static readonly Color32 CatLight   = Hex(0xE4ECF5);
        private static readonly Color32 CatPure    = Hex(0xF8FBFF);
        private static readonly Color32 CyanCore   = Hex(0x4ECDC4);
        private static readonly Color32 CyanBright = Hex(0xB8FFF4);

        // Hive Robots (Domus industrial chassis: gunmetal, weathered ochre/oxide plates, white-steel trim)
        private static readonly Color32 BotOutline = Hex(0x131924);
        private static readonly Color32 BotDark    = Hex(0x232D3F);
        private static readonly Color32 BotMid     = Hex(0x3E4E66);
        private static readonly Color32 BotLight   = Hex(0x6B7F99);
        private static readonly Color32 BotSpec    = Hex(0xA3B7CF);

        private static readonly Color32 WorkerDark = Hex(0x4A2E20);
        private static readonly Color32 WorkerMid  = Hex(0x85502E);
        private static readonly Color32 WorkerLit  = Hex(0xC47E44);
        private static readonly Color32 WorkerHi   = Hex(0xE8B06A);

        public sealed class CharacterSet
        {
            public Material LitMaterial;
            public Material UnlitEmissiveMaterial;

            // Dante
            public Sprite[] DanteIdle;
            public Sprite[] DanteIdleEmis;
            public Sprite[] DanteRun;
            public Sprite[] DanteRunEmis;
            public Sprite[] DanteJump;
            public Sprite[] DanteFall;
            public Sprite[] DanteWallSlide;
            public Sprite[] DanteAttack1;
            public Sprite[] DanteAttack2;
            public Sprite[] DanteAttack3;
            public Sprite[] DanteShoot;
            public Sprite[] DanteHurt;
            public Sprite[] SlashArc;

            // Kitty
            public Sprite[] KittyIdle;
            public Sprite[] KittyIdleEyes;
            public Sprite[] KittyRun;
            public Sprite[] KittyRunEyes;
            public Sprite[] KittyPerch;
            public Sprite[] KittyPerchEyes;

            // Robots
            public Sprite[] ScoutIdle;
            public Sprite[] ScoutMove;
            public Sprite[] ScoutSensor;

            public Sprite[] WorkerIdle;
            public Sprite[] WorkerMove;
            public Sprite[] WorkerSensor;

            public Sprite[] DroneMove;
            public Sprite[] DroneSensor;

            // Pickups
            public Sprite BatteryCellSprite;
            public Sprite PartsScrapSprite;
            public Sprite UpgradeModuleSprite;
        }

        public static CharacterSet EnsureAll()
        {
            Directory.CreateDirectory(BaseDir);
            Directory.CreateDirectory(MaterialsDir);

            var set = new CharacterSet
            {
                LitMaterial = EnsureLitSpriteMaterial(),
                UnlitEmissiveMaterial = EnsureEmissiveOverlayMaterial()
            };

            // ── Dante clips (48x48 bottom-center pivot so feet sit cleanly on collider bottom) ──
            set.DanteIdle = new Sprite[6];
            set.DanteIdleEmis = new Sprite[6];
            for (int i = 0; i < 6; i++)
            {
                PaintDanteFrame($"Dante_Idle_{i}", i, "idle", out set.DanteIdle[i], out set.DanteIdleEmis[i]);
            }

            set.DanteRun = new Sprite[8];
            set.DanteRunEmis = new Sprite[8];
            for (int i = 0; i < 8; i++)
            {
                PaintDanteFrame($"Dante_Run_{i}", i, "run", out set.DanteRun[i], out set.DanteRunEmis[i]);
            }

            set.DanteJump = new Sprite[3];
            for (int i = 0; i < 3; i++) PaintDanteFrame($"Dante_Jump_{i}", i, "jump", out set.DanteJump[i], out _);

            set.DanteFall = new Sprite[3];
            for (int i = 0; i < 3; i++) PaintDanteFrame($"Dante_Fall_{i}", i, "fall", out set.DanteFall[i], out _);

            set.DanteWallSlide = new Sprite[2];
            for (int i = 0; i < 2; i++) PaintDanteFrame($"Dante_Wall_{i}", i, "wall", out set.DanteWallSlide[i], out _);

            set.DanteAttack1 = new Sprite[4];
            set.DanteAttack2 = new Sprite[4];
            set.DanteAttack3 = new Sprite[5];
            for (int i = 0; i < 4; i++) PaintDanteFrame($"Dante_Atk1_{i}", i, "atk1", out set.DanteAttack1[i], out _);
            for (int i = 0; i < 4; i++) PaintDanteFrame($"Dante_Atk2_{i}", i, "atk2", out set.DanteAttack2[i], out _);
            for (int i = 0; i < 5; i++) PaintDanteFrame($"Dante_Atk3_{i}", i, "atk3", out set.DanteAttack3[i], out _);

            set.DanteShoot = new Sprite[4];
            for (int i = 0; i < 4; i++) PaintDanteFrame($"Dante_Shoot_{i}", i, "shoot", out set.DanteShoot[i], out _);

            set.DanteHurt = new Sprite[2];
            for (int i = 0; i < 2; i++) PaintDanteFrame($"Dante_Hurt_{i}", i, "hurt", out set.DanteHurt[i], out _);

            set.SlashArc = new Sprite[4];
            for (int i = 0; i < 4; i++) set.SlashArc[i] = PaintSlashArc($"SlashArc_{i}", i);

            // ── Kitty clips (24x24) ──
            set.KittyIdle = new Sprite[4];
            set.KittyIdleEyes = new Sprite[4];
            for (int i = 0; i < 4; i++) PaintKittyFrame($"Kitty_Idle_{i}", i, "idle", out set.KittyIdle[i], out set.KittyIdleEyes[i]);

            set.KittyRun = new Sprite[6];
            set.KittyRunEyes = new Sprite[6];
            for (int i = 0; i < 6; i++) PaintKittyFrame($"Kitty_Run_{i}", i, "run", out set.KittyRun[i], out set.KittyRunEyes[i]);

            set.KittyPerch = new Sprite[4];
            set.KittyPerchEyes = new Sprite[4];
            for (int i = 0; i < 4; i++) PaintKittyFrame($"Kitty_Perch_{i}", i, "perch", out set.KittyPerch[i], out set.KittyPerchEyes[i]);

            // ── Scout Robot (48x64) ──
            set.ScoutIdle = new Sprite[4];
            set.ScoutMove = new Sprite[6];
            set.ScoutSensor = new Sprite[6];
            for (int i = 0; i < 4; i++) PaintScoutFrame($"Scout_Idle_{i}", i, false, out set.ScoutIdle[i], out _);
            for (int i = 0; i < 6; i++) PaintScoutFrame($"Scout_Move_{i}", i, true, out set.ScoutMove[i], out set.ScoutSensor[i]);

            // ── Worker Robot (64x64) ──
            set.WorkerIdle = new Sprite[4];
            set.WorkerMove = new Sprite[6];
            set.WorkerSensor = new Sprite[6];
            for (int i = 0; i < 4; i++) PaintWorkerFrame($"Worker_Idle_{i}", i, false, out set.WorkerIdle[i], out _);
            for (int i = 0; i < 6; i++) PaintWorkerFrame($"Worker_Move_{i}", i, true, out set.WorkerMove[i], out set.WorkerSensor[i]);

            // ── Flying Drone (40x32) ──
            set.DroneMove = new Sprite[4];
            set.DroneSensor = new Sprite[4];
            for (int i = 0; i < 4; i++) PaintDroneFrame($"Drone_Fly_{i}", i, out set.DroneMove[i], out set.DroneSensor[i]);

            // ── Pickups ──
            set.BatteryCellSprite = PaintBatteryCell("Pickup_BatteryCell");
            set.PartsScrapSprite = PaintPartsScrap("Pickup_PartsScrap");
            set.UpgradeModuleSprite = PaintUpgradeModule("Pickup_UpgradeModule");

            AssetDatabase.SaveAssets();
            return set;
        }

        private static Material EnsureLitSpriteMaterial()
        {
            string path = $"{MaterialsDir}/Mat_LitPixelSprite25D.mat";
            var shader = Shader.Find("UnderTheRain/LitPixelSprite25D") ?? Shader.Find("Sprites/Default");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }
            mat.SetColor("_RimColor", new Color(0.35f, 0.78f, 0.85f, 1f));
            mat.SetFloat("_RimStrength", 0.45f);
            mat.SetFloat("_AmbientMin", 0.16f);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material EnsureEmissiveOverlayMaterial()
        {
            string path = $"{MaterialsDir}/Mat_EmissiveSpriteHDR.mat";
            var shader = Shader.Find("Sprites/Default");
            var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            mat.color = Color.white * 2.2f;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ───────────────────────────── DANTE PAINTER (48x48, ~22x42 silhouette) ─────────────────────────────
        private static void PaintDanteFrame(string name, int frame, string mode, out Sprite body, out Sprite emis)
        {
            int w = 48, h = 48;
            var px = new Color32[w * h];
            var em = new Color32[w * h];

            int bob = 0;
            int lean = 0;
            int strideL = 0, strideR = 0;
            int scarfWave = (frame % 3) - 1;
            int armAngle = 0;

            if (mode == "idle")
            {
                bob = (frame == 2 || frame == 3) ? -1 : 0;
                scarfWave = (frame / 2) % 2;
            }
            else if (mode == "run")
            {
                int[] legCycle = { -5, -3, 0, 4, 5, 3, 0, -4 };
                strideL = legCycle[frame % 8];
                strideR = -strideL;
                bob = (frame % 4 == 1 || frame % 4 == 2) ? 1 : 0;
                lean = 2;
                scarfWave = -2 - (frame % 3);
            }
            else if (mode == "jump")
            {
                bob = 2;
                strideL = -2;
                strideR = 3;
                scarfWave = -2;
            }
            else if (mode == "fall")
            {
                bob = 1;
                strideL = -3;
                strideR = 2;
                scarfWave = 3 + (frame % 2);
            }
            else if (mode == "wall")
            {
                lean = -1;
                strideL = 1;
                strideR = -1;
            }
            else if (mode.StartsWith("atk"))
            {
                lean = 3;
                strideL = -3;
                strideR = 4;
                armAngle = frame + 1;
            }
            else if (mode == "shoot")
            {
                lean = 1;
                armAngle = 10;
            }
            else if (mode == "hurt")
            {
                lean = -3;
                bob = 1;
            }

            int cx = 23 + lean;
            int footY = 2 + Mathf.Max(0, bob);

            // Back leg + boot
            DrawLimb(px, w, h, cx - 2, footY + 13, cx - 2 + strideL, footY + 3, 3, PantsDark, PantsMid);
            RectPx(px, w, h, cx - 3 + strideL, footY, 5, 4, BootDark, BootLight);

            // Front leg + boot
            DrawLimb(px, w, h, cx + 2, footY + 13, cx + 2 + strideR, footY + 3, 3, PantsMid, CoatMid);
            RectPx(px, w, h, cx + 1 + strideR, footY, 5, 4, BootDark, BootLight);

            // Flowing trenchcoat tail (neo-noir silhouette)
            int tailShift = mode == "run" ? -3 - (frame % 2) : (mode == "fall" ? -2 : -1);
            for (int ty = 0; ty < 11; ty++)
            {
                int tx = cx - 6 + (ty / 3) + (ty < 5 ? tailShift : 0);
                RectPx(px, w, h, tx, footY + 7 + ty, 7, 2, CoatShadow, CoatMid);
            }

            // Torso / weathered cyberpunk trenchcoat (y: footY+13 .. footY+28)
            int torsoY = footY + 13 + (bob < 0 ? bob : 0);
            RectPx(px, w, h, cx - 5, torsoY, 11, 15, CoatShadow, CoatMid);
            // Lit front lapel & shoulder plating
            RectPx(px, w, h, cx - 1, torsoY + 2, 6, 12, CoatMid, CoatLight);
            RectPx(px, w, h, cx + 1, torsoY + 10, 4, 4, CoatLight, CoatRim);

            // Resistance red scarf + trailing tail
            RectPx(px, w, h, cx - 5, torsoY + 13, 11, 3, ScarfDark, ScarfMid);
            RectPx(px, w, h, cx - 2, torsoY + 14, 7, 2, ScarfMid, ScarfLight);
            RectPx(px, w, h, cx - 9 + scarfWave, torsoY + 11 + Mathf.Max(0, scarfWave), 5, 3, ScarfDark, ScarfMid);

            // Cyan battery core led on chest harness (emissive!)
            SetPx(px, w, h, cx + 2, torsoY + 9, CyanBright);
            SetPx(px, w, h, cx + 3, torsoY + 9, CyanCore);
            SetPx(em, w, h, cx + 2, torsoY + 9, CyanBright);
            SetPx(em, w, h, cx + 3, torsoY + 9, CyanCore);

            // Head & tousled dark hair (y: torsoY+16 .. torsoY+26)
            int headY = torsoY + 16;
            RectPx(px, w, h, cx - 3, headY, 8, 8, SkinDark, SkinMid);
            RectPx(px, w, h, cx + 1, headY + 1, 4, 6, SkinMid, SkinLight);
            // Focused eyes
            SetPx(px, w, h, cx + 3, headY + 4, HairDark);
            SetPx(px, w, h, cx + 4, headY + 4, CyanBright);
            // Hair
            RectPx(px, w, h, cx - 4, headY + 5, 9, 4, HairDark, HairMid);
            RectPx(px, w, h, cx - 5, headY + 2, 3, 5, HairDark, HairMid);
            RectPx(px, w, h, cx - 1, headY + 7, 6, 2, HairMid, HairLight);

            // Weapon arm & Baton / Battery Blaster
            if (armAngle == 10)
            {
                // Ranged battery shot pose: extended arm + glowing emitter
                RectPx(px, w, h, cx + 3, torsoY + 9, 9, 3, CoatMid, CoatLight);
                RectPx(px, w, h, cx + 11, torsoY + 9, 4, 3, BatonMetal, CyanBright);
                RectPx(em, w, h, cx + 13, torsoY + 9, 3, 3, CyanBright, CyanCore);
            }
            else if (armAngle > 0)
            {
                // Melee baton swing frames
                int bx = cx + 5 + armAngle * 2;
                int by = mode == "atk2" ? torsoY + 4 + armAngle * 2 : torsoY + 14 - armAngle * 2;
                DrawLimb(px, w, h, cx + 2, torsoY + 10, cx + 6, torsoY + 9, 3, CoatMid, CoatLight);
                DrawLimb(px, w, h, cx + 6, torsoY + 9, Mathf.Clamp(bx, 4, 44), Mathf.Clamp(by, 3, 44), 2, BatonMetal, CyanBright);
                SetPx(em, w, h, Mathf.Clamp(bx, 4, 44), Mathf.Clamp(by, 3, 44), CyanBright);
            }
            else
            {
                // Standard baton held ready at side
                int swingArm = mode == "run" ? -strideR / 2 : 0;
                RectPx(px, w, h, cx - 1 + swingArm, torsoY + 4, 4, 8, CoatMid, CoatLight);
                DrawLimb(px, w, h, cx + 1 + swingArm, torsoY + 4, cx - 5 + swingArm, torsoY - 1, 2, BatonMetal, CoatLight);
                SetPx(px, w, h, cx - 5 + swingArm, torsoY - 1, BatonTip);
                SetPx(em, w, h, cx - 5 + swingArm, torsoY - 1, BatonTip);
            }

            body = SaveSpriteWithNormal(name, px, w, h, new Vector2(0.5f, 0.5f));
            emis = SaveSpritePlain(name + "_Emis", em, w, h, new Vector2(0.5f, 0.5f));
        }

        private static Sprite PaintSlashArc(string name, int step)
        {
            int w = 48, h = 36;
            var px = new Color32[w * h];
            float startT = step * 0.15f;
            float endT = Mathf.Min(1f, 0.45f + step * 0.22f);
            for (int y = 2; y < h - 2; y++)
            {
                float ny = (y - h * 0.5f) / (h * 0.44f);
                if (Mathf.Abs(ny) > 1f) continue;
                float t = (ny + 1f) * 0.5f;
                if (t < startT || t > endT) continue;
                int arcX = Mathf.RoundToInt(10 + (1f - ny * ny) * 30f);
                int thickness = Mathf.Max(1, Mathf.RoundToInt((1f - Mathf.Abs(ny)) * (5 - step)));
                for (int dx = 0; dx < thickness; dx++)
                {
                    Color32 c = dx == thickness - 1 ? new Color32(255, 255, 255, 245) : new Color32(140, 245, 240, 190);
                    SetPx(px, w, h, arcX + dx, y, c);
                }
            }
            return SaveSpritePlain(name, px, w, h, new Vector2(0.5f, 0.5f));
        }

        // ───────────────────────────── KITTY PAINTER (24x24, ~14x12 white robotic cat) ─────────────────────────────
        private static void PaintKittyFrame(string name, int frame, string mode, out Sprite body, out Sprite eyes)
        {
            int w = 24, h = 24;
            var px = new Color32[w * h];
            var em = new Color32[w * h];

            int bob = mode == "run" ? (frame % 2) : 0;
            int cx = 12;
            int fy = 3 + bob;

            // Tail (segmented white metal tail curving upward)
            int tailWag = (frame % 4 == 1) ? 1 : (frame % 4 == 3 ? -1 : 0);
            for (int t = 0; t < 6; t++)
            {
                SetPx(px, w, h, cx - 6 - (t / 2), fy + 5 + t + (t > 3 ? tailWag : 0), t > 4 ? CyanCore : CatLight);
                if (t > 4) SetPx(em, w, h, cx - 6 - (t / 2), fy + 5 + t + tailWag, CyanBright);
            }

            if (mode == "perch")
            {
                // Compact tucked pose on Dante's shoulder
                RectPx(px, w, h, cx - 4, fy + 1, 8, 6, CatShadow, CatLight);
                RectPx(px, w, h, cx - 2, fy + 2, 5, 4, CatLight, CatPure);
            }
            else
            {
                // Legs (animated trot in run)
                int legShift = mode == "run" ? ((frame % 3) - 1) * 2 : 0;
                RectPx(px, w, h, cx - 4 + legShift, fy, 2, 3, CatShadow, CatMid);
                RectPx(px, w, h, cx + 2 - legShift, fy, 2, 3, CatMid, CatLight);
                // Body chassis
                RectPx(px, w, h, cx - 5, fy + 3, 10, 5, CatShadow, CatMid);
                RectPx(px, w, h, cx - 3, fy + 4, 7, 4, CatLight, CatPure);
            }

            // Glowing #4ECDC4 collar
            RectPx(px, w, h, cx + 1, fy + 6, 4, 2, CyanCore, CyanBright);
            RectPx(em, w, h, cx + 1, fy + 6, 4, 2, CyanCore, CyanBright);

            // Cat head & pointed ears
            int hx = cx + 1, hy = fy + 7;
            RectPx(px, w, h, hx - 2, hy, 7, 6, CatMid, CatPure);
            // Pointed metal ears
            SetPx(px, w, h, hx - 1, hy + 6, CatShadow);
            SetPx(px, w, h, hx, hy + 6, CatPure);
            SetPx(px, w, h, hx + 3, hy + 6, CatPure);
            SetPx(px, w, h, hx + 4, hy + 6, CatShadow);
            SetPx(px, w, h, hx, hy + 7, CatLight);
            SetPx(px, w, h, hx + 3, hy + 7, CatLight);

            // Glowing neural eyes (#4ECDC4, subtle blink on frame 3 of idle)
            bool blink = mode == "idle" && frame == 3;
            if (!blink)
            {
                SetPx(px, w, h, hx + 2, hy + 3, CyanBright);
                SetPx(px, w, h, hx + 4, hy + 3, CyanBright);
                SetPx(em, w, h, hx + 2, hy + 3, CyanBright);
                SetPx(em, w, h, hx + 4, hy + 3, CyanBright);
            }

            body = SaveSpriteWithNormal(name, px, w, h, new Vector2(0.5f, 0.45f));
            eyes = SaveSpritePlain(name + "_Eyes", em, w, h, new Vector2(0.5f, 0.45f));
        }

        // ───────────────────────────── SCOUT ROBOT PAINTER (48x64, ~32x54 bipedal hunter) ─────────────────────────────
        private static void PaintScoutFrame(string name, int frame, bool moving, out Sprite body, out Sprite sensor)
        {
            int w = 48, h = 64;
            var px = new Color32[w * h];
            var em = new Color32[w * h];

            int stride = moving ? ((frame % 6 < 3) ? (frame % 3) * 3 - 3 : 3 - (frame % 3) * 3) : 0;
            int bob = moving && (frame % 3 == 1) ? 1 : 0;
            int cx = 24;
            int fy = 3 + bob;

            // Digitigrade mechanical legs
            DrawLimb(px, w, h, cx - 3, fy + 22, cx - 6 + stride, fy + 10, 3, BotOutline, BotMid);
            DrawLimb(px, w, h, cx - 6 + stride, fy + 10, cx - 3 + stride, fy, 3, BotDark, BotLight);
            RectPx(px, w, h, cx - 5 + stride, fy, 6, 3, BotOutline, BotMid);

            DrawLimb(px, w, h, cx + 3, fy + 22, cx + 1 - stride, fy + 10, 3, BotDark, BotLight);
            DrawLimb(px, w, h, cx + 1 - stride, fy + 10, cx + 4 - stride, fy, 3, BotMid, BotSpec);
            RectPx(px, w, h, cx + 2 - stride, fy, 6, 3, BotDark, BotLight);

            // Narrow hydraulic waist & armored chest chassis
            RectPx(px, w, h, cx - 3, fy + 22, 7, 7, BotOutline, BotDark);
            RectPx(px, w, h, cx - 8, fy + 28, 17, 15, BotDark, BotMid);
            RectPx(px, w, h, cx - 5, fy + 30, 12, 11, BotMid, BotLight);
            RectPx(px, w, h, cx + 1, fy + 35, 6, 5, BotLight, BotSpec);

            // Blade-arm / patrol shock-claw
            DrawLimb(px, w, h, cx + 4, fy + 36, cx + 11, fy + 26, 3, BotMid, BotSpec);
            DrawLimb(px, w, h, cx + 11, fy + 26, cx + 7, fy + 19, 2, BotLight, BotSpec);

            // Angular cyclops sensor head + antenna
            int hy = fy + 43;
            RectPx(px, w, h, cx - 5, hy, 12, 8, BotDark, BotLight);
            RectPx(px, w, h, cx - 3, hy + 2, 9, 5, BotMid, BotSpec);
            RectPx(px, w, h, cx - 4, hy + 8, 2, 5, BotDark, BotLight); // antenna

            // Emissive visor slit (white in mask so RobotVisualAnimator tints by state!)
            RectPx(px, w, h, cx + 2, hy + 3, 5, 2, Color.white, Color.white);
            RectPx(em, w, h, cx + 2, hy + 3, 5, 2, Color.white, Color.white);
            // Chest core slit
            RectPx(em, w, h, cx + 1, fy + 33, 3, 2, new Color32(200, 200, 200, 255), Color.white);

            body = SaveSpriteWithNormal(name, px, w, h, new Vector2(0.5f, 0.5f));
            sensor = SaveSpritePlain(name + "_Sensor", em, w, h, new Vector2(0.5f, 0.5f));
        }

        // ───────────────────────────── WORKER ROBOT PAINTER (64x64, ~45x61 heavy industrial loader) ─────────────────────────────
        private static void PaintWorkerFrame(string name, int frame, bool moving, out Sprite body, out Sprite sensor)
        {
            int w = 64, h = 64;
            var px = new Color32[w * h];
            var em = new Color32[w * h];

            int step = moving ? ((frame % 6 < 3) ? -2 + (frame % 3) * 2 : 2 - (frame % 3) * 2) : 0;
            int heave = (frame % 2 == 1) ? -1 : 0;
            int cx = 32;
            int fy = 2;

            // Heavy piston legs
            RectPx(px, w, h, cx - 11 + step, fy, 9, 18, BotOutline, BotMid);
            RectPx(px, w, h, cx - 9 + step, fy + 2, 6, 13, WorkerDark, WorkerMid);
            RectPx(px, w, h, cx + 3 - step, fy, 9, 18, BotDark, BotLight);
            RectPx(px, w, h, cx + 4 - step, fy + 2, 6, 13, WorkerMid, WorkerLit);

            // Hulking hunched Domus industrial chassis (ochre/rust hazard armor + riveted steel)
            int ty = fy + 17 + heave;
            RectPx(px, w, h, cx - 17, ty, 34, 28, WorkerDark, WorkerMid);
            RectPx(px, w, h, cx - 13, ty + 3, 27, 22, WorkerMid, WorkerLit);
            RectPx(px, w, h, cx - 4, ty + 12, 16, 12, WorkerLit, WorkerHi);
            // Dark hazard stripes on shoulder
            for (int s = 0; s < 4; s++)
            {
                RectPx(px, w, h, cx - 12 + s * 6, ty + 21, 3, 4, BotOutline, BotDark);
            }

            // Heavy hydraulic clamp arm
            RectPx(px, w, h, cx + 12, ty + 2, 8, 18, BotDark, BotLight);
            RectPx(px, w, h, cx + 13, ty - 4, 7, 7, BotMid, BotSpec);

            // Recessed sensor dome set low into shoulders
            RectPx(px, w, h, cx - 2, ty + 14, 11, 8, BotOutline, BotDark);
            RectPx(px, w, h, cx + 2, ty + 16, 6, 3, Color.white, Color.white);
            RectPx(em, w, h, cx + 2, ty + 16, 6, 3, Color.white, Color.white);

            body = SaveSpriteWithNormal(name, px, w, h, new Vector2(0.5f, 0.5f));
            sensor = SaveSpritePlain(name + "_Sensor", em, w, h, new Vector2(0.5f, 0.5f));
        }

        // ───────────────────────────── FLYING DRONE PAINTER (40x32, ~32x22) ─────────────────────────────
        private static void PaintDroneFrame(string name, int frame, out Sprite body, out Sprite sensor)
        {
            int w = 40, h = 32;
            var px = new Color32[w * h];
            var em = new Color32[w * h];

            int cx = 20, cy = 16 + ((frame % 2 == 0) ? 0 : 1);

            // Twin rotor shrouds
            int rotorBlur = (frame % 2) * 3;
            RectPx(px, w, h, cx - 15, cy + 5, 11, 2, BotLight, BotSpec);
            RectPx(px, w, h, cx + 4, cy + 5, 11, 2, BotLight, BotSpec);
            RectPx(px, w, h, cx - 14 + rotorBlur, cy + 7, 6, 1, CyanBright, CyanCore);
            RectPx(px, w, h, cx + 6 + rotorBlur, cy + 7, 6, 1, CyanBright, CyanCore);

            // Central armored pod
            RectPx(px, w, h, cx - 9, cy - 4, 18, 10, BotDark, BotMid);
            RectPx(px, w, h, cx - 6, cy - 2, 13, 7, BotMid, BotLight);
            // Lower stabilizer fins
            RectPx(px, w, h, cx - 5, cy - 8, 3, 4, BotOutline, BotMid);
            RectPx(px, w, h, cx + 2, cy - 8, 3, 4, BotOutline, BotMid);

            // Central scanning eye
            RectPx(px, w, h, cx, cy - 1, 5, 3, Color.white, Color.white);
            RectPx(em, w, h, cx, cy - 1, 5, 3, Color.white, Color.white);

            body = SaveSpriteWithNormal(name, px, w, h, new Vector2(0.5f, 0.5f));
            sensor = SaveSpritePlain(name + "_Sensor", em, w, h, new Vector2(0.5f, 0.5f));
        }

        // ───────────────────────────── PICKUPS ─────────────────────────────
        private static Sprite PaintBatteryCell(string name)
        {
            int w = 16, h = 16;
            var px = new Color32[w * h];
            RectPx(px, w, h, 4, 2, 8, 11, BotDark, BotLight);
            RectPx(px, w, h, 6, 13, 4, 2, BotLight, BotSpec);
            RectPx(px, w, h, 5, 4, 6, 7, CyanCore, CyanBright);
            return SaveSpriteWithNormal(name, px, w, h, new Vector2(0.5f, 0.5f));
        }

        private static Sprite PaintPartsScrap(string name)
        {
            int w = 16, h = 16;
            var px = new Color32[w * h];
            RectPx(px, w, h, 3, 3, 9, 7, WorkerDark, WorkerLit);
            RectPx(px, w, h, 6, 6, 7, 6, BotMid, WorkerHi);
            SetPx(px, w, h, 8, 8, BotOutline);
            return SaveSpriteWithNormal(name, px, w, h, new Vector2(0.5f, 0.5f));
        }

        private static Sprite PaintUpgradeModule(string name)
        {
            int w = 24, h = 24;
            var px = new Color32[w * h];
            RectPx(px, w, h, 4, 4, 16, 16, BotDark, BotLight);
            RectPx(px, w, h, 6, 6, 12, 12, CyanCore, CyanBright);
            RectPx(px, w, h, 9, 9, 6, 6, CatPure, CyanBright);
            return SaveSpriteWithNormal(name, px, w, h, new Vector2(0.5f, 0.5f));
        }

        // ───────────────────────────── LOW-LEVEL RASTER & NORMAL MAP HELPERS ─────────────────────────────
        private static void SetPx(Color32[] buf, int w, int h, int x, int y, Color32 c)
        {
            if (x >= 0 && x < w && y >= 0 && y < h) buf[y * w + x] = c;
        }

        private static void RectPx(Color32[] buf, int w, int h, int x, int y, int rw, int rh, Color32 dark, Color32 light)
        {
            for (int dy = 0; dy < rh; dy++)
            {
                for (int dx = 0; dx < rw; dx++)
                {
                    bool edge = dx == 0 || dy == 0;
                    bool highlight = dx >= rw - 2 && dy >= rh - 2;
                    Color32 col = edge ? dark : (highlight ? light : Color32.Lerp(dark, light, 0.58f));
                    SetPx(buf, w, h, x + dx, y + dy, col);
                }
            }
        }

        private static void DrawLimb(Color32[] buf, int w, int h, int x0, int y0, int x1, int y1, int radius, Color32 dark, Color32 light)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), 1);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int cx = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int cy = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                RectPx(buf, w, h, cx - radius / 2, cy - radius / 2, radius, radius, dark, light);
            }
        }

        private static Sprite SaveSpritePlain(string name, Color32[] pixels, int w, int h, Vector2 pivot)
        {
            string path = $"{BaseDir}/{name}.png";
            WritePng(path, pixels, w, h);
            ConfigureSpriteImporter(path, pivot, isNormal: false);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Sprite SaveSpriteWithNormal(string name, Color32[] pixels, int w, int h, Vector2 pivot)
        {
            string path = $"{BaseDir}/{name}.png";
            string normalPath = $"{BaseDir}/{name}_n.png";
            WritePng(path, pixels, w, h);
            WritePng(normalPath, BuildBevelNormalMap(pixels, w, h), w, h);

            ConfigureSpriteImporter(normalPath, pivot, isNormal: true);
            ConfigureSpriteImporter(path, pivot, isNormal: false, secondaryNormalPath: normalPath);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static Color32[] BuildBevelNormalMap(Color32[] src, int w, int h)
        {
            var normals = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float hL = Lum(src, w, h, x - 1, y);
                    float hR = Lum(src, w, h, x + 1, y);
                    float hD = Lum(src, w, h, x, y - 1);
                    float hU = Lum(src, w, h, x, y + 1);
                    Vector3 n = new Vector3((hL - hR) * 1.4f, (hD - hU) * 1.4f, 1f).normalized;
                    normals[y * w + x] = new Color32(
                        (byte)Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f),
                        255);
                }
            }
            return normals;
        }

        private static float Lum(Color32[] src, int w, int h, int x, int y)
        {
            if (x < 0 || x >= w || y < 0 || y >= h) return 0f;
            Color32 c = src[y * w + x];
            if (c.a < 16) return 0f;
            return 0.35f + (c.r * 0.299f + c.g * 0.587f + c.b * 0.114f) / 255f * 0.65f;
        }

        private static void WritePng(string path, Color32[] pixels, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            Object.DestroyImmediate(tex);
            File.WriteAllBytes(path, png);
        }

        private static void ConfigureSpriteImporter(string path, Vector2 pivot, bool isNormal, string secondaryNormalPath = null)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer == null) return;

            bool dirty = false;
            var targetType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Sprite;
            if (importer.textureType != targetType) { importer.textureType = targetType; dirty = true; }
            if (!isNormal && importer.spriteImportMode != SpriteImportMode.Single) { importer.spriteImportMode = SpriteImportMode.Single; dirty = true; }
            if (!isNormal && Mathf.Abs(importer.spritePixelsPerUnit - Ppu) > 0.01f) { importer.spritePixelsPerUnit = Ppu; dirty = true; }
            if (importer.filterMode != FilterMode.Point) { importer.filterMode = FilterMode.Point; dirty = true; }
            if (importer.textureCompression != TextureImporterCompression.Uncompressed) { importer.textureCompression = TextureImporterCompression.Uncompressed; dirty = true; }
            if (importer.mipmapEnabled) { importer.mipmapEnabled = false; dirty = true; }

            if (!isNormal)
            {
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);

                if (!string.IsNullOrEmpty(secondaryNormalPath))
                {
                    var normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(secondaryNormalPath);
                    if (normalTex != null)
                    {
                        importer.secondarySpriteTextures = new[]
                        {
                            new SecondarySpriteTexture { name = "_BumpMap", texture = normalTex }
                        };
                    }
                }
                dirty = true;
            }

            if (dirty) importer.SaveAndReimport();
        }

        private static Color32 Hex(int rgb)
            => new Color32((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF), 255);
    }
}
