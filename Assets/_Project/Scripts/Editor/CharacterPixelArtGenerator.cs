using System.IO;
using UnityEditor;
using UnityEngine;

namespace UnderTheRain.Editor
{
    /// <summary>
    /// Double-A High-Density 64-PPU Pixel-Art Character & Enemy Atelier (4x pixel density over 32 PPU!).
    /// Inspired by Replaced, SacriFire, Owlboy, and Blasphemous:
    /// - Dante (96x96 frame @ 64 PPU, ~46x84 px body): multi-layered neo-noir trenchcoat with fabric folds,
    ///   stitched leather shoulder pauldron, belt buckle & utility pouches, knee guards, laced combat boots,
    ///   billowing crimson scarf with tattered fringe, facial jawline/nose/brow, layered hair strands,
    ///   glowing cyan battery chest-harness, and segmented telescopic shock-baton.
    /// - Kitty (48x48 frame @ 64 PPU, ~30x26 px body): articulated white ceramic-titanium feline plates,
    ///   servo hip/shoulder joints, segmented tail with cyan neural tip, collar emitter, and expressive #4ECDC4 eyes.
    /// - Scout Robot (96x128 @ 64 PPU), Worker Robot (128x128 @ 64 PPU), Flying Drone (80x64 @ 64 PPU):
    ///   pistons, exposed hydraulic cables, hazard chevrons, Domus Corp stencils, bevel rivets, and state-reactive HDR optics.
    /// - Distance-field + Sobel Volumetric Normal Maps so 3D Spot/Point lights sculpt real 3D curvature across every limb.
    /// </summary>
    public static class CharacterPixelArtGenerator
    {
        public const int Ppu = 64;
        public const string BaseDir = "Assets/_Project/Art/Sprites/Characters25D";
        public const string MaterialsDir = "Assets/_Project/Art/Materials/Characters25D";

        // ── 6-Shade Hue-Shifted Master Character Ramps ──
        private static readonly Color32 Coat0 = Hex(0x0F1522);
        private static readonly Color32 Coat1 = Hex(0x1B263B);
        private static readonly Color32 Coat2 = Hex(0x2B3C57);
        private static readonly Color32 Coat3 = Hex(0x41587A);
        private static readonly Color32 Coat4 = Hex(0x5E7BA3);
        private static readonly Color32 Coat5 = Hex(0x88A7CF);

        private static readonly Color32 Leather0 = Hex(0x1F1412);
        private static readonly Color32 Leather1 = Hex(0x3B251E);
        private static readonly Color32 Leather2 = Hex(0x5E3B2C);
        private static readonly Color32 Leather3 = Hex(0x87583F);

        private static readonly Color32 Scarf0 = Hex(0x451417);
        private static readonly Color32 Scarf1 = Hex(0x732224);
        private static readonly Color32 Scarf2 = Hex(0xA83634);
        private static readonly Color32 Scarf3 = Hex(0xD95248);
        private static readonly Color32 Scarf4 = Hex(0xF57D6E);

        private static readonly Color32 Skin0 = Hex(0x573328);
        private static readonly Color32 Skin1 = Hex(0x85513E);
        private static readonly Color32 Skin2 = Hex(0xB8785C);
        private static readonly Color32 Skin3 = Hex(0xDEA182);
        private static readonly Color32 Skin4 = Hex(0xF5C6AA);

        private static readonly Color32 Hair0 = Hex(0x0E0D14);
        private static readonly Color32 Hair1 = Hex(0x1D1B29);
        private static readonly Color32 Hair2 = Hex(0x322F45);
        private static readonly Color32 Hair3 = Hex(0x4E4A66);

        private static readonly Color32 Pants0 = Hex(0x0D111A);
        private static readonly Color32 Pants1 = Hex(0x18202E);
        private static readonly Color32 Pants2 = Hex(0x273347);
        private static readonly Color32 Pants3 = Hex(0x3A4A63);

        private static readonly Color32 Steel0 = Hex(0x141A24);
        private static readonly Color32 Steel1 = Hex(0x283345);
        private static readonly Color32 Steel2 = Hex(0x465770);
        private static readonly Color32 Steel3 = Hex(0x7187A3);
        private static readonly Color32 Steel4 = Hex(0xA6BCD6);
        private static readonly Color32 Steel5 = Hex(0xDCEBFF);

        private static readonly Color32 Cat0 = Hex(0x4F5D75);
        private static readonly Color32 Cat1 = Hex(0x7A8BA6);
        private static readonly Color32 Cat2 = Hex(0xAEBDD4);
        private static readonly Color32 Cat3 = Hex(0xDAE4F2);
        private static readonly Color32 Cat4 = Hex(0xF5F9FF);

        private static readonly Color32 Ochre0 = Hex(0x362016);
        private static readonly Color32 Ochre1 = Hex(0x5E3822);
        private static readonly Color32 Ochre2 = Hex(0x8F5730);
        private static readonly Color32 Ochre3 = Hex(0xC47E42);
        private static readonly Color32 Ochre4 = Hex(0xE8AD64);
        private static readonly Color32 Brass  = Hex(0xD49A4A);

        private static readonly Color32 Cyan0 = Hex(0x195E66);
        private static readonly Color32 Cyan1 = Hex(0x4ECDC4);
        private static readonly Color32 Cyan2 = Hex(0xB8FFF4);

        public sealed class CharacterSet
        {
            public Material LitMaterial;
            public Material UnlitEmissiveMaterial;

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

            public Sprite[] KittyIdle;
            public Sprite[] KittyIdleEyes;
            public Sprite[] KittyRun;
            public Sprite[] KittyRunEyes;
            public Sprite[] KittyPerch;
            public Sprite[] KittyPerchEyes;

            public Sprite[] ScoutIdle;
            public Sprite[] ScoutMove;
            public Sprite[] ScoutSensor;

            public Sprite[] WorkerIdle;
            public Sprite[] WorkerMove;
            public Sprite[] WorkerSensor;

            public Sprite[] DroneMove;
            public Sprite[] DroneSensor;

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

            // ── Dante clips (96x96 @ 64 PPU = 1.5 x 1.5 world units, ~46x84 px rich silhouette) ──
            set.DanteIdle = new Sprite[6];
            set.DanteIdleEmis = new Sprite[6];
            for (int i = 0; i < 6; i++) PaintDanteFrame($"Dante_Idle_{i}", i, "idle", out set.DanteIdle[i], out set.DanteIdleEmis[i]);

