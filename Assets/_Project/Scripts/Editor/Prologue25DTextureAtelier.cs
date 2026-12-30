using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace UnderTheRain.Editor
{
    /// <summary>
    /// Paints locked-palette 32-PPU pixel-art textures, normal maps, URP 3D materials, and hero-object sprites
    /// for Zone 0 (Abandoned Line 7 Metro Station + Hidden Domus Corp Laboratory) strictly following
    /// docs/planning/art/art-bible.md §5.2, §8, §10.1:
    /// - Hue-shifted 28-color palette: cold blue-violet shadows (#0A0D14 -> #1C2638), warm lit concrete (#7F8278 -> #D1C6A3),
    ///   rust/soot (#3A2420 -> #A65A32), Line 7 faded ochre (#5C4E2A -> #BFA65A), amber emergency light (#C9822E -> #FFD98A),
    ///   cold Domus lab cyan (#1F6F78 -> #B8FFF4), and Resistance crimson (#8E3B32 -> #C94A4A).
    /// - Zero uniform random grey noise: hand-authored architectural brickwork, tile grout, tactile yellow platform strip,
    ///   rebar-exposed concrete, riveted Domus steel panels, catwalks, hero metro wagon, ticket booth, turnstiles,
    ///   stopped station clock, network map, and suspended Domus war-prototype carcass.
    /// </summary>
    public static class Prologue25DTextureAtelier
    {
        public const int Ppu = 32;
        public const string TexDir = "Assets/_Project/Art/Textures25D/Prologue";
        public const string MatDir = "Assets/_Project/Art/Materials/Prologue25D";
        public const string MeshDir = "Assets/_Project/Art/Meshes/Prologue25D";

        // ── Art Bible §5.2 Locked Palette (Prologue) ──
        public static readonly Color32 Shadow0 = Hex(0x0A0D14);
        public static readonly Color32 Shadow1 = Hex(0x121826);
        public static readonly Color32 Shadow2 = Hex(0x1C2638);

        public static readonly Color32 Conc0   = Hex(0x2B3547);
        public static readonly Color32 Conc1   = Hex(0x3F4A58);
        public static readonly Color32 Conc2   = Hex(0x5A6166);

        public static readonly Color32 Lit0    = Hex(0x7F8278);
        public static readonly Color32 Lit1    = Hex(0xA8A28C);
        public static readonly Color32 Lit2    = Hex(0xD1C6A3);

        public static readonly Color32 Rust0   = Hex(0x3A2420);
        public static readonly Color32 Rust1   = Hex(0x6B3A2A);
        public static readonly Color32 Rust2   = Hex(0xA65A32);

        public static readonly Color32 Line0   = Hex(0x5C4E2A);
        public static readonly Color32 Line1   = Hex(0x8C7A44);
        public static readonly Color32 Line2   = Hex(0xBFA65A);

        public static readonly Color32 Amber0  = Hex(0xC9822E);
        public static readonly Color32 Amber1  = Hex(0xF0B45C);
        public static readonly Color32 Amber2  = Hex(0xFFD98A);

        public static readonly Color32 Cyan0   = Hex(0x1F6F78);
        public static readonly Color32 Cyan1   = Hex(0x4ECDC4);
        public static readonly Color32 Cyan2   = Hex(0xB8FFF4);

        public static readonly Color32 Mark0   = Hex(0x8E3B32);
        public static readonly Color32 Mark1   = Hex(0xC94A4A);

        public static readonly Color32 SilhouetteBlack = new Color32(4, 5, 8, 255);

        public sealed class PrologueKitAssets
        {
            // World-space UV 3D Materials (32 texels per unit, Point filter, Normal map)
            public Material DarkMassConcreteMat;
            public Material MetroTileWallMat;
            public Material MetroPlatformCapMat;
            public Material CrackedConcreteStructureMat;
            public Material DomusRivetedPanelMat;
            public Material DomusFloorGrateMat;
            public Material RustShutterMat;
            public Material SteelCatwalkMat;
            public Material BallastTrackMat;
            public Material ForegroundSilhouetteMat;
            public Material TransparentFakeWallMat;
            public Material TransparentGlassMat;

            // HDR Emissive Materials
            public Material AmberEmissiveMat;
            public Material CyanEmissiveMat;
            public Material RedAlertEmissiveMat;
            public Material VolumetricAmberBeamMat;
            public Material VolumetricCoolShaftMat;
            public Material VolumetricCyanBeamMat;

            // Lit Sprite Material for 2.5D Hero Props & Decals
            public Material LitPropSpriteMat;

            // Hero Props & Decals (32 PPU crisp pixel sprites)
            public Sprite HeroDerailWagon;
            public Sprite HeroTicketBooth;
            public Sprite HeroWarPrototypeCarcass;
            public Sprite HeroEmergencyGenerator;
            public Sprite PropTurnstile;
            public Sprite PropMetroBench;
            public Sprite PropStationClock;
            public Sprite PropLine7Sign;
            public Sprite PropNetworkMap;
            public Sprite PropTornPosterA;
            public Sprite PropTornPosterB;
            public Sprite PropResistanceGraffiti;
            public Sprite PropRubblePileA;
            public Sprite PropRubblePileB;
            public Sprite PropRebarChunk;
            public Sprite PropServerRack;
            public Sprite PropCryoTank;
            public Sprite PropHangingCable;
            public Sprite PropMetroRat;
            public Sprite SoftParticleDisc;
        }

        public static PrologueKitAssets EnsureAll()
        {
            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(MatDir);

            var kit = new PrologueKitAssets
            {
                LitPropSpriteMat = CharacterPixelArtGenerator.EnsureAll().LitMaterial
            };

            // 1. Tileable 3D Surface Textures (64x64 = 2x2 world units at 32 PPU)
            kit.DarkMassConcreteMat = BuildLit3DMaterial("Mat_DarkMassConcrete", PaintDarkMassConcrete(), smoothness: 0.12f, metallic: 0.05f);
            kit.MetroTileWallMat = BuildLit3DMaterial("Mat_MetroTileWall", PaintMetroTileWall(), smoothness: 0.34f, metallic: 0.08f);
            kit.MetroPlatformCapMat = BuildLit3DMaterial("Mat_MetroPlatformCap", PaintMetroPlatformCap(), smoothness: 0.22f, metallic: 0.05f);
            kit.CrackedConcreteStructureMat = BuildLit3DMaterial("Mat_CrackedConcreteStructure", PaintCrackedStructure(), smoothness: 0.16f, metallic: 0.05f);
            kit.DomusRivetedPanelMat = BuildLit3DMaterial("Mat_DomusRivetedPanel", PaintDomusRivetedPanel(), smoothness: 0.48f, metallic: 0.42f);
            kit.DomusFloorGrateMat = BuildLit3DMaterial("Mat_DomusFloorGrate", PaintDomusFloorGrate(), smoothness: 0.42f, metallic: 0.38f);
            kit.RustShutterMat = BuildLit3DMaterial("Mat_RustShutter", PaintRustShutter(), smoothness: 0.28f, metallic: 0.35f);
            kit.SteelCatwalkMat = BuildLit3DMaterial("Mat_SteelCatwalk", PaintSteelCatwalk(), smoothness: 0.45f, metallic: 0.50f);
            kit.BallastTrackMat = BuildLit3DMaterial("Mat_BallastTrack", PaintBallastTrack(), smoothness: 0.15f, metallic: 0.18f);
            kit.ForegroundSilhouetteMat = BuildUnlit3DMaterial("Mat_ForegroundSilhouette", new Color(0.015f, 0.02f, 0.032f, 1f));
            kit.TransparentFakeWallMat = BuildTransparentLitMaterial("Mat_FakeWall3D", kit.DarkMassConcreteMat.mainTexture as Texture2D, new Color(1f, 1f, 1f, 1f));
            kit.TransparentGlassMat = BuildTransparentUnlitMaterial("Mat_LabObservationGlass", new Color(0.16f, 0.42f, 0.48f, 0.22f));

            // 2. HDR Emissives & Volumetric Beams
            kit.AmberEmissiveMat = BuildEmissive3DMaterial("Mat_AmberEmissiveHDR", new Color(0.95f, 0.68f, 0.30f, 1f), 2.8f);
            kit.CyanEmissiveMat = BuildEmissive3DMaterial("Mat_CyanEmissiveHDR", new Color(0.306f, 0.804f, 0.769f, 1f), 3.0f);
            kit.RedAlertEmissiveMat = BuildEmissive3DMaterial("Mat_RedAlertEmissiveHDR", new Color(0.88f, 0.26f, 0.24f, 1f), 2.6f);

            kit.VolumetricAmberBeamMat = BuildVolumetricMaterial("Mat_VolumetricAmber", new Color(0.95f, 0.70f, 0.34f, 0.14f), 1.9f, 1.3f);
            kit.VolumetricCoolShaftMat = BuildVolumetricMaterial("Mat_VolumetricCoolCrack", new Color(0.56f, 0.72f, 0.92f, 0.13f), 1.6f, 1.15f);
            kit.VolumetricCyanBeamMat = BuildVolumetricMaterial("Mat_VolumetricCyanLab", new Color(0.306f, 0.85f, 0.82f, 0.14f), 1.8f, 1.25f);

            // 3. Hero Objects & Detail Props (hand-crafted pixel art at 32 PPU, never stretched!)
            kit.HeroDerailWagon = SavePropSprite("Hero_DerailWagon", PaintHeroDerailWagon(), 288, 112);
            kit.HeroTicketBooth = SavePropSprite("Hero_TicketBooth", PaintHeroTicketBooth(), 144, 112);
            kit.HeroWarPrototypeCarcass = SavePropSprite("Hero_WarPrototypeCarcass", PaintHeroWarPrototypeCarcass(), 128, 160);
            kit.HeroEmergencyGenerator = SavePropSprite("Hero_EmergencyGenerator", PaintHeroGenerator(), 64, 64);

            kit.PropTurnstile = SavePropSprite("Prop_Turnstile", PaintTurnstile(), 32, 32);
            kit.PropMetroBench = SavePropSprite("Prop_MetroBench", PaintMetroBench(), 64, 24);
            kit.PropStationClock = SavePropSprite("Prop_StationClock", PaintStationClock(), 24, 24);
            kit.PropLine7Sign = SavePropSprite("Prop_Line7Sign", PaintLine7Sign(), 160, 28);
            kit.PropNetworkMap = SavePropSprite("Prop_NetworkMap", PaintNetworkMap(), 48, 36);
            kit.PropTornPosterA = SavePropSprite("Prop_TornPosterA", PaintTornPoster(0), 24, 32);
            kit.PropTornPosterB = SavePropSprite("Prop_TornPosterB", PaintTornPoster(1), 24, 32);
            kit.PropResistanceGraffiti = SavePropSprite("Prop_ResistanceGraffiti", PaintResistanceGraffiti(), 48, 48);
            kit.PropRubblePileA = SavePropSprite("Prop_RubblePileA", PaintRubblePile(96, 28, 17), 96, 28);
            kit.PropRubblePileB = SavePropSprite("Prop_RubblePileB", PaintRubblePile(56, 20, 43), 56, 20);
            kit.PropRebarChunk = SavePropSprite("Prop_RebarChunk", PaintRebarChunk(), 32, 40);
            kit.PropServerRack = SavePropSprite("Prop_ServerRack", PaintServerRack(), 40, 80);
            kit.PropCryoTank = SavePropSprite("Prop_CryoTank", PaintCryoTank(), 48, 88);
            kit.PropHangingCable = SavePropSprite("Prop_HangingCable", PaintHangingCable(), 16, 80, new Vector2(0.5f, 0.96f));
            kit.PropMetroRat = SavePropSprite("Prop_MetroRat", PaintMetroRat(), 16, 10, new Vector2(0.5f, 0.1f));
            kit.SoftParticleDisc = SavePropSprite("Vfx_SoftDustMote", PaintSoftMote(), 8, 8);

            AssetDatabase.SaveAssets();
            return kit;
        }

        // ───────────────────────────── 3D TILEABLE PIXEL TEXTURES (64x64 = 2x2 units @ 32 PPU) ─────────────────────────────

        private static Color32[] PaintDarkMassConcrete()
        {
            int s = 64;
            var px = Fill(s, s, Shadow1);
            // Large brutalist concrete form-work slabs (32x16 blocks with recessed tie-holes and diagonal cracks)
            for (int row = 0; row < 4; row++)
            {
                int y0 = row * 16;
                int offset = (row % 2) * 16;
                HLine(px, s, s, 0, y0, s, Shadow0);
                HLine(px, s, s, 0, y0 + 15, s, Shadow2);
                for (int col = 0; col < 2; col++)
                {
                    int x0 = (col * 32 + offset) % s;
                    VLine(px, s, s, x0, y0, 16, Shadow0);
                    // Formwork tie-rod holes
                    Rect(px, s, s, (x0 + 5) % s, y0 + 7, 2, 2, Shadow0);
                    Rect(px, s, s, (x0 + 25) % s, y0 + 7, 2, 2, Shadow0);
                    // Subtle weathered mineral patch
                    Rect(px, s, s, (x0 + 9) % s, y0 + 4, 11, 5, Shadow2);
                }
            }
            // Diagonal structural stress crack + water infiltration streak
            Line(px, s, s, 14, 60, 22, 40, Shadow0);
            Line(px, s, s, 22, 40, 19, 22, Shadow0);
            VLine(px, s, s, 44, 12, 34, Rust0);
            return px;
        }

        private static Color32[] PaintMetroTileWall()
        {
            int s = 64;
            var px = Fill(s, s, Conc0);
            // Classic subway ceramic tiles (16x8 bricks) with chipped tiles exposing dark mortar & Line 7 ochre band
            for (int row = 0; row < 8; row++)
            {
                int y0 = row * 8;
                bool ochreBand = row == 5;
                Color32 baseCol = ochreBand ? Line1 : ((row % 3 == 0) ? Conc1 : Conc0);
                Color32 hiCol = ochreBand ? Line2 : Conc2;
                Color32 grout = Shadow1;

                Rect(px, s, s, 0, y0, s, 8, baseCol);
                HLine(px, s, s, 0, y0, s, grout);
                HLine(px, s, s, 0, y0 + 7, s, hiCol);

                int shift = (row % 2) * 8;
                for (int col = 0; col < 4; col++)
                {
                    int x0 = (col * 16 + shift) % s;
                    VLine(px, s, s, x0, y0, 8, grout);
                    Set(px, s, s, (x0 + 2) % s, y0 + 6, hiCol);

                    // Chipped missing tile revealing raw dark concrete underneath
                    if ((row == 2 && col == 1) || (row == 6 && col == 3))
                    {
                        Rect(px, s, s, (x0 + 1) % s, y0 + 1, 14, 6, Shadow1);
                        Rect(px, s, s, (x0 + 3) % s, y0 + 2, 9, 3, Rust0);
                    }
                }
            }
            // Soot & rust drip from upper grout
            VLine(px, s, s, 25, 18, 24, Rust0);
            VLine(px, s, s, 26, 26, 16, Rust1);
            return px;
        }

        private static Color32[] PaintMetroPlatformCap()
        {
            int s = 64;
            var px = Fill(s, s, Conc1);
            // Platform floor top & front lip: worn yellow tactile safety strip (Line 7 ochre/amber) + concrete slabs
            for (int x = 0; x < s; x += 16)
            {
                VLine(px, s, s, x, 0, s, Shadow2);
                VLine(px, s, s, x + 1, 0, s, Lit0);
            }
            // Tactile yellow safety strip along front edge (top 14 rows & bottom 14 rows so top/front faces read crisply)
            Rect(px, s, s, 0, 48, s, 12, Line1);
            HLine(px, s, s, 0, 59, s, Line2);
            HLine(px, s, s, 0, 48, s, Line0);
            for (int x = 2; x < s; x += 6)
            {
                // Tactile bumps, with a few scuffed away
                if (x != 20 && x != 44)
                {
                    Rect(px, s, s, x, 51, 3, 6, Line2);
                    Set(px, s, s, x, 51, Line0);
                }
                else
                {
                    Rect(px, s, s, x, 50, 4, 7, Conc0);
                }
            }
            // Concrete wear & warm dust highlight
            Rect(px, s, s, 6, 22, 18, 10, Conc2);
            Rect(px, s, s, 36, 14, 20, 12, Lit0);
            Line(px, s, s, 30, 47, 34, 28, Shadow1);
            return px;
        }

        private static Color32[] PaintCrackedStructure()
        {
            int s = 64;
            var px = Fill(s, s, Conc1);
            for (int y = 0; y < s; y += 16)
            {
                HLine(px, s, s, 0, y, s, Shadow2);
                HLine(px, s, s, 0, y + 15, s, Lit0);
            }
            for (int x = 0; x < s; x += 32)
            {
                VLine(px, s, s, x, 0, s, Shadow2);
                VLine(px, s, s, x + 1, 0, s, Conc2);
            }
            // Exposed rebar patch on damaged edge
            Rect(px, s, s, 18, 20, 12, 8, Shadow1);
            HLine(px, s, s, 18, 23, 12, Rust2);
            HLine(px, s, s, 18, 26, 12, Rust1);
            Rect(px, s, s, 40, 38, 14, 9, Conc2);
            return px;
        }

        private static Color32[] PaintDomusRivetedPanel()
        {
            int s = 64;
            var px = Fill(s, s, Conc0);
            // Domus Corp heavy laboratory bulkhead panels (32x32 steel plates, chamfered seams, corner rivets, cyan conduit line)
            for (int py = 0; py < 2; py++)
            {
                for (int pxIdx = 0; pxIdx < 2; pxIdx++)
                {
                    int x0 = pxIdx * 32, y0 = py * 32;
                    Rect(px, s, s, x0 + 1, y0 + 1, 30, 30, Conc1);
                    Rect(px, s, s, x0 + 3, y0 + 4, 26, 24, Conc0);
                    HLine(px, s, s, x0 + 2, y0 + 30, 28, Conc2);
                    VLine(px, s, s, x0 + 2, y0 + 2, 28, Conc2);
                    HLine(px, s, s, x0, y0, 32, Shadow0);
                    VLine(px, s, s, x0, y0, 32, Shadow0);

                    // Corner rivets
                    int[] rx = { 4, 27 };
                    int[] ry = { 4, 27 };
                    foreach (int dx in rx)
                        foreach (int dy in ry)
                        {
                            Set(px, s, s, x0 + dx, y0 + dy, Lit1);
                            Set(px, s, s, x0 + dx + 1, y0 + dy - 1, Shadow1);
                        }
                }
            }
            // Subtle recessed technical trim band
            HLine(px, s, s, 0, 16, s, Shadow1);
            HLine(px, s, s, 0, 17, s, Cyan0);
            return px;
        }

        private static Color32[] PaintDomusFloorGrate()
        {
            int s = 64;
            var px = Fill(s, s, Shadow2);
            HLine(px, s, s, 0, 62, s, Lit1);
            HLine(px, s, s, 0, 61, s, Conc2);
            for (int y = 4; y < 58; y += 8)
            {
                HLine(px, s, s, 0, y, s, Conc1);
                for (int x = 2; x < s; x += 6)
                {
                    Rect(px, s, s, x, y + 2, 3, 4, Shadow0);
                }
            }
            return px;
        }

        private static Color32[] PaintRustShutter()
        {
            int s = 64;
            var px = Fill(s, s, Rust1);
            for (int y = 0; y < s; y += 6)
            {
                HLine(px, s, s, 0, y, s, Shadow0);
                HLine(px, s, s, 0, y + 1, s, Rust0);
                HLine(px, s, s, 0, y + 4, s, Rust2);
                HLine(px, s, s, 0, y + 5, s, Lit0);
            }
            VLine(px, s, s, 0, 0, s, Shadow1);
            VLine(px, s, s, 63, 0, s, Conc2);
            return px;
        }

        private static Color32[] PaintSteelCatwalk()
        {
            int s = 64;
            var px = Fill(s, s, Conc0);
            // Heavy industrial truss catwalk for one-way platforms
            Rect(px, s, s, 0, 56, s, 8, Conc2);
            HLine(px, s, s, 0, 63, s, Lit1);
            HLine(px, s, s, 0, 55, s, Shadow0);
            for (int x = 0; x < s; x += 16)
            {
                Line(px, s, s, x, 55, x + 15, 40, Conc1);
                Line(px, s, s, x + 15, 55, x, 40, Conc1);
                VLine(px, s, s, x, 38, 25, Shadow1);
            }
            return px;
        }

        private static Color32[] PaintBallastTrack()
        {
            int s = 64;
            var px = Fill(s, s, Shadow1);
            // Crushed gravel ballast + wooden sleepers + rusted steel rail + 3rd power rail
            for (int y = 0; y < 48; y += 4)
            {
                for (int x = (y % 8); x < s; x += 7)
                {
                    Rect(px, s, s, x, y, 3, 2, (x + y) % 3 == 0 ? Conc0 : Shadow2);
                }
            }
            // Sleepers every 12 px
            for (int x = 2; x < s; x += 12)
            {
                Rect(px, s, s, x, 44, 6, 14, Rust0);
                Rect(px, s, s, x + 1, 46, 4, 10, Rust1);
            }
            // Steel running rail + bright top flange
            Rect(px, s, s, 0, 56, s, 5, Conc1);
            HLine(px, s, s, 0, 61, s, Lit1);
            HLine(px, s, s, 0, 55, s, Shadow0);
            return px;
        }

        // ───────────────────────────── HERO OBJECTS & PROPS (32 PPU) ─────────────────────────────

        private static Color32[] PaintHeroDerailWagon()
        {
            // 288 x 112 px (9.0 x 3.5 world units) — overturned/derailed Line 7 commuter railcar!
            int w = 288, h = 112;
            var px = new Color32[w * h];

            // Undercarriage bogies & wheels resting in track pit
            Rect(px, w, h, 18, 2, 62, 16, Shadow0);
            Rect(px, w, h, 204, 2, 62, 16, Shadow0);
            Disc(px, w, h, 34, 12, 10, Conc0);
            Disc(px, w, h, 64, 12, 10, Conc0);
            Disc(px, w, h, 220, 12, 10, Conc0);
            Disc(px, w, h, 250, 12, 10, Conc0);

            // Main stainless/corrugated metro car body
            Rect(px, w, h, 6, 16, 276, 86, Conc0);
            Rect(px, w, h, 8, 20, 272, 78, Conc1);
            // Corrugated horizontal ribs below windows
            for (int y = 22; y < 44; y += 4)
            {
                HLine(px, w, h, 10, y, 268, Shadow2);
                HLine(px, w, h, 10, y + 2, 268, Conc2);
            }

            // Faded Line 7 Ochre livery stripe across full length
            Rect(px, w, h, 8, 45, 272, 9, Line0);
            Rect(px, w, h, 8, 47, 272, 5, Line1);
            HLine(px, w, h, 8, 51, 272, Line2);

            // Curved roof & walk-on top edge (matches collider top at y = 1.0 -> 3.5 units above -2.5 track bed!)
            Rect(px, w, h, 10, 96, 268, 12, Conc2);
            HLine(px, w, h, 12, 108, 264, Lit2);
            HLine(px, w, h, 10, 106, 268, Lit1);
            // Roof AC units
            Rect(px, w, h, 52, 107, 44, 5, Conc1);
            Rect(px, w, h, 180, 107, 44, 5, Conc1);

            // Shattered passenger windows (warm emergency interior glow bleeding from inside!)
            int[] winX = { 24, 62, 142, 180 };
            foreach (int wx in winX)
            {
                Rect(px, w, h, wx - 2, 56, 30, 30, Shadow0);
                Rect(px, w, h, wx, 58, 26, 26, Rust0);
                Rect(px, w, h, wx + 2, 60, 22, 20, Amber0);
                // Jagged broken glass shards at corners
                Line(px, w, h, wx, 82, wx + 8, 76, Lit1);
                Line(px, w, h, wx + 25, 60, wx + 18, 67, Lit1);
            }

            // Pried-open double sliding metro doors in center
            Rect(px, w, h, 100, 20, 34, 72, Shadow0);
            Rect(px, w, h, 102, 22, 11, 68, Conc1);
            Rect(px, w, h, 122, 22, 10, 68, Conc1);
            Rect(px, w, h, 113, 22, 9, 66, Shadow1); // dark gap into interior

            // Driver cab on right end with cracked windshield & dead destination board
            Rect(px, w, h, 228, 56, 44, 32, Shadow0);
            Rect(px, w, h, 231, 59, 38, 22, Shadow2);
            Rect(px, w, h, 232, 83, 34, 4, Amber1); // destination LED strip
            Line(px, w, h, 240, 60, 256, 78, Lit1);

            // Rust streaks & Resistance tag on lower hull
            for (int rx = 38; rx < 250; rx += 37)
            {
                VLine(px, w, h, rx, 24, 22, Rust1);
                VLine(px, w, h, rx + 1, 30, 16, Rust0);
            }
            return px;
        }

        private static Color32[] PaintHeroTicketBooth()
        {
            // 144 x 112 px (4.5 x 3.5 units) — armored glass & steel metro ticket booth
            int w = 144, h = 112;
            var px = new Color32[w * h];

            Rect(px, w, h, 2, 0, 140, 108, Shadow1);
            // Lower tiled counter wall
            Rect(px, w, h, 4, 2, 136, 42, Conc0);
            Rect(px, w, h, 6, 42, 132, 5, Conc2);
            HLine(px, w, h, 6, 46, 132, Lit1);
            // Line 7 ochre trim stripe
            Rect(px, w, h, 4, 32, 136, 5, Line1);

            // Three reinforced ticket windows with security bars & cracked glass
            for (int i = 0; i < 3; i++)
            {
                int wx = 12 + i * 42;
                Rect(px, w, h, wx, 50, 34, 44, Shadow0);
                Rect(px, w, h, wx + 2, 52, 30, 40, Shadow2);
                // Metal speak-grille + cash slot
                Disc(px, w, h, wx + 17, 68, 5, Conc1);
                Rect(px, w, h, wx + 10, 53, 14, 3, Shadow0);
                Line(px, w, h, wx + 4, 86, wx + 16, 74, Lit1);
            }

            // Overhanging booth cornice
            Rect(px, w, h, 0, 98, 144, 12, Conc1);
            HLine(px, w, h, 0, 109, 144, Lit1);
            Rect(px, w, h, 18, 101, 108, 6, Line0);
            return px;
        }

        private static Color32[] PaintHeroWarPrototypeCarcass()
        {
            // 128 x 160 px (4.0 x 5.0 units) — suspended Domus Corp shelved war-mecha chassis hanging from chains!
            int w = 128, h = 160;
            var px = new Color32[w * h];

            // Heavy crane hook & spreader beam at top
            Rect(px, w, h, 36, 142, 56, 8, Conc1);
            Rect(px, w, h, 58, 150, 12, 10, Conc2);
            Line(px, w, h, 40, 142, 32, 118, Conc2);
            Line(px, w, h, 88, 142, 96, 118, Conc2);

            // Broad armored mecha shoulders & ribcage (hollowed out, cables dangling)
            Rect(px, w, h, 18, 76, 92, 46, Shadow2);
            Rect(px, w, h, 24, 82, 80, 36, Conc1);
            Rect(px, w, h, 36, 90, 56, 24, Conc2);
            // Domus chest cavity open, exposing dark ribs & faint cyan conduits
            Rect(px, w, h, 46, 74, 36, 26, Shadow0);
            for (int ry = 78; ry < 98; ry += 5)
            {
                HLine(px, w, h, 48, ry, 32, Conc1);
            }
            VLine(px, w, h, 62, 50, 44, Cyan0);
            VLine(px, w, h, 66, 44, 48, Rust1);

            // Lowered powerless multi-optic war head
            Rect(px, w, h, 48, 102, 32, 20, Shadow1);
            Rect(px, w, h, 52, 106, 24, 13, Conc1);
            Rect(px, w, h, 56, 110, 5, 3, Cyan0);
            Rect(px, w, h, 67, 110, 5, 3, Shadow0);

            // One massive severed siege-arm hanging on left; missing right arm with dangling conduits
            Rect(px, w, h, 8, 36, 18, 52, Conc0);
            Rect(px, w, h, 10, 40, 13, 44, Conc1);
            Rect(px, w, h, 6, 18, 20, 20, Rust1); // hydraulic claw

            // Dangling spine & cables below waist
            Rect(px, w, h, 54, 52, 20, 24, Conc0);
            for (int c = 0; c < 5; c++)
            {
                int cx = 44 + c * 9;
                VLine(px, w, h, cx, 8 + (c % 3) * 8, 46, c == 2 ? Cyan0 : Shadow0);
            }
            return px;
        }

        private static Color32[] PaintHeroGenerator()
        {
            int w = 64, h = 64;
            var px = new Color32[w * h];
            Rect(px, w, h, 4, 0, 56, 8, Shadow1);
            Rect(px, w, h, 8, 8, 48, 44, Rust1);
            Rect(px, w, h, 11, 11, 42, 38, Line1);
            // Cooling grille
            for (int y = 16; y < 42; y += 4) HLine(px, w, h, 14, y, 20, Shadow0);
            // Warm glowing gauge & exhaust pipe
            Rect(px, w, h, 38, 26, 12, 14, Shadow0);
            Rect(px, w, h, 40, 28, 8, 10, Amber2);
            Rect(px, w, h, 14, 52, 8, 11, Conc1);
            return px;
        }

        private static Color32[] PaintTurnstile()
        {
            int w = 32, h = 32;
            var px = new Color32[w * h];
            Rect(px, w, h, 4, 0, 20, 24, Conc1);
            Rect(px, w, h, 6, 2, 16, 20, Conc2);
            HLine(px, w, h, 4, 24, 20, Lit1);
            Line(px, w, h, 22, 18, 30, 14, Lit1);
            Line(px, w, h, 22, 16, 29, 8, Conc2);
            Set(px, w, h, 19, 21, Mark1); // locked red reader LED
            return px;
        }

        private static Color32[] PaintMetroBench()
        {
            int w = 64, h = 24;
            var px = new Color32[w * h];
            Rect(px, w, h, 8, 0, 4, 10, Shadow1);
            Rect(px, w, h, 52, 0, 4, 10, Shadow1);
            Rect(px, w, h, 2, 9, 60, 4, Line1);
            HLine(px, w, h, 2, 12, 60, Line2);
            for (int s = 0; s < 4; s++)
            {
                Rect(px, w, h, 4 + s * 15, 13, 12, 9, Conc1);
                HLine(px, w, h, 4 + s * 15, 21, 12, Conc2);
            }
            return px;
        }

        private static Color32[] PaintStationClock()
        {
            int w = 24, h = 24;
            var px = new Color32[w * h];
            Disc(px, w, h, 12, 12, 10, Shadow1);
            Disc(px, w, h, 12, 12, 8, Lit1);
            // Frozen hands at 03:42 (time of the Collapse)
            Line(px, w, h, 12, 12, 17, 12, Shadow0);
            Line(px, w, h, 12, 12, 8, 16, Shadow0);
            return px;
        }

        private static Color32[] PaintLine7Sign()
        {
            int w = 160, h = 28;
            var px = new Color32[w * h];
            Rect(px, w, h, 0, 0, w, h, Shadow1);
            Rect(px, w, h, 2, 2, w - 4, h - 4, Shadow2);
            // Line 7 ochre badge on left
            Rect(px, w, h, 4, 4, 24, 20, Line1);
            Rect(px, w, h, 11, 19, 10, 2, Shadow0);
            Line(px, w, h, 19, 19, 13, 7, Shadow0);
            // Simulated crisp pixel lettering bars "VALE-CINZA // LINHA 7"
            for (int lx = 34; lx < 148; lx += 7)
            {
                if (lx == 90) continue;
                Rect(px, w, h, lx, 11, 5, 7, Lit2);
            }
            HLine(px, w, h, 2, 2, w - 4, Line1);
            return px;
        }

        private static Color32[] PaintNetworkMap()
        {
            int w = 48, h = 36;
            var px = new Color32[w * h];
            Rect(px, w, h, 0, 0, w, h, Conc1);
            Rect(px, w, h, 2, 2, w - 4, h - 4, Lit1);
            Line(px, w, h, 6, 8, 40, 28, Line1);
            Line(px, w, h, 8, 28, 42, 12, Cyan0);
            Line(px, w, h, 22, 4, 26, 31, Mark1);
            // Torn bottom-right corner
            Rect(px, w, h, 34, 2, 12, 10, Conc0);
            return px;
        }

        private static Color32[] PaintTornPoster(int variant)
        {
            int w = 24, h = 32;
            var px = new Color32[w * h];
            Color32 accent = variant == 0 ? Cyan0 : Mark0;
            Rect(px, w, h, 1, 4, 22, 27, Lit0);
            Rect(px, w, h, 3, 14, 18, 14, accent);
            // Jagged torn lower edge
            for (int x = 1; x < 23; x++)
            {
                int tear = (x * 5 + variant * 3) % 6;
                for (int y = 0; y < 4 + tear; y++) px[y * w + x] = new Color32(0, 0, 0, 0);
            }
            return px;
        }

        private static Color32[] PaintResistanceGraffiti()
        {
            // Sprayed crimson ring broken by an upward lightning/spark slash ("A Fagulha na Garoa")
            int w = 48, h = 48;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(24, 25));
                    if (d >= 12f && d <= 16.2f)
                    {
                        Set(px, w, h, x, y, d < 14.2f ? Mark1 : Mark0);
                    }
                }
            }
            // Diagonal slash & paint drips
            for (int t = -2; t <= 2; t++)
            {
                Line(px, w, h, 11 + t, 10, 37 + t, 40, Mathf.Abs(t) <= 1 ? Mark1 : Mark0);
            }
            VLine(px, w, h, 18, 4, 9, Mark0);
            VLine(px, w, h, 30, 5, 8, Mark0);
            return px;
        }

        private static Color32[] PaintRubblePile(int w, int h, int seed)
        {
            var px = new Color32[w * h];
            var rng = new System.Random(seed);
            int chunks = w / 7;
            for (int i = 0; i < chunks; i++)
            {
                float t = (i + 0.5f) / chunks;
                int cx = Mathf.RoundToInt(Mathf.Lerp(6, w - 6, t));
                int maxH = Mathf.RoundToInt(Mathf.Sin(t * Mathf.PI) * (h - 5)) + 5;
                int rw = rng.Next(7, 15);
                int rh = rng.Next(4, Mathf.Max(6, maxH));
                Rect(px, w, h, cx - rw / 2, 0, rw, rh, Conc0);
                Rect(px, w, h, cx - rw / 2 + 1, 2, rw - 2, rh - 3, Conc1);
                HLine(px, w, h, cx - rw / 2 + 1, rh - 1, rw - 2, Lit0);
            }
            return px;
        }

        private static Color32[] PaintRebarChunk()
        {
            int w = 32, h = 40;
            var px = new Color32[w * h];
            Rect(px, w, h, 4, 0, 24, 16, Conc0);
            Rect(px, w, h, 6, 2, 20, 12, Conc1);
            Line(px, w, h, 10, 15, 6, 36, Rust2);
            Line(px, w, h, 16, 15, 18, 38, Rust1);
            Line(px, w, h, 22, 14, 27, 31, Rust2);
            return px;
        }

        private static Color32[] PaintServerRack()
        {
            int w = 40, h = 80;
            var px = new Color32[w * h];
            Rect(px, w, h, 2, 0, 36, 78, Shadow1);
            Rect(px, w, h, 4, 2, 32, 74, Conc0);
            for (int y = 8; y < 70; y += 9)
            {
                Rect(px, w, h, 7, y, 26, 6, Shadow0);
                Set(px, w, h, 10, y + 3, Cyan1);
                Set(px, w, h, 13, y + 3, Cyan2);
                if (y % 18 == 8) Set(px, w, h, 29, y + 3, Amber1);
            }
            return px;
        }

        private static Color32[] PaintCryoTank()
        {
            int w = 48, h = 88;
            var px = new Color32[w * h];
            Rect(px, w, h, 6, 0, 36, 14, Conc0);
            Rect(px, w, h, 6, 74, 36, 12, Conc1);
            Rect(px, w, h, 10, 14, 28, 60, Cyan0);
            Rect(px, w, h, 14, 16, 18, 56, Cyan1);
            VLine(px, w, h, 16, 18, 52, Cyan2);
            return px;
        }

        private static Color32[] PaintHangingCable()
        {
            int w = 16, h = 80;
            var px = new Color32[w * h];
            for (int y = 6; y < h; y++)
            {
                int sway = Mathf.RoundToInt(Mathf.Sin((h - y) * 0.06f) * 2.5f);
                Rect(px, w, h, 7 + sway, y, 2, 1, Shadow0);
                Set(px, w, h, 9 + sway, y, Conc1);
            }
            // Exposed copper tip
            Set(px, w, h, 8, 4, Amber2);
            Set(px, w, h, 8, 5, Rust2);
            return px;
        }

        private static Color32[] PaintMetroRat()
        {
            int w = 16, h = 10;
            var px = new Color32[w * h];
            Line(px, w, h, 1, 3, 5, 2, Rust1); // tail
            Rect(px, w, h, 5, 1, 7, 4, Shadow2);
            Rect(px, w, h, 11, 2, 3, 3, Conc0);
            Set(px, w, h, 13, 4, Amber2); // tiny glint eye
            return px;
        }

        private static Color32[] PaintSoftMote()
        {
            int w = 8, h = 8;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(4f, 4f)) / 4f;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(1f - d) * 255f);
                    px[y * w + x] = new Color32(255, 255, 255, a);
                }
            }
            return px;
        }

        // ───────────────────────────── MATERIAL & TEXTURE ASSET BUILDERS ─────────────────────────────

        private static Material BuildLit3DMaterial(string matName, Color32[] pixels, float smoothness, float metallic)
        {
            string texPath = $"{TexDir}/{matName}_Albedo.png";
            string normPath = $"{TexDir}/{matName}_Normal.png";
            WriteTileTexture(texPath, pixels, 64, 64, isNormal: false);
            WriteTileTexture(normPath, BuildTileNormalMap(pixels, 64, 64), 64, 64, isNormal: true);

            var albedo = AssetDatabase.LoadAssetAtPath<Texture2D>(texPath);
            var normal = AssetDatabase.LoadAssetAtPath<Texture2D>(normPath);

            string matPath = $"{MatDir}/{matName}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = LoadOrCreateMat(matPath, shader);
            mat.SetTexture("_BaseMap", albedo);
            mat.SetColor("_BaseColor", Color.white);
            mat.SetFloat("_Smoothness", smoothness);
            mat.SetFloat("_Metallic", metallic);
            if (normal != null)
            {
                mat.EnableKeyword("_NORMALMAP");
                mat.SetTexture("_BumpMap", normal);
                mat.SetFloat("_BumpScale", 0.9f);
            }
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material BuildTransparentLitMaterial(string matName, Texture2D albedo, Color tint)
        {
            string matPath = $"{MatDir}/{matName}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = LoadOrCreateMat(matPath, shader);
            mat.SetTexture("_BaseMap", albedo);
            mat.SetColor("_BaseColor", tint);
            mat.SetFloat("_Surface", 1f); // Transparent
            mat.SetFloat("_Blend", 0f);   // Alpha
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material BuildTransparentUnlitMaterial(string matName, Color color)
        {
            string matPath = $"{MatDir}/{matName}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Sprites/Default");
            var mat = LoadOrCreateMat(matPath, shader);
            mat.SetColor("_BaseColor", color);
            mat.SetFloat("_Surface", 1f);
            mat.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
            mat.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
            mat.SetInt("_ZWrite", 0);
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.renderQueue = (int)UnityEngine.Rendering.RenderQueue.Transparent;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material BuildUnlit3DMaterial(string matName, Color color)
        {
            string matPath = $"{MatDir}/{matName}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
            var mat = LoadOrCreateMat(matPath, shader);
            mat.SetColor("_BaseColor", color);
            mat.color = color;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material BuildEmissive3DMaterial(string matName, Color baseCol, float hdrMultiplier)
        {
            string matPath = $"{MatDir}/{matName}.mat";
            var shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
            var mat = LoadOrCreateMat(matPath, shader);
            mat.SetColor("_BaseColor", baseCol);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", baseCol * hdrMultiplier);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material BuildVolumetricMaterial(string matName, Color beamCol, float sharpness, float falloff)
        {
            string matPath = $"{MatDir}/{matName}.mat";
            var shader = Shader.Find("UnderTheRain/VolumetricBeam25D") ?? Shader.Find("Sprites/Default");
            var mat = LoadOrCreateMat(matPath, shader);
            mat.SetColor("_BeamColor", beamCol);
            mat.SetFloat("_ConeSharpness", sharpness);
            mat.SetFloat("_VerticalFalloff", falloff);
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static Material LoadOrCreateMat(string path, Shader shader)
        {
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
            return mat;
        }

        private static Sprite SavePropSprite(string name, Color32[] pixels, int w, int h, Vector2? customPivot = null)
        {
            string path = $"{TexDir}/{name}.png";
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            File.WriteAllBytes(path, png);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = Ppu;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;

                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = customPivot ?? new Vector2(0.5f, 0.5f);
                settings.spriteMeshType = SpriteMeshType.FullRect;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void WriteTileTexture(string path, Color32[] pixels, int w, int h, bool isNormal)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            File.WriteAllBytes(path, png);

            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceSynchronousImport);
            var importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = isNormal ? TextureImporterType.NormalMap : TextureImporterType.Default;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Point;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }

        private static Color32[] BuildTileNormalMap(Color32[] src, int w, int h)
        {
            var nrm = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float l = TileLum(src, w, h, x - 1, y);
                    float r = TileLum(src, w, h, x + 1, y);
                    float d = TileLum(src, w, h, x, y - 1);
                    float u = TileLum(src, w, h, x, y + 1);
                    Vector3 n = new Vector3((l - r) * 1.6f, (d - u) * 1.6f, 1f).normalized;
                    nrm[y * w + x] = new Color32(
                        (byte)Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f),
                        255);
                }
            }
            return nrm;
        }

        private static float TileLum(Color32[] src, int w, int h, int x, int y)
        {
            int wx = ((x % w) + w) % w;
            int wy = ((y % h) + h) % h;
            Color32 c = src[wy * w + wx];
            return (c.r * 0.299f + c.g * 0.587f + c.b * 0.114f) / 255f;
        }

        // ───────────────────────────── PIXEL RASTER PRIMITIVES ─────────────────────────────
        private static Color32[] Fill(int w, int h, Color32 c)
        {
            var arr = new Color32[w * h];
            for (int i = 0; i < arr.Length; i++) arr[i] = c;
            return arr;
        }

        private static void Set(Color32[] buf, int w, int h, int x, int y, Color32 c)
        {
            if (x >= 0 && x < w && y >= 0 && y < h) buf[y * w + x] = c;
        }

        private static void Rect(Color32[] buf, int w, int h, int x, int y, int rw, int rh, Color32 c)
        {
            for (int dy = 0; dy < rh; dy++)
                for (int dx = 0; dx < rw; dx++)
                    Set(buf, w, h, x + dx, y + dy, c);
        }

        private static void HLine(Color32[] buf, int w, int h, int x, int y, int len, Color32 c)
        {
            for (int i = 0; i < len; i++) Set(buf, w, h, x + i, y, c);
        }

        private static void VLine(Color32[] buf, int w, int h, int x, int y, int len, Color32 c)
        {
            for (int i = 0; i < len; i++) Set(buf, w, h, x, y + i, c);
        }

        private static void Line(Color32[] buf, int w, int h, int x0, int y0, int x1, int y1, Color32 c)
        {
            int steps = Mathf.Max(Mathf.Abs(x1 - x0), Mathf.Abs(y1 - y0), 1);
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                Set(buf, w, h, Mathf.RoundToInt(Mathf.Lerp(x0, x1, t)), Mathf.RoundToInt(Mathf.Lerp(y0, y1, t)), c);
            }
        }

        private static void Disc(Color32[] buf, int w, int h, int cx, int cy, int r, Color32 c)
        {
            for (int dy = -r; dy <= r; dy++)
                for (int dx = -r; dx <= r; dx++)
                    if (dx * dx + dy * dy <= r * r) Set(buf, w, h, cx + dx, cy + dy, c);
        }

        private static Color32 Hex(int rgb)
            => new Color32((byte)((rgb >> 16) & 0xFF), (byte)((rgb >> 8) & 0xFF), (byte)(rgb & 0xFF), 255);
    }
}