            set.DanteRun = new Sprite[8];
            set.DanteRunEmis = new Sprite[8];
            for (int i = 0; i < 8; i++) PaintDanteFrame($"Dante_Run_{i}", i, "run", out set.DanteRun[i], out set.DanteRunEmis[i]);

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

            // ── Kitty clips (48x48 @ 64 PPU) ──
            set.KittyIdle = new Sprite[4];
            set.KittyIdleEyes = new Sprite[4];
            for (int i = 0; i < 4; i++) PaintKittyFrame($"Kitty_Idle_{i}", i, "idle", out set.KittyIdle[i], out set.KittyIdleEyes[i]);

            set.KittyRun = new Sprite[6];
            set.KittyRunEyes = new Sprite[6];
            for (int i = 0; i < 6; i++) PaintKittyFrame($"Kitty_Run_{i}", i, "run", out set.KittyRun[i], out set.KittyRunEyes[i]);

            set.KittyPerch = new Sprite[4];
            set.KittyPerchEyes = new Sprite[4];
            for (int i = 0; i < 4; i++) PaintKittyFrame($"Kitty_Perch_{i}", i, "perch", out set.KittyPerch[i], out set.KittyPerchEyes[i]);

            // ── Scout Robot (96x128 @ 64 PPU) ──
            set.ScoutIdle = new Sprite[4];
            set.ScoutMove = new Sprite[6];
            set.ScoutSensor = new Sprite[6];
            for (int i = 0; i < 4; i++) PaintScoutFrame($"Scout_Idle_{i}", i, false, out set.ScoutIdle[i], out _);
            for (int i = 0; i < 6; i++) PaintScoutFrame($"Scout_Move_{i}", i, true, out set.ScoutMove[i], out set.ScoutSensor[i]);

            // ── Worker Robot (128x128 @ 64 PPU) ──
            set.WorkerIdle = new Sprite[4];
            set.WorkerMove = new Sprite[6];
            set.WorkerSensor = new Sprite[6];
            for (int i = 0; i < 4; i++) PaintWorkerFrame($"Worker_Idle_{i}", i, false, out set.WorkerIdle[i], out _);
            for (int i = 0; i < 6; i++) PaintWorkerFrame($"Worker_Move_{i}", i, true, out set.WorkerMove[i], out set.WorkerSensor[i]);

            // ── Flying Drone (80x64 @ 64 PPU) ──
            set.DroneMove = new Sprite[4];
            set.DroneSensor = new Sprite[4];
            for (int i = 0; i < 4; i++) PaintDroneFrame($"Drone_Fly_{i}", i, out set.DroneMove[i], out set.DroneSensor[i]);

            // ── High-Density Pickups (32x32 / 48x48 @ 64 PPU) ──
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
            mat.SetColor("_RimColor", new Color(0.38f, 0.84f, 0.90f, 1f));
            mat.SetFloat("_RimStrength", 0.58f);
            mat.SetFloat("_SpecStrength", 0.45f);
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
            mat.color = Color.white * 2.3f;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        // ═════════════════════════════════════════════════════════════════════════════
        // DANTE — 96x96 @ 64 PPU (Double-A Neo-Noir Protagonist)
        // ═════════════════════════════════════════════════════════════════════════════
        private static void PaintDanteFrame(string name, int frame, string mode, out Sprite body, out Sprite emis)
        {
            int w = 96, h = 96;
            var px = new Color32[w * h];
            var em = new Color32[w * h];

            int bob = 0, lean = 0, strideL = 0, strideR = 0, kneeBendL = 0, kneeBendR = 0;
            int scarfWave = (frame % 3) - 1;
            int armState = 0;

            if (mode == "idle")
            {
                bob = (frame == 2 || frame == 3) ? -1 : (frame == 5 ? 1 : 0);
                scarfWave = (frame / 2) % 3;
            }
            else if (mode == "run")
            {
                int[] legCycle = { -11, -7, -1, 8, 11, 7, 1, -8 };
                int[] liftCycle = { 2, 5, 3, 0, 1, 0, 2, 5 };
                strideL = legCycle[frame % 8];
                strideR = -strideL;
                kneeBendL = liftCycle[frame % 8];
                kneeBendR = liftCycle[(frame + 4) % 8];
                bob = (frame % 4 == 1 || frame % 4 == 2) ? 2 : 0;
                lean = 4;
                scarfWave = -5 - (frame % 4);
            }
            else if (mode == "jump")
            {
                bob = 4; strideL = -5; strideR = 7; kneeBendR = 5; scarfWave = -4;
            }
            else if (mode == "fall")
            {
                bob = 2; strideL = -6; strideR = 5; kneeBendL = 3; scarfWave = 6 + (frame % 3);
            }
            else if (mode == "wall")
            {
                lean = -2; strideL = 2; strideR = -2; kneeBendR = 4;
            }
            else if (mode.StartsWith("atk"))
            {
                lean = 6; strideL = -7; strideR = 9; armState = frame + 1; scarfWave = -6;
            }
            else if (mode == "shoot")
            {
                lean = 2; strideL = -3; strideR = 4; armState = 10;
            }
            else if (mode == "hurt")
            {
                lean = -6; bob = 2; strideL = 4; strideR = -4;
            }

            int cx = 46 + lean;
            int fy = 4 + Mathf.Max(0, bob);

            // 1. Back Trenchcoat Skirt Interior Lining (deep shadow behind legs)
            int tailSway = mode == "run" ? -8 - (frame % 3) * 2 : (mode == "fall" ? -6 : -2);
            DrawPolygonRibbon(px, w, h, cx - 8, fy + 30, cx - 15 + tailSway, fy + 10, 14, Coat0, Coat1);

            // 2. Back Leg (thigh -> articulated knee pad -> shin -> laced leather boot)
            int hipL = cx - 4, hipY = fy + 28;
            int kneeLX = cx - 3 + strideL / 2 + 2, kneeLY = fy + 15 + kneeBendL / 2;
            int ankleLX = cx - 4 + strideL, ankleLY = fy + 5 + kneeBendL;
            DrawShadedCapsule(px, w, h, hipL, hipY, kneeLX, kneeLY, 6, Pants0, Pants1, Pants2);
            DrawShadedCapsule(px, w, h, kneeLX, kneeLY, ankleLX, ankleLY, 5, Pants0, Pants1, Pants2);
            DrawBootAA(px, w, h, ankleLX, fy + kneeBendL, dark: true);

            // 3. Front Leg (lit thigh crease + metallic knee guard + detailed combat boot with sole & buckle)
            int hipR = cx + 4;
            int kneeRX = cx + 5 + strideR / 2 + 2, kneeRY = fy + 15 + kneeBendR / 2;
            int ankleRX = cx + 4 + strideR, ankleRY = fy + 5 + kneeBendR;
            DrawShadedCapsule(px, w, h, hipR, hipY, kneeRX, kneeRY, 6, Pants1, Pants2, Pants3);
            DrawShadedCapsule(px, w, h, kneeRX, kneeRY, ankleRX, ankleRY, 5, Pants1, Pants2, Pants3);
            // Knee armor plate
            FillBevelBox(px, w, h, kneeRX - 2, kneeRY - 2, 6, 5, Steel0, Steel2, Steel4);
            DrawBootAA(px, w, h, ankleRX, fy + kneeBendR, dark: false);

            // 4. Outer Flowing Trenchcoat Tail with folds, hem stitch & weathered tears
            for (int row = 0; row < 24; row++)
            {
                float t = row / 23f;
                int flare = Mathf.RoundToInt((1f - t) * (-tailSway * 0.8f + 5f));
                int leftX = cx - 12 - flare;
                int width = 16 + Mathf.RoundToInt((1f - t) * 5f);
                int y = fy + 9 + row;
                // Tattered notch on bottom hem
                for (int dx = 0; dx < width; dx++)
                {
                    if (row < 3 && (dx == 4 || dx == 5 || dx == 12)) continue;
                    Color32 col = dx <= 1 ? Coat0
                        : dx < 5 ? Coat1
                        : (dx == 7 || dx == 13) ? Coat0 // vertical cloth fold crease!
                        : dx < width - 3 ? Coat2
                        : dx < width - 1 ? Coat3 : Coat4;
                    SetPx(px, w, h, leftX + dx, y, col);
                }
            }

            // 5. Torso: Layered Neo-Noir Trenchcoat, Inner Tech-Vest, Belt Buckle & Pouches (y: fy+27..fy+58)
            int ty = fy + 27 + (bob < 0 ? bob : 0);
            FillBevelBox(px, w, h, cx - 10, ty, 21, 29, Coat0, Coat2, Coat3);
            // Inner dark tactical vest visible at front chest
            FillBevelBox(px, w, h, cx - 1, ty + 3, 10, 23, Pants0, Pants1, Pants2);
            // Trenchcoat open lapel & collar catch-light
            for (int ly = 4; ly < 25; ly++)
            {
                int lx = cx - 3 + (ly / 8);
                SetPx(px, w, h, lx, ty + ly, Coat3);
                SetPx(px, w, h, lx + 1, ty + ly, Coat4);
                if (ly > 14) SetPx(px, w, h, lx + 2, ty + ly, Coat5);
            }

            // Tactical Leather Belt, Brass Buckle & Utility Pouches
            FillBevelBox(px, w, h, cx - 10, ty + 1, 21, 5, Leather0, Leather1, Leather2);
            FillBevelBox(px, w, h, cx - 6, ty + 1, 5, 6, Leather0, Leather2, Leather3); // hip pouch
            FillBevelBox(px, w, h, cx + 3, ty + 2, 4, 4, Ochre1, Brass, Ochre4);       // brass buckle

            // Diagonal Chest Harness + Glowing Cyan Battery Core (#4ECDC4 HDR!)
            DrawShadedCapsule(px, w, h, cx - 7, ty + 25, cx + 7, ty + 8, 2, Leather0, Leather2, Leather3);
            FillBevelBox(px, w, h, cx + 2, ty + 15, 6, 6, Steel0, Cyan0, Cyan1);
            FillRect(px, w, h, cx + 4, ty + 17, 3, 3, Cyan2);
            FillRect(em, w, h, cx + 3, ty + 16, 4, 4, Cyan1);
            FillRect(em, w, h, cx + 4, ty + 17, 2, 2, Cyan2);

            // Stitched Leather Shoulder Pauldron
            FillBevelBox(px, w, h, cx - 9, ty + 21, 11, 7, Leather0, Leather2, Leather3);
            SetPx(px, w, h, cx - 7, ty + 24, Steel4); // shoulder rivet
            SetPx(px, w, h, cx - 1, ty + 24, Steel4);

            // 6. Iconic Crimson Scarf (neck wrap folds + dynamic trailing wind-tail!)
            FillBevelBox(px, w, h, cx - 10, ty + 26, 21, 7, Scarf0, Scarf2, Scarf3);
            // Horizontal scarf fold highlights
            HLine(px, w, h, cx - 7, ty + 31, 15, Scarf4);
            HLine(px, w, h, cx - 8, ty + 28, 16, Scarf1);
            // Flowing scarf tail ribbons behind shoulder
            int stX = cx - 10;
            int stY = ty + 28;
            for (int s = 0; s < 18; s++)
            {
                int wx = stX - s + Mathf.RoundToInt(Mathf.Sin(s * 0.35f + frame) * 1.5f);
                int wy = stY - (s / 3) + (scarfWave * s) / 8;
                Color32 cTop = s < 10 ? Scarf3 : Scarf2;
                Color32 cBot = s < 10 ? Scarf1 : Scarf0;
                for (int dy = 0; dy < 6 - s / 5; dy++)
                {
                    SetPx(px, w, h, wx, wy + dy, dy == 0 ? cBot : (dy >= 4 - s / 6 ? Scarf4 : cTop));
                }
            }

            // 7. Detailed Head, Jawline, Stubble, Brow, Expressive Eye & Layered Hair (y: ty+33..ty+54)
            int headY = ty + 33;
            // Neck & jaw shadow
            FillRect(px, w, h, cx - 3, headY - 1, 8, 4, Skin0);
            // Face profile (crisp jawline, nose bridge, cheekbone highlight)
            FillBevelBox(px, w, h, cx - 6, headY + 1, 15, 15, Skin0, Skin2, Skin3);
            FillRect(px, w, h, cx + 1, headY + 3, 8, 11, Skin3);
            // Nose projection & chin stubble
            SetPx(px, w, h, cx + 9, headY + 7, Skin3);
            SetPx(px, w, h, cx + 9, headY + 6, Skin2);
            HLine(px, w, h, cx + 2, headY + 2, 6, Skin1); // subtle beard shadow along jaw
            // Intense eye (dark brow + white sclera glint + cyan-lit iris)
            HLine(px, w, h, cx + 3, headY + 10, 5, Hair0); // brow
            SetPx(px, w, h, cx + 4, headY + 9, Steel5);
            SetPx(px, w, h, cx + 5, headY + 9, Cyan2);
            SetPx(px, w, h, cx + 6, headY + 9, Hair0);
            // Ear
            FillRect(px, w, h, cx - 3, headY + 6, 2, 4, Skin1);

            // Tousled dark neo-noir hair with individual swept locks & rim highlights
            FillBevelBox(px, w, h, cx - 9, headY + 12, 20, 7, Hair0, Hair1, Hair2);
            FillBevelBox(px, w, h, cx - 10, headY + 4, 7, 11, Hair0, Hair1, Hair2);
            // Forehead swept bangs & top hair spikes
            DrawShadedCapsule(px, w, h, cx + 4, headY + 16, cx + 10, headY + 12, 2, Hair0, Hair2, Hair3);
            DrawShadedCapsule(px, w, h, cx - 4, headY + 18, cx - 9, headY + 20, 2, Hair0, Hair1, Hair2);
            HLine(px, w, h, cx - 3, headY + 18, 11, Hair3);

            // 8. Front Arm, Fingerless Glove & High-Frequency Shock Baton / Battery Pistol
            if (armState == 10)
            {
                // Battery Shot pose: outstretched coat sleeve + gloved hand + glowing electric emitter barrel
                DrawShadedCapsule(px, w, h, cx + 2, ty + 21, cx + 18, ty + 21, 5, Coat1, Coat3, Coat4);
                FillBevelBox(px, w, h, cx + 17, ty + 19, 5, 5, Leather0, Leather2, Skin2);
                FillBevelBox(px, w, h, cx + 21, ty + 19, 10, 6, Steel0, Steel3, Steel5);
                FillRect(px, w, h, cx + 29, ty + 20, 4, 4, Cyan2);
                FillRect(em, w, h, cx + 27, ty + 19, 6, 6, Cyan2);
            }
            else if (armState > 0)
            {
                // Dynamic Melee Baton Swing Pose
                int bx = Mathf.Clamp(cx + 12 + armState * 5, 8, 90);
                int by = Mathf.Clamp(mode == "atk2" ? ty + 8 + armState * 5 : ty + 32 - armState * 5, 6, 90);
                DrawShadedCapsule(px, w, h, cx + 2, ty + 21, cx + 13, ty + 19, 5, Coat1, Coat3, Coat4);
                FillBevelBox(px, w, h, cx + 12, ty + 17, 5, 5, Leather0, Leather2, Skin3);
                DrawShadedCapsule(px, w, h, cx + 14, ty + 19, bx, by, 3, Steel1, Steel3, Steel5);
                DrawShadedCapsule(em, w, h, (cx + 14 + bx) / 2, (ty + 19 + by) / 2, bx, by, 2, Cyan1, Cyan2, Cyan2);
            }
            else
            {
                // Ready stance: armored sleeve + fingerless glove + telescopic baton with glowing cyan tip nodes
                int swing = mode == "run" ? -strideR / 2 : 0;
                int handX = cx + 2 + swing, handY = ty + 9;
                DrawShadedCapsule(px, w, h, cx - 1, ty + 22, handX, handY + 3, 5, Coat1, Coat2, Coat4);
                FillBevelBox(px, w, h, handX - 2, handY, 5, 5, Leather0, Leather2, Skin3);
                // Baton angled back-down with cyan energy rings
                int tipX = handX - 12, tipY = handY - 9;
                DrawShadedCapsule(px, w, h, handX, handY + 1, tipX, tipY, 3, Steel0, Steel3, Steel5);
                FillRect(px, w, h, tipX - 1, tipY - 1, 3, 3, Cyan2);
                FillRect(em, w, h, tipX - 1, tipY - 1, 3, 3, Cyan2);
                SetPx(px, w, h, (handX + tipX) / 2, (handY + tipY) / 2, Cyan1);
                SetPx(em, w, h, (handX + tipX) / 2, (handY + tipY) / 2, Cyan1);
            }

            body = SaveSpriteWithNormal(name, px, w, h, new Vector2(0.5f, 0.5f));
            emis = SaveSpritePlain(name + "_Emis", em, w, h, new Vector2(0.5f, 0.5f));
        }

        private static void DrawBootAA(Color32[] px, int w, int h, int ankleX, int soleY, bool dark)
        {
            Color32 b0 = dark ? Pants0 : Leather0;
            Color32 b1 = dark ? Leather0 : Leather1;
            Color32 b2 = dark ? Leather1 : Leather2;
            Color32 b3 = dark ? Leather2 : Leather3;
            FillBevelBox(px, w, h, ankleX - 4, soleY + 2, 11, 6, b0, b1, b2);
            // Toe cap highlight + thick rubber lug sole
            FillBevelBox(px, w, h, ankleX + 2, soleY + 2, 6, 5, b1, b2, b3);
            FillRect(px, w, h, ankleX - 5, soleY, 13, 2, Hair0);
            SetPx(px, w, h, ankleX, soleY + 6, Steel3); // lace eyelet
            SetPx(px, w, h, ankleX + 1, soleY + 4, Steel3);
        }

        private static Sprite PaintSlashArc(string name, int step)
        {
            int w = 96, h = 76;
            var px = new Color32[w * h];
            float startT = step * 0.14f;
            float endT = Mathf.Min(1f, 0.48f + step * 0.20f);
            for (int y = 4; y < h - 4; y++)
            {
                float ny = (y - h * 0.5f) / (h * 0.44f);
                if (Mathf.Abs(ny) > 1f) continue;
                float t = (ny + 1f) * 0.5f;
                if (t < startT || t > endT) continue;
                int arcX = Mathf.RoundToInt(18 + (1f - ny * ny) * 62f);
                int thickness = Mathf.Max(2, Mathf.RoundToInt((1f - Mathf.Abs(ny)) * (10 - step * 2)));
                for (int dx = 0; dx < thickness; dx++)
                {
                    Color32 c = dx >= thickness - 2
                        ? new Color32(255, 255, 255, 250)
                        : dx >= thickness - 5
                            ? new Color32(130, 250, 244, 220)
                            : new Color32(45, 185, 195, 135);
                    SetPx(px, w, h, arcX + dx, y, c);
                }
            }
            return SaveSpritePlain(name, px, w, h, new Vector2(0.5f, 0.5f));
        }

        // ═════════════════════════════════════════════════════════════════════════════
        // KITTY — 48x48 @ 64 PPU (Articulated White Ceramic-Titanium Robotic Cat)
        // ═════════════════════════════════════════════════════════════════════════════
        private static void PaintKittyFrame(string name, int frame, string mode, out Sprite body, out Sprite eyes)
        {
            int w = 48, h = 48;
            var px = new Color32[w * h];
            var em = new Color32[w * h];

            int bob = mode == "run" ? (frame % 2) * 2 : 0;
            int cx = 24, fy = 6 + bob;

            // Articulated segmented tail with dark servo rings & glowing cyan neural beacon tip
            int wag = (frame % 4 == 1) ? 2 : (frame % 4 == 3 ? -2 : 0);
            for (int t = 0; t < 13; t++)
            {
                int tx = cx - 11 - (t / 2);
                int ty = fy + 9 + t + (t > 7 ? wag : 0);
                bool joint = (t % 4 == 2);
                bool tip = t >= 11;
                FillRect(px, w, h, tx, ty, 3, 2, tip ? Cyan2 : (joint ? Cat0 : Cat3));
                if (tip) FillRect(em, w, h, tx, ty, 3, 2, Cyan2);
            }

            if (mode == "perch")
            {
                FillBevelBox(px, w, h, cx - 9, fy + 2, 17, 11, Cat0, Cat2, Cat4);
                FillRect(px, w, h, cx - 5, fy + 4, 11, 7, Cat4);
            }
            else
            {
                int trot = mode == "run" ? ((frame % 3) - 1) * 4 : 0;
                // Back & Front articulated paws + dark servo joints
                DrawShadedCapsule(px, w, h, cx - 7, fy + 7, cx - 8 + trot, fy, 3, Cat0, Cat1, Cat2);
                DrawShadedCapsule(px, w, h, cx - 3, fy + 7, cx - 3 - trot, fy, 3, Cat1, Cat2, Cat3);
                DrawShadedCapsule(px, w, h, cx + 4, fy + 7, cx + 4 + trot, fy, 3, Cat1, Cat3, Cat4);
                DrawShadedCapsule(px, w, h, cx + 7, fy + 7, cx + 8 - trot, fy, 3, Cat0, Cat2, Cat3);

                // Sculpted white ceramic torso plates + dark chassis seam + shoulder servo disc
                FillBevelBox(px, w, h, cx - 10, fy + 6, 20, 10, Cat0, Cat2, Cat3);
                FillBevelBox(px, w, h, cx - 7, fy + 8, 15, 7, Cat2, Cat3, Cat4);
                DrawDisc(px, w, h, cx - 5, fy + 10, 2, Cat1);
                DrawDisc(px, w, h, cx + 5, fy + 10, 2, Cat1);
            }

            // Glowing #4ECDC4 Neural Collar
            FillBevelBox(px, w, h, cx + 2, fy + 12, 8, 3, Cyan0, Cyan1, Cyan2);
            FillRect(em, w, h, cx + 3, fy + 13, 6, 2, Cyan2);

            // Sculpted Cat Head, Cheek Plates & Pointed Ears with Cyan Inner Conduits
            int hx = cx + 3, hy = fy + 15;
            FillBevelBox(px, w, h, hx - 5, hy, 14, 11, Cat0, Cat3, Cat4);
            FillRect(px, w, h, hx - 2, hy + 2, 10, 7, Cat4);

            // Left & Right pointed mechanical ears
            for (int e = 0; e < 6; e++)
            {
                FillRect(px, w, h, hx - 3 + e / 2, hy + 11 + e, 4 - e / 2, 1, Cat3);
                FillRect(px, w, h, hx + 4 + e / 3, hy + 11 + e, 4 - e / 2, 1, Cat4);
                if (e < 3) SetPx(px, w, h, hx + 5, hy + 11 + e, Cyan1);
            }

            // Expressive 2x3 Glowing #4ECDC4 Neural Eyes
            bool blink = mode == "idle" && frame == 3;
            if (!blink)
            {
                FillRect(px, w, h, hx + 3, hy + 4, 2, 3, Cyan1);
                SetPx(px, w, h, hx + 4, hy + 6, Cyan2);
                FillRect(px, w, h, hx + 7, hy + 4, 2, 3, Cyan1);
                SetPx(px, w, h, hx + 8, hy + 6, Cyan2);

                FillRect(em, w, h, hx + 3, hy + 4, 2, 3, Cyan2);
                FillRect(em, w, h, hx + 7, hy + 4, 2, 3, Cyan2);
            }
            else
            {
                HLine(px, w, h, hx + 3, hy + 5, 6, Cyan1);
                HLine(em, w, h, hx + 3, hy + 5, 6, Cyan1);
            }

            body = SaveSpriteWithNormal(name, px, w, h, new Vector2(0.5f, 0.45f));
            eyes = SaveSpritePlain(name + "_Eyes", em, w, h, new Vector2(0.5f, 0.45f));
        }

        // ═════════════════════════════════════════════════════════════════════════════
        // SCOUT ROBOT — 96x128 @ 64 PPU (Bipedal Domus Hunter Unit)
        // ═════════════════════════════════════════════════════════════════════════════
        private static void PaintScoutFrame(string name, int frame, bool moving, out Sprite body, out Sprite sensor)
        {
            int w = 96, h = 128;
            var px = new Color32[w * h];
            var em = new Color32[w * h];

            int stride = moving ? ((frame % 6 < 3) ? (frame % 3) * 6 - 6 : 6 - (frame % 3) * 6) : 0;
            int bob = moving && (frame % 3 == 1) ? 2 : 0;
            int cx = 48, fy = 6 + bob;

            // Back digitigrade leg with hydraulic piston rod
            DrawShadedCapsule(px, w, h, cx - 6, fy + 44, cx - 13 + stride, fy + 21, 6, Steel0, Steel1, Steel2);
            DrawShadedCapsule(px, w, h, cx - 13 + stride, fy + 21, cx - 5 + stride, fy + 3, 5, Steel0, Steel1, Steel3);
            FillBevelBox(px, w, h, cx - 10 + stride, fy, 13, 5, Steel0, Steel1, Steel2);

            // Front digitigrade leg + knee servo ring + bright chrome piston
            DrawShadedCapsule(px, w, h, cx + 5, fy + 44, cx + 1 - stride, fy + 21, 6, Steel1, Steel2, Steel4);
            DrawShadedCapsule(px, w, h, cx + 1 - stride, fy + 21, cx + 8 - stride, fy + 3, 5, Steel1, Steel3, Steel5);
            DrawDisc(px, w, h, cx + 1 - stride, fy + 21, 4, Steel4);
            FillBevelBox(px, w, h, cx + 3 - stride, fy, 14, 5, Steel0, Steel2, Steel4);

            // Articulated Spine Pistons & Armored Angular Torso
            FillBevelBox(px, w, h, cx - 6, fy + 43, 13, 14, Steel0, Steel1, Steel2);
            // Exposed copper/ochre power cables at waist
            DrawShadedCapsule(px, w, h, cx - 5, fy + 45, cx - 8, fy + 56, 2, Ochre0, Ochre2, Ochre4);

            int ty = fy + 55;
            FillBevelBox(px, w, h, cx - 17, ty, 35, 30, Steel0, Steel2, Steel3);
            FillBevelBox(px, w, h, cx - 11, ty + 4, 26, 22, Steel1, Steel3, Steel4);
            // Specular upper chest bevel + Domus ochre stripe & rivets
            FillBevelBox(px, w, h, cx + 1, ty + 14, 14, 11, Steel2, Steel4, Steel5);
            FillRect(px, w, h, cx - 13, ty + 10, 26, 3, Ochre3);
            SetPx(px, w, h, cx - 13, ty + 24, Steel5);
            SetPx(px, w, h, cx + 14, ty + 24, Steel5);

            // Articulated Shock-Blade Arm
            DrawShadedCapsule(px, w, h, cx + 9, ty + 18, cx + 23, ty + 2, 6, Steel1, Steel3, Steel4);
            DrawShadedCapsule(px, w, h, cx + 23, ty + 2, cx + 15, ty - 15, 4, Steel2, Steel4, Steel5);

            // Angular Cyclops Sensor Head + Dual Radio Antennae
            int hy = ty + 30;
            FillBevelBox(px, w, h, cx - 10, hy, 24, 15, Steel0, Steel2, Steel4);
            FillBevelBox(px, w, h, cx - 6, hy + 3, 19, 10, Steel1, Steel3, Steel5);
            FillRect(px, w, h, cx - 8, hy + 15, 2, 12, Steel2);
            FillRect(px, w, h, cx - 4, hy + 15, 2, 8, Steel3);

            // Emissive Visor Slit & Chest Core (pure white in mask -> tinted dynamically by RobotVisualAnimator!)
            FillRect(px, w, h, cx + 3, hy + 6, 11, 4, Color.white);
            FillRect(em, w, h, cx + 3, hy + 6, 11, 4, Color.white);
            FillRect(px, w, h, cx + 2, ty + 17, 6, 4, Color.white);
            FillRect(em, w, h, cx + 2, ty + 17, 6, 4, Color.white);

            body = SaveSpriteWithNormal(name, px, w, h, new Vector2(0.5f, 0.5f));
            sensor = SaveSpritePlain(name + "_Sensor", em, w, h, new Vector2(0.5f, 0.5f));
        }

        // ═════════════════════════════════════════════════════════════════════════════
        // WORKER ROBOT — 128x128 @ 64 PPU (Heavy Domus Industrial Loader)
        // ═════════════════════════════════════════════════════════════════════════════
        private static void PaintWorkerFrame(string name, int frame, bool moving, out Sprite body, out Sprite sensor)
        {
            int w = 128, h = 128;
            var px = new Color32[w * h];
            var em = new Color32[w * h];

            int step = moving ? ((frame % 6 < 3) ? -4 + (frame % 3) * 4 : 4 - (frame % 3) * 4) : 0;
            int heave = (frame % 2 == 1) ? -2 : 0;
            int cx = 64, fy = 4;

            // Massive articulated hydraulic legs with knee pistons & wide industrial foot treads
            FillBevelBox(px, w, h, cx - 22 + step, fy + 4, 15, 32, Steel0, Steel1, Steel3);
            FillBevelBox(px, w, h, cx - 19 + step, fy + 10, 9, 19, Ochre0, Ochre1, Ochre2);
            FillBevelBox(px, w, h, cx - 25 + step, fy, 20, 6, Steel0, Steel1, Steel3);

            FillBevelBox(px, w, h, cx + 6 - step, fy + 4, 15, 32, Steel0, Steel2, Steel4);
            FillBevelBox(px, w, h, cx + 9 - step, fy + 10, 9, 19, Ochre1, Ochre2, Ochre3);
            FillBevelBox(px, w, h, cx + 4 - step, fy, 21, 6, Steel0, Steel2, Steel4);

            // Tapered Waist Pelvis & Twin Hydraulic Spine Cylinders (breaks boxy silhouette!)
            int ty = fy + 42 + heave;
            FillBevelBox(px, w, h, cx - 18, fy + 33, 36, 11, Steel0, Steel1, Steel3);
            DrawShadedCapsule(px, w, h, cx - 12, fy + 34, cx - 16, ty + 4, 4, Steel0, Steel2, Steel4);
            DrawShadedCapsule(px, w, h, cx + 12, fy + 34, cx + 16, ty + 4, 4, Steel1, Steel3, Steel5);

            // Rear Twin Exhaust Chimneys
            FillBevelBox(px, w, h, cx - 29, ty + 32, 7, 26, Steel0, Steel2, Steel3);
            FillBevelBox(px, w, h, cx - 20, ty + 36, 7, 24, Steel0, Steel2, Steel4);

            // Hunched Layered Industrial Carapace (wider armored shoulders + upper curved dome + boiler louvers)
            FillBevelBox(px, w, h, cx - 32, ty, 64, 42, Ochre0, Ochre2, Ochre3);
            FillBevelBox(px, w, h, cx - 24, ty + 36, 48, 14, Ochre0, Ochre2, Ochre4); // upper hunched carapace dome
            FillBevelBox(px, w, h, cx - 25, ty + 5, 50, 32, Ochre1, Ochre3, Ochre4);
            // Left Pauldron Plate & Lower Boiler Vent Grille
            FillBevelBox(px, w, h, cx - 36, ty + 16, 14, 24, Ochre0, Ochre1, Ochre3);
            FillBevelBox(px, w, h, cx - 18, ty + 6, 28, 13, Steel0, Steel1, Steel2);
            for (int vy = ty + 9; vy <= ty + 16; vy += 3)
                HLine(px, w, h, cx - 15, vy, 22, Steel0);

            // Diagonal Black/Yellow Industrial Hazard Stripes across top shoulder arch
            for (int hx = -21; hx < 21; hx += 9)
            {
                for (int dy = 0; dy < 7; dy++)
                {
                    FillRect(px, w, h, cx + hx + dy / 2, ty + 39 + dy, 4, 1, Steel0);
                }
            }
            // Heavy Steel Roll-Cage Ribs & Corner Rivets
            HLine(px, w, h, cx - 28, ty + 21, 56, Steel0);
            HLine(px, w, h, cx - 28, ty + 22, 56, Steel3);
            for (int rx = -26; rx <= 24; rx += 12)
            {
                FillRect(px, w, h, cx + rx, ty + 34, 2, 2, Steel4);
            }

            // Articulated Shoulder Joint + Heavy Pneumatic Siege Clamp Arm
            DrawDisc(px, w, h, cx + 28, ty + 30, 7, Steel2);
            DrawShadedCapsule(px, w, h, cx + 29, ty + 30, cx + 34, ty + 8, 11, Steel0, Steel2, Steel4);
            FillBevelBox(px, w, h, cx + 25, ty - 6, 18, 16, Ochre0, Ochre2, Ochre4);
            // Twin articulated steel pincer jaws
            DrawPolygonRibbon(px, w, h, cx + 26, ty - 6, cx + 29, ty - 20, 4, Steel0, Steel3);
            DrawPolygonRibbon(px, w, h, cx + 38, ty - 6, cx + 35, ty - 20, 4, Steel1, Steel5);

            // Recessed Armored Dome Head set low into chest
            FillBevelBox(px, w, h, cx - 3, ty + 23, 23, 14, Steel0, Steel1, Steel3);
            FillRect(px, w, h, cx + 4, ty + 28, 13, 4, Color.white);
            FillRect(em, w, h, cx + 4, ty + 28, 13, 4, Color.white);

            body = SaveSpriteWithNormal(name, px, w, h, new Vector2(0.5f, 0.5f));
            sensor = SaveSpritePlain(name + "_Sensor", em, w, h, new Vector2(0.5f, 0.5f));
        }

        // ═════════════════════════════════════════════════════════════════════════════
        // FLYING DRONE — 80x64 @ 64 PPU (Twin-Turbine Domus Recon Drone)
        // ═════════════════════════════════════════════════════════════════════════════
        private static void PaintDroneFrame(string name, int frame, out Sprite body, out Sprite sensor)
        {
            int w = 80, h = 64;
            var px = new Color32[w * h];
            var em = new Color32[w * h];

            int cx = 40, cy = 32 + ((frame % 2 == 0) ? 0 : 2);
            int blur = (frame % 2) * 5;

            // Twin Ducted Rotor Shrouds + High-Speed Cyan Ion Blades
            FillBevelBox(px, w, h, cx - 32, cy + 8, 22, 6, Steel0, Steel3, Steel5);
            FillBevelBox(px, w, h, cx + 10, cy + 8, 22, 6, Steel0, Steel3, Steel5);
            HLine(px, w, h, cx - 30 + blur, cy + 15, 13, Cyan2);
            HLine(px, w, h, cx + 12 + blur, cy + 15, 13, Cyan2);
            HLine(em, w, h, cx - 30 + blur, cy + 15, 13, Cyan1);
            HLine(em, w, h, cx + 12 + blur, cy + 15, 13, Cyan1);

            // Central Spherical/Angular Recon Pod + Under-slung Stabilizer Claws
            FillBevelBox(px, w, h, cx - 18, cy - 8, 36, 19, Steel0, Steel2, Steel4);
            FillBevelBox(px, w, h, cx - 12, cy - 4, 26, 13, Steel1, Steel3, Steel5);
            FillBevelBox(px, w, h, cx - 11, cy - 17, 6, 9, Steel0, Steel2, Steel3);
            FillBevelBox(px, w, h, cx + 5, cy - 17, 6, 9, Steel0, Steel2, Steel3);

            // Scanning Optic Eye
            FillRect(px, w, h, cx + 1, cy - 2, 10, 6, Color.white);
            FillRect(em, w, h, cx + 1, cy - 2, 10, 6, Color.white);

            body = SaveSpriteWithNormal(name, px, w, h, new Vector2(0.5f, 0.5f));
            sensor = SaveSpritePlain(name + "_Sensor", em, w, h, new Vector2(0.5f, 0.5f));
        }

        // ───────────────────────────── PICKUPS @ 64 PPU ─────────────────────────────
        private static Sprite PaintBatteryCell(string name)
        {
            int w = 32, h = 32;
            var px = new Color32[w * h];
            FillBevelBox(px, w, h, 8, 3, 16, 23, Steel0, Steel2, Steel4);
            FillBevelBox(px, w, h, 12, 26, 8, 3, Steel1, Steel4, Steel5);
            FillBevelBox(px, w, h, 10, 7, 12, 15, Cyan0, Cyan1, Cyan2);
            HLine(px, w, h, 10, 14, 12, Steel1);
            return SaveSpriteWithNormal(name, px, w, h, new Vector2(0.5f, 0.5f));
        }

        private static Sprite PaintPartsScrap(string name)
        {
            int w = 32, h = 32;
            var px = new Color32[w * h];
            DrawDisc(px, w, h, 16, 15, 10, Ochre2);
            DrawDisc(px, w, h, 16, 15, 8, Brass);
            DrawDisc(px, w, h, 16, 15, 3, Steel0);
            FillBevelBox(px, w, h, 6, 6, 10, 7, Steel0, Steel2, Steel4);
            return SaveSpriteWithNormal(name, px, w, h, new Vector2(0.5f, 0.5f));
        }

        private static Sprite PaintUpgradeModule(string name)
        {
            int w = 48, h = 48;
            var px = new Color32[w * h];
            FillBevelBox(px, w, h, 8, 8, 32, 32, Steel0, Steel2, Steel4);
            FillBevelBox(px, w, h, 13, 13, 22, 22, Cyan0, Cyan1, Cyan2);
            FillRect(px, w, h, 19, 19, 10, 10, Cat4);
            return SaveSpriteWithNormal(name, px, w, h, new Vector2(0.5f, 0.5f));
        }

        // ───────────────────────────── AA SHADED RASTER & VOLUMETRIC NORMAL HELPERS ─────────────────────────────
        private static void SetPx(Color32[] buf, int w, int h, int x, int y, Color32 c)
        {
            if (x >= 0 && x < w && y >= 0 && y < h) buf[y * w + x] = c;
        }

        private static void FillRect(Color32[] buf, int w, int h, int x, int y, int rw, int rh, Color32 c)
        {
            for (int dy = 0; dy < rh; dy++)
                for (int dx = 0; dx < rw; dx++)
                    SetPx(buf, w, h, x + dx, y + dy, c);
        }

        private static void HLine(Color32[] buf, int w, int h, int x, int y, int len, Color32 c)
        {
            for (int i = 0; i < len; i++) SetPx(buf, w, h, x + i, y, c);
        }

        private static void DrawDisc(Color32[] buf, int w, int h, int cx, int cy, int r, Color32 c)
        {
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (dx * dx + dy * dy <= r * r) SetPx(buf, w, h, cx + dx, cy + dy, c);
        }

        private static void FillBevelBox(Color32[] buf, int w, int h, int x, int y, int rw, int rh, Color32 outline, Color32 mid, Color32 lit)
        {
            Color32 shadow = Color32.Lerp(outline, mid, 0.45f);
            Color32 hi = Color32.Lerp(mid, lit, 0.55f);
            bool big = rw >= 18 && rh >= 18;
            bool med = rw >= 8 && rh >= 8;
            for (int dy = 0; dy < rh; dy++)
            {
                int ey = Mathf.Min(dy, rh - 1 - dy);
                for (int dx = 0; dx < rw; dx++)
                {
                    int ex = Mathf.Min(dx, rw - 1 - dx);
                    // Multi-pixel corner chamfer so armor plates & heads read sculpted rather than boxy!
                    if (big && (ex + ey < 2)) continue;
                    if (!big && med && ex == 0 && ey == 0) continue;

                    bool border = ex == 0 || ey == 0 || (big && ex + ey == 2);
                    Color32 col;
                    if (border)
                    {
                        col = (dx >= rw - 2 || dy >= rh - 2) ? Color32.Lerp(outline, lit, 0.35f) : outline;
                    }
                    else
                    {
                        float nx = dx / (float)Mathf.Max(1, rw - 1);
                        float ny = dy / (float)Mathf.Max(1, rh - 1);
                        float dither = (((dx + dy) & 1) == 0) ? 0.04f : -0.04f;
                        float lightBias = nx * 0.62f + ny * 0.38f + dither;
                        col = lightBias > 0.74f ? lit : (lightBias > 0.52f ? hi : (lightBias < 0.30f ? shadow : mid));
                    }
                    SetPx(buf, w, h, x + dx, y + dy, col);
                }
            }
        }

        private static void DrawShadedCapsule(Color32[] buf, int w, int h, int x0, int y0, int x1, int y1, int thickness, Color32 dark, Color32 mid, Color32 lit)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), 1) * 2;
            int r = Mathf.Max(1, thickness / 2);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                int cx = Mathf.RoundToInt(Mathf.Lerp(x0, x1, t));
                int cy = Mathf.RoundToInt(Mathf.Lerp(y0, y1, t));
                for (int dy = -r; dy <= r; dy++)
                {
                    for (int dx = -r; dx <= r; dx++)
                    {
                        if (dx * dx + dy * dy > r * r + 1) continue;
                        Color32 c = (dx == -r || dy == -r) ? dark : ((dx >= r - 1 && dy >= 0) ? lit : mid);
                        SetPx(buf, w, h, cx + dx, cy + dy, c);
                    }
                }
            }
        }

        private static void DrawPolygonRibbon(Color32[] buf, int w, int h, int topX, int topY, int botX, int botY, int width, Color32 dark, Color32 mid)
        {
            int rows = Mathf.Max(1, Mathf.Abs(topY - botY));
            for (int i = 0; i <= rows; i++)
            {
                float t = i / (float)rows;
                int lx = Mathf.RoundToInt(Mathf.Lerp(topX, botX, t));
                int y = Mathf.RoundToInt(Mathf.Lerp(topY, botY, t));
                for (int dx = 0; dx < width; dx++)
                {
                    SetPx(buf, w, h, lx + dx, y, dx < 3 ? dark : mid);
                }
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
            WritePng(normalPath, BuildPillowAndSobelNormalMap(pixels, w, h), w, h);

            ConfigureSpriteImporter(normalPath, pivot, isNormal: true);
            ConfigureSpriteImporter(path, pivot, isNormal: false, secondaryNormalPath: normalPath);
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        /// <summary>
        /// Combines silhouette dome distance-from-edge height with pixel luminance bevels so 3D lights
        /// wrap smoothly across rounded limbs AND catch crisp armor/cloth creases!
        /// </summary>
        private static Color32[] BuildPillowAndSobelNormalMap(Color32[] src, int w, int h)
        {
            float[] heightField = new float[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    Color32 c = src[y * w + x];
                    if (c.a < 16) { heightField[y * w + x] = 0f; continue; }

                    // Measure distance up to 5px to nearest transparent silhouette border for 3D dome inflation
                    int minDist = 5;
                    for (int r = 1; r <= 4; r++)
                    {
                        if (!Opaque(src, w, h, x - r, y) || !Opaque(src, w, h, x + r, y) ||
                            !Opaque(src, w, h, x, y - r) || !Opaque(src, w, h, x, y + r))
                        {
                            minDist = r;
                            break;
                        }
                    }
                    float dome = minDist / 5f;
                    float luma = (c.r * 0.299f + c.g * 0.587f + c.b * 0.114f) / 255f;
                    heightField[y * w + x] = dome * 0.65f + luma * 0.35f;
                }
            }

            var normals = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float hL = SampleH(heightField, w, h, x - 1, y);
                    float hR = SampleH(heightField, w, h, x + 1, y);
                    float hD = SampleH(heightField, w, h, x, y - 1);
                    float hU = SampleH(heightField, w, h, x, y + 1);
                    Vector3 n = new Vector3((hL - hR) * 1.75f, (hD - hU) * 1.75f, 1f).normalized;
                    normals[y * w + x] = new Color32(
                        (byte)Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f),
                        255);
                }
            }
            return normals;
        }

        private static bool Opaque(Color32[] src, int w, int h, int x, int y)
            => x >= 0 && x < w && y >= 0 && y < h && src[y * w + x].a >= 16;

        private static float SampleH(float[] hf, int w, int h, int x, int y)
            => (x >= 0 && x < w && y >= 0 && y < h) ? hf[y * w + x] : 0f;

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

            importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Sprite;
            if (!isNormal)
            {
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = Ppu;
            }
            importer.filterMode = FilterMode.Point;
            importer.textureCompression = TextureImporterCompression.Uncompressed;
            importer.mipmapEnabled = false;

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
            }
            importer.SaveAndReimport();
        }

        private static Color32 Hex(int rgb)
            => new Color32((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF), 255);
    }
}
