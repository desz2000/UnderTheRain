using System;
using System.IO;
using UnityEditor;
using UnityEngine;

namespace UnderTheRain.Editor
{
    /// <summary>
    /// Double-A 64-PPU High-Density Texture & Hero-Prop Atelier for Zone 0 (Estação Vale-Cinza Linha 7 + Domus Lab).
    /// Upgrades texel density from 32 PPU to 64 PPU (4x more pixels per square unit! 1280x720 pixel grid on Z = 0):
    /// - Tileable 128x128 3D surface textures (= 2x2 world units @ 64 PPU) with intricate hand-crafted mortar,
    ///   chipped subway ceramic glaze, exposed red brick & rusted rebar under damaged plaster, tactile yellow safety bumps,
    ///   Domus Corp double-riveted steel bulkheads with cable conduits, steel truss catwalks, and wet ballast sleepers.
    /// - Monumental 64-PPU Hero Objects:
    ///   * HeroDerailWagon (576x224 px): passenger straps, seats, shattered glass shards, warm emergency lighting inside,
    ///     corrugated stainless ribs, rusted bogie suspension springs, Line 7 livery & numbers, pried double doors.
    ///   * HeroTicketBooth (288x224 px): interior desk, CRT monitor, reinforced security mesh, speak-grilles, Line 7 frieze.
    ///   * HeroWarPrototypeCarcass (256x320 px): colossal Domus war-mecha suspended on dual chains, exposed titanium spine,
    ///     armored shoulder pauldrons, multi-lens optic head, massive hydraulic siege claw, dangling sparking conduits.
    ///   * HeroEmergencyGenerator (128x128 px), Server Rack (80x160 px), Cryo Tank (96x176 px), Vending Machine (96x144 px).
    /// </summary>
    public static class Prologue25DTextureAtelier
    {
        public const int Ppu = 64;
        public const string TexDir = "Assets/_Project/Art/Textures25D/Prologue";
        public const string MatDir = "Assets/_Project/Art/Materials/Prologue25D";
        public const string MeshDir = "Assets/_Project/Art/Meshes/Prologue25D";

        // ── Art Bible §5.2 Hue-Shifted 32-Color AA Palette ──
        public static readonly Color32 Shadow0 = Hex(0x080B12);
        public static readonly Color32 Shadow1 = Hex(0x101624);
        public static readonly Color32 Shadow2 = Hex(0x1A2436);
        public static readonly Color32 Shadow3 = Hex(0x233044);

        public static readonly Color32 Conc0   = Hex(0x2B3547);
        public static readonly Color32 Conc1   = Hex(0x3D4959);
        public static readonly Color32 Conc2   = Hex(0x555E6B);
        public static readonly Color32 Conc3   = Hex(0x6E757C);

        public static readonly Color32 Lit0    = Hex(0x84877C);
        public static readonly Color32 Lit1    = Hex(0xADA791);
        public static readonly Color32 Lit2    = Hex(0xD6CBA8);
        public static readonly Color32 Lit3    = Hex(0xEFE5C8);

        public static readonly Color32 Rust0   = Hex(0x2E1B18);
        public static readonly Color32 Rust1   = Hex(0x542D22);
        public static readonly Color32 Rust2   = Hex(0x87462B);
        public static readonly Color32 Rust3   = Hex(0xB86739);

        public static readonly Color32 Line0   = Hex(0x4D3F20);
        public static readonly Color32 Line1   = Hex(0x7D6B39);
        public static readonly Color32 Line2   = Hex(0xB0984F);
        public static readonly Color32 Line3   = Hex(0xDEC371);

        public static readonly Color32 Amber0  = Hex(0xBA7224);
        public static readonly Color32 Amber1  = Hex(0xF0B45C);
        public static readonly Color32 Amber2  = Hex(0xFFE099);

        public static readonly Color32 Cyan0   = Hex(0x175861);
        public static readonly Color32 Cyan1   = Hex(0x4ECDC4);
        public static readonly Color32 Cyan2   = Hex(0xC2FFF6);

        public static readonly Color32 Mark0   = Hex(0x6E2722);
        public static readonly Color32 Mark1   = Hex(0xAD3B34);
        public static readonly Color32 Mark2   = Hex(0xDE584E);

        public sealed class PrologueKitAssets
        {
            public Material DarkMassConcreteMat;
            public Material MetroTileWallMat;
            public Material MetroPlatformCapMat;
            public Material CrackedConcreteStructureMat;
            public Material DomusRivetedPanelMat;
            public Material DomusFloorGrateMat;
            public Material RustShutterMat;
            public Material SteelCatwalkMat;
            public Material BallastTrackMat;
            public Material WetReflectiveFloorMat;
            public Material ForegroundSilhouetteMat;
            public Material TransparentFakeWallMat;
            public Material TransparentGlassMat;

            public Material AmberEmissiveMat;
            public Material CyanEmissiveMat;
            public Material RedAlertEmissiveMat;
            public Material VolumetricAmberBeamMat;
            public Material VolumetricCoolShaftMat;
            public Material VolumetricCyanBeamMat;

            public Material LitPropSpriteMat;

            public Sprite HeroDerailWagon;
            public Sprite HeroTicketBooth;
            public Sprite HeroWarPrototypeCarcass;
            public Sprite HeroEmergencyGenerator;
            public Sprite PropVendingMachine;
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

            // 1. High-Density 128x128 3D Surface Materials (= 2x2 units @ 64 PPU!)
            kit.DarkMassConcreteMat = BuildLit3DMaterial("Mat_DarkMassConcrete", PaintDarkMassConcrete128(), smoothness: 0.16f, metallic: 0.06f);
            kit.MetroTileWallMat = BuildLit3DMaterial("Mat_MetroTileWall", PaintMetroTileWall128(), smoothness: 0.42f, metallic: 0.10f);
            kit.MetroPlatformCapMat = BuildLit3DMaterial("Mat_MetroPlatformCap", PaintMetroPlatformCap128(), smoothness: 0.28f, metallic: 0.08f);
            kit.CrackedConcreteStructureMat = BuildLit3DMaterial("Mat_CrackedConcreteStructure", PaintCrackedStructure128(), smoothness: 0.20f, metallic: 0.06f);
            kit.DomusRivetedPanelMat = BuildLit3DMaterial("Mat_DomusRivetedPanel", PaintDomusRivetedPanel128(), smoothness: 0.56f, metallic: 0.48f);
            kit.DomusFloorGrateMat = BuildLit3DMaterial("Mat_DomusFloorGrate", PaintDomusFloorGrate128(), smoothness: 0.50f, metallic: 0.45f);
            kit.RustShutterMat = BuildLit3DMaterial("Mat_RustShutter", PaintRustShutter128(), smoothness: 0.32f, metallic: 0.38f);
            kit.SteelCatwalkMat = BuildLit3DMaterial("Mat_SteelCatwalk", PaintSteelCatwalk128(), smoothness: 0.52f, metallic: 0.55f);
            kit.BallastTrackMat = BuildLit3DMaterial("Mat_BallastTrack", PaintBallastTrack128(), smoothness: 0.22f, metallic: 0.24f);
            kit.WetReflectiveFloorMat = BuildLit3DMaterial("Mat_WetPuddleStrip", PaintWetPuddleStrip128(), smoothness: 0.88f, metallic: 0.25f);
            kit.ForegroundSilhouetteMat = BuildUnlit3DMaterial("Mat_ForegroundSilhouette", new Color(0.012f, 0.016f, 0.028f, 1f));
            kit.TransparentFakeWallMat = BuildTransparentLitMaterial("Mat_FakeWall3D", kit.DarkMassConcreteMat.mainTexture as Texture2D, Color.white);
            kit.TransparentGlassMat = BuildTransparentUnlitMaterial("Mat_LabObservationGlass", new Color(0.16f, 0.46f, 0.52f, 0.24f));

            // 2. HDR Emissives & Volumetric Beams
            kit.AmberEmissiveMat = BuildEmissive3DMaterial("Mat_AmberEmissiveHDR", new Color(0.96f, 0.70f, 0.32f, 1f), 2.9f);
            kit.CyanEmissiveMat = BuildEmissive3DMaterial("Mat_CyanEmissiveHDR", new Color(0.306f, 0.84f, 0.80f, 1f), 3.1f);
            kit.RedAlertEmissiveMat = BuildEmissive3DMaterial("Mat_RedAlertEmissiveHDR", new Color(0.90f, 0.26f, 0.24f, 1f), 2.8f);

            kit.VolumetricAmberBeamMat = BuildVolumetricMaterial("Mat_VolumetricAmber", new Color(0.96f, 0.72f, 0.36f, 0.15f), 1.85f, 1.25f);
            kit.VolumetricCoolShaftMat = BuildVolumetricMaterial("Mat_VolumetricCoolCrack", new Color(0.58f, 0.75f, 0.96f, 0.14f), 1.55f, 1.10f);
            kit.VolumetricCyanBeamMat = BuildVolumetricMaterial("Mat_VolumetricCyanLab", new Color(0.32f, 0.88f, 0.84f, 0.15f), 1.75f, 1.20f);

            // 3. Double-A 64-PPU Hero Props & Environmental Detail Assets
            kit.HeroDerailWagon = SavePropSprite("Hero_DerailWagon", PaintHeroDerailWagonAA(), 576, 224);
            kit.HeroTicketBooth = SavePropSprite("Hero_TicketBooth", PaintHeroTicketBoothAA(), 288, 224);
            kit.HeroWarPrototypeCarcass = SavePropSprite("Hero_WarPrototypeCarcass", PaintHeroWarPrototypeCarcassAA(), 256, 320);
            kit.HeroEmergencyGenerator = SavePropSprite("Hero_EmergencyGenerator", PaintHeroGeneratorAA(), 128, 128);

            kit.PropVendingMachine = SavePropSprite("Prop_VendingMachine", PaintVendingMachineAA(), 88, 136);
            kit.PropTurnstile = SavePropSprite("Prop_Turnstile", PaintTurnstileAA(), 64, 64);
            kit.PropMetroBench = SavePropSprite("Prop_MetroBench", PaintMetroBenchAA(), 128, 48);
            kit.PropStationClock = SavePropSprite("Prop_StationClock", PaintStationClockAA(), 48, 48);
            kit.PropLine7Sign = SavePropSprite("Prop_Line7Sign", PaintLine7SignAA(), 320, 56);
            kit.PropNetworkMap = SavePropSprite("Prop_NetworkMap", PaintNetworkMapAA(), 96, 72);
            kit.PropTornPosterA = SavePropSprite("Prop_TornPosterA", PaintTornPosterAA(0), 48, 64);
            kit.PropTornPosterB = SavePropSprite("Prop_TornPosterB", PaintTornPosterAA(1), 48, 64);
            kit.PropResistanceGraffiti = SavePropSprite("Prop_ResistanceGraffiti", PaintResistanceGraffitiAA(), 96, 96);
            kit.PropRubblePileA = SavePropSprite("Prop_RubblePileA", PaintRubblePileAA(192, 56, 17), 192, 56);
            kit.PropRubblePileB = SavePropSprite("Prop_RubblePileB", PaintRubblePileAA(112, 40, 43), 112, 40);
            kit.PropRebarChunk = SavePropSprite("Prop_RebarChunk", PaintRebarChunkAA(), 64, 80);
            kit.PropServerRack = SavePropSprite("Prop_ServerRack", PaintServerRackAA(), 80, 160);
            kit.PropCryoTank = SavePropSprite("Prop_CryoTank", PaintCryoTankAA(), 96, 176);
            kit.PropHangingCable = SavePropSprite("Prop_HangingCable", PaintHangingCableAA(), 32, 160, new Vector2(0.5f, 0.96f));
            kit.PropMetroRat = SavePropSprite("Prop_MetroRat", PaintMetroRatAA(), 32, 20, new Vector2(0.5f, 0.1f));
            kit.SoftParticleDisc = SavePropSprite("Vfx_SoftDustMote", PaintSoftMote(), 16, 16);

            AssetDatabase.SaveAssets();
            return kit;
        }

        // ═════════════════════════════════════════════════════════════════════════════
        // 128x128 TILEABLE 3D PIXEL TEXTURES (64 PPU = 2x2 WORLD UNITS)
        // ═════════════════════════════════════════════════════════════════════════════

        private static Color32[] PaintDarkMassConcrete128()
        {
            int s = 128;
            var px = Fill(s, s, Shadow1);
            var rng = new System.Random(101);

            // Brutalist poured-concrete formwork panels (64x32) with tie-rod cones, aggregate pitting & hairline fractures
            for (int row = 0; row < 4; row++)
            {
                int y0 = row * 32;
                int shift = (row % 2) * 32;
                HLine(px, s, s, 0, y0, s, Shadow0);
                HLine(px, s, s, 0, y0 + 1, s, Shadow0);
                HLine(px, s, s, 0, y0 + 31, s, Shadow3);
                HLine(px, s, s, 0, y0 + 30, s, Shadow2);

                for (int col = 0; col < 2; col++)
                {
                    int x0 = (col * 64 + shift) % s;
                    VLine(px, s, s, x0, y0, 32, Shadow0);
                    VLine(px, s, s, (x0 + 1) % s, y0, 32, Shadow2);

                    // Recessed tie-rod pockets with subtle bottom rim catch-light
                    foreach (int tx in new[] { 10, 52 })
                    {
                        int hx = (x0 + tx) % s;
                        Rect(px, s, s, hx, y0 + 14, 4, 4, Shadow0);
                        HLine(px, s, s, hx, y0 + 13, 4, Shadow3);
                    }

                    // Organic concrete mineral mottling clusters (not random 1px noise: deliberate 3-6px clusters!)
                    for (int m = 0; m < 7; m++)
                    {
                        int mx = (x0 + 6 + rng.Next(48)) % s;
                        int my = y0 + 4 + rng.Next(22);
                        int mw = rng.Next(3, 8);
                        Rect(px, s, s, mx, my, mw, 2, m % 2 == 0 ? Shadow2 : Shadow0);
                    }
                }
            }
            // Branching structural crack + rust mineral weep
            Line(px, s, s, 28, 120, 42, 82, Shadow0);
            Line(px, s, s, 42, 82, 37, 44, Shadow0);
            Line(px, s, s, 42, 82, 53, 66, Shadow0);
            VLine(px, s, s, 88, 22, 72, Rust0);
            VLine(px, s, s, 89, 34, 54, Rust1);
            return px;
        }

        private static Color32[] PaintMetroTileWall128()
        {
            int s = 128;
            var px = Fill(s, s, Shadow1);

            // Authentic glazed subway ceramic brickwork (16x8 tiles -> 16 rows x 8 cols in 128x128!)
            // Includes Line 7 double ochre stripe band, specular glaze highlights, grout staining, and spalled patches exposing dark brick/rebar
            for (int row = 0; row < 16; row++)
            {
                int y0 = row * 8;
                bool ochreMain = (row == 10 || row == 11);
                bool ochreTrim = (row == 9 || row == 12);

                Color32 baseCol = ochreMain ? Line1 : ochreTrim ? Line0 : ((row % 4 == 0) ? Conc2 : (row % 2 == 0 ? Conc1 : Conc0));
                Color32 glazeHi = ochreMain ? Line3 : ochreTrim ? Line2 : Conc3;
                Color32 bottomShade = ochreMain ? Line0 : Shadow2;

                int shift = (row % 2) * 8;
                for (int col = 0; col < 8; col++)
                {
                    int x0 = (col * 16 + shift) % s;
                    // Check if tile is chipped/missing (exposing raw concrete & rust mortar cavity!)
                    bool spalled = (row == 4 && (col == 2 || col == 3)) || (row == 5 && col == 2) || (row == 13 && col == 6);
                    if (spalled)
                    {
                        Rect(px, s, s, x0, y0, 15, 7, Shadow0);
                        Rect(px, s, s, (x0 + 2) % s, y0 + 1, 11, 5, Shadow1);
                        HLine(px, s, s, (x0 + 3) % s, y0 + 3, 9, Rust1);
                        continue;
                    }

                    // Individual glazed ceramic tile with bevel, specular corner glint & recessed mortar joint
                    Rect(px, s, s, (x0 + 1) % s, y0 + 1, 14, 6, baseCol);
                    HLine(px, s, s, (x0 + 2) % s, y0 + 6, 12, glazeHi);
                    VLine(px, s, s, (x0 + 1) % s, y0 + 2, 4, glazeHi);
                    HLine(px, s, s, (x0 + 1) % s, y0 + 1, 14, bottomShade);
                    // Tiny ceramic glaze glint dot
                    Set(px, s, s, (x0 + 3) % s, y0 + 5, ochreMain ? Lit3 : Lit1);
                }
            }

            // Water infiltration & rust stains dripping down grout joints
            for (int dx = 0; dx < 3; dx++)
            {
                VLine(px, s, s, 49 + dx, 24 + dx * 6, 48 - dx * 8, dx == 1 ? Rust1 : Rust0);
                VLine(px, s, s, 102 + dx, 50 + dx * 5, 42 - dx * 8, Rust0);
            }
            return px;
        }

        private static Color32[] PaintMetroPlatformCap128()
        {
            int s = 128;
            var px = Fill(s, s, Conc1);

            // Cut granite platform coping slabs (32px wide joints) + detailed tactile yellow safety blister tiles + chipped lip
            for (int x = 0; x < s; x += 32)
            {
                VLine(px, s, s, x, 0, s, Shadow0);
                VLine(px, s, s, x + 1, 0, s, Shadow2);
                VLine(px, s, s, x + 2, 0, s, Lit1);
            }

            // Yellow tactile safety strip (rows 96..120) with 3x3 raised blister domes & shadows!
            Rect(px, s, s, 0, 96, s, 24, Line1);
            HLine(px, s, s, 0, 119, s, Line3);
            HLine(px, s, s, 0, 118, s, Line2);
            HLine(px, s, s, 0, 96, s, Line0);
            HLine(px, s, s, 0, 95, s, Shadow1);

            for (int by = 100; by <= 112; by += 6)
            {
                for (int bx = 3; bx < s - 2; bx += 6)
                {
                    // Worn/scuffed section around x=42..54 and x=94..102
                    if ((bx >= 42 && bx <= 54) || (bx >= 94 && bx <= 100))
                    {
                        Rect(px, s, s, bx, by, 4, 4, Conc0);
                        continue;
                    }
                    Rect(px, s, s, bx, by, 3, 3, Line2);
                    Set(px, s, s, bx + 1, by + 2, Line3);
                    Set(px, s, s, bx + 1, by, Line0);
                }
            }

            // Granite overhang lip along top edge (rows 121..127)
            Rect(px, s, s, 0, 121, s, 7, Conc2);
            HLine(px, s, s, 0, 127, s, Lit2);
            HLine(px, s, s, 0, 126, s, Lit1);

            // Chipped concrete pocket & warm dust patches
            Rect(px, s, s, 44, 122, 10, 6, Shadow1);
            Rect(px, s, s, 12, 42, 34, 18, Conc2);
            Rect(px, s, s, 74, 26, 40, 22, Lit0);
            Line(px, s, s, 64, 94, 71, 54, Shadow1);
            return px;
        }

        private static Color32[] PaintCrackedStructure128()
        {
            int s = 128;
            var px = Fill(s, s, Conc1);
            for (int y = 0; y < s; y += 32)
            {
                HLine(px, s, s, 0, y, s, Shadow0);
                HLine(px, s, s, 0, y + 31, s, Lit0);
                HLine(px, s, s, 0, y + 30, s, Conc3);
            }
            for (int x = 0; x < s; x += 64)
            {
                VLine(px, s, s, x, 0, s, Shadow1);
                VLine(px, s, s, x + 1, 0, s, Conc3);
            }
            // Spalled concrete cavity revealing rusted rebar grid!
            Rect(px, s, s, 32, 38, 28, 18, Shadow0);
            Rect(px, s, s, 35, 40, 22, 14, Shadow1);
            HLine(px, s, s, 32, 44, 28, Rust3);
            HLine(px, s, s, 32, 50, 28, Rust2);
            VLine(px, s, s, 42, 38, 18, Rust2);
            VLine(px, s, s, 50, 38, 18, Rust3);
            return px;
        }

        private static Color32[] PaintDomusRivetedPanel128()
        {
            int s = 128;
            var px = Fill(s, s, Shadow2);

            // High-tech Domus Corp subterranean armor bulkheads (64x64 beveled plates, double rivets, recessed cable channel & vents)
            for (int py = 0; py < 2; py++)
            {
                for (int pxIdx = 0; pxIdx < 2; pxIdx++)
                {
                    int x0 = pxIdx * 64, y0 = py * 64;
                    Rect(px, s, s, x0 + 2, y0 + 2, 60, 60, Conc1);
                    Rect(px, s, s, x0 + 6, y0 + 7, 52, 50, Conc0);
                    // Chamfered bright steel top/left bevels & deep bottom/right seams
                    HLine(px, s, s, x0 + 3, y0 + 61, 58, Conc3);
                    HLine(px, s, s, x0 + 4, y0 + 60, 56, Lit0);
                    VLine(px, s, s, x0 + 2, y0 + 3, 58, Conc2);
                    HLine(px, s, s, x0, y0, 64, Shadow0);
                    VLine(px, s, s, x0, y0, 64, Shadow0);

                    // Cooling louver vents on upper-left panel
                    if (pxIdx == 0 && py == 1)
                    {
                        for (int vy = y0 + 18; vy < y0 + 46; vy += 5)
                        {
                            Rect(px, s, s, x0 + 14, vy, 36, 3, Shadow0);
                            HLine(px, s, s, x0 + 14, vy - 1, 36, Conc2);
                        }
                    }

                    // Double row of crisp specular steel rivets
                    foreach (int rx in new[] { 7, 14, 49, 56 })
                    {
                        foreach (int ry in new[] { 8, 54 })
                        {
                            Rect(px, s, s, x0 + rx, y0 + ry, 2, 2, Lit1);
                            Set(px, s, s, x0 + rx + 1, y0 + ry - 1, Shadow0);
                        }
                    }
                }
            }

            // Recessed Domus technical conduit channel with faint cyan fiber-optic line
            Rect(px, s, s, 0, 30, s, 6, Shadow0);
            HLine(px, s, s, 0, 33, s, Cyan0);
            HLine(px, s, s, 0, 32, s, Shadow3);
            return px;
        }

        private static Color32[] PaintDomusFloorGrate128()
        {
            int s = 128;
            var px = Fill(s, s, Shadow1);
            Rect(px, s, s, 0, 118, s, 10, Conc2);
            HLine(px, s, s, 0, 127, s, Lit2);
            HLine(px, s, s, 0, 125, s, Lit0);
            HLine(px, s, s, 0, 117, s, Shadow0);

            // Diamond-plate & perforated sub-floor steel grating
            for (int y = 8; y < 114; y += 12)
            {
                HLine(px, s, s, 0, y, s, Conc1);
                HLine(px, s, s, 0, y + 1, s, Shadow0);
                for (int x = 3; x < s; x += 8)
                {
                    Rect(px, s, s, x, y + 4, 5, 6, Shadow0);
                    HLine(px, s, s, x, y + 3, 5, Conc2);
                }
            }
            return px;
        }

        private static Color32[] PaintRustShutter128()
        {
            int s = 128;
            var px = Fill(s, s, Rust1);
            for (int y = 0; y < s; y += 8)
            {
                HLine(px, s, s, 0, y, s, Shadow0);
                HLine(px, s, s, 0, y + 1, s, Rust0);
                Rect(px, s, s, 0, y + 2, s, 4, Rust2);
                HLine(px, s, s, 0, y + 6, s, Rust3);
                HLine(px, s, s, 0, y + 7, s, Lit0);
            }
            // Heavy vertical side tracks + bolts
            Rect(px, s, s, 0, 0, 6, s, Conc0);
            Rect(px, s, s, s - 6, 0, 6, s, Conc1);
            for (int y = 6; y < s; y += 16)
            {
                Rect(px, s, s, 2, y, 2, 2, Lit1);
                Rect(px, s, s, s - 4, y, 2, 2, Lit1);
            }
            return px;
        }

        private static Color32[] PaintSteelCatwalk128()
        {
            int s = 128;
            var px = Fill(s, s, Shadow2);
            // Industrial riveted I-beam top flange + cross-braced steel lattice girder
            Rect(px, s, s, 0, 112, s, 16, Conc2);
            HLine(px, s, s, 0, 127, s, Lit2);
            HLine(px, s, s, 0, 126, s, Lit1);
            HLine(px, s, s, 0, 112, s, Shadow0);
            for (int rx = 4; rx < s; rx += 12)
            {
                Rect(px, s, s, rx, 118, 2, 2, Lit2);
                Set(px, s, s, rx + 1, 117, Shadow0);
            }
            for (int x = 0; x < s; x += 32)
            {
                Line(px, s, s, x + 1, 111, x + 30, 80, Conc2);
                Line(px, s, s, x + 2, 111, x + 31, 80, Lit0);
                Line(px, s, s, x + 30, 111, x + 1, 80, Conc1);
                Rect(px, s, s, x, 78, 3, 34, Shadow0);
            }
            return px;
        }

        private static Color32[] PaintBallastTrack128()
        {
            int s = 128;
            var px = Fill(s, s, Shadow0);
            var rng = new System.Random(77);
            // Hand-clustered crushed granite ballast stones
            for (int i = 0; i < 240; i++)
            {
                int bx = rng.Next(0, s - 5);
                int by = rng.Next(0, 96);
                int bw = rng.Next(3, 6);
                int bh = rng.Next(2, 5);
                Color32 stone = (i % 4 == 0) ? Conc1 : (i % 2 == 0 ? Conc0 : Shadow2);
                Rect(px, s, s, bx, by, bw, bh, stone);
                Set(px, s, s, bx + 1, by + bh - 1, Conc2);
            }
            // Weathered timber sleepers with iron tie-plates & spikes
            for (int x = 4; x < s; x += 24)
            {
                Rect(px, s, s, x, 84, 12, 32, Rust0);
                Rect(px, s, s, x + 2, 86, 8, 28, Rust1);
                VLine(px, s, s, x + 4, 88, 24, Rust2);
                Rect(px, s, s, x + 1, 108, 10, 6, Conc0); // iron tie-plate
            }
            // Polished steel running rail + 3rd high-voltage insulator rail
            Rect(px, s, s, 0, 114, s, 10, Conc1);
            HLine(px, s, s, 0, 124, s, Lit3);
            HLine(px, s, s, 0, 123, s, Lit1);
            HLine(px, s, s, 0, 113, s, Shadow0);
            return px;
        }

        private static Color32[] PaintWetPuddleStrip128()
        {
            int s = 128;
            var px = Fill(s, s, Shadow1);
            for (int y = 0; y < s; y++)
            {
                for (int x = 0; x < s; x++)
                {
                    float ripple = Mathf.Sin(x * 0.15f + y * 0.25f);
                    px[y * s + x] = ripple > 0.4f ? Shadow3 : (ripple < -0.3f ? Shadow0 : Shadow2);
                }
            }
            return px;
        }

        // ═════════════════════════════════════════════════════════════════════════════
        // DOUBLE-A 64-PPU MONUMENTAL HERO OBJECTS & PROPS
        // ═════════════════════════════════════════════════════════════════════════════

        private static Color32[] PaintHeroDerailWagonAA()
        {
            // 576 x 224 px @ 64 PPU (= 9.0 x 3.5 world units) — Ultra-detailed derailed Line 7 commuter railcar!
            int w = 576, h = 224;
            var px = new Color32[w * h];

            // 1. Heavy undercarriage bogies, coil springs, brake discs & steel wheels
            foreach (int bx in new[] { 34, 404 })
            {
                Rect(px, w, h, bx, 4, 132, 30, Shadow0);
                Rect(px, w, h, bx + 6, 10, 120, 18, Shadow2);
                // Coil suspension springs
                for (int sy = 12; sy < 28; sy += 4)
                {
                    HLine(px, w, h, bx + 54, sy, 22, Conc2);
                }
                foreach (int wx in new[] { bx + 30, bx + 98 })
                {
                    Disc(px, w, h, wx, 22, 20, Shadow0);
                    Disc(px, w, h, wx, 22, 17, Conc1);
                    Disc(px, w, h, wx, 22, 11, Shadow2);
                    Disc(px, w, h, wx, 22, 5, Lit0);
                }
            }
            // Under-slung air tanks & high-voltage converter boxes between bogies
            Rect(px, w, h, 188, 12, 86, 22, Shadow1);
            Rect(px, w, h, 290, 14, 92, 20, Conc0);
            HLine(px, w, h, 192, 28, 78, Conc1);

            // 2. Main Stainless-Steel Corrugated Commuter Car Body
            Rect(px, w, h, 10, 32, 556, 172, Shadow1);
            Rect(px, w, h, 14, 36, 548, 162, Conc1);

            // Lower corrugated stainless fluting (10 crisp horizontal ribs with specular ridges!)
            for (int y = 40; y < 88; y += 5)
            {
                HLine(px, w, h, 16, y, 544, Shadow1);
                HLine(px, w, h, 16, y + 1, 544, Conc0);
                HLine(px, w, h, 16, y + 3, 544, Conc2);
                HLine(px, w, h, 16, y + 4, 544, Conc3);
            }

            // 3. Faded Line 7 Ochre Livery Band + Car Serial Stencil "704-B"
            Rect(px, w, h, 14, 90, 548, 18, Line0);
            Rect(px, w, h, 14, 93, 548, 12, Line1);
            HLine(px, w, h, 14, 103, 548, Line3);
            HLine(px, w, h, 14, 102, 548, Line2);
            // Serial number pixel blocks on left flank
            for (int sx = 32; sx < 76; sx += 9)
            {
                Rect(px, w, h, sx, 95, 6, 8, Lit3);
            }

            // 4. Upper Window Belt, Riveted Seam Pillars & Walkable Roof with Twin HVAC Units
            Rect(px, w, h, 16, 110, 544, 84, Conc1);
            for (int pxCol = 20; pxCol < 556; pxCol += 76)
            {
                VLine(px, w, h, pxCol, 110, 84, Shadow2);
                VLine(px, w, h, pxCol + 1, 110, 84, Conc3);
            }

            // Curved Roof Crown + Bright Walkable Edge at y = 216
            Rect(px, w, h, 18, 194, 540, 20, Conc2);
            Rect(px, w, h, 24, 206, 528, 10, Conc3);
            HLine(px, w, h, 24, 216, 528, Lit3);
            HLine(px, w, h, 20, 214, 536, Lit2);
            // Twin Roof HVAC Air-Conditioning Pods with fan grilles
            foreach (int acX in new[] { 96, 356 })
            {
                Rect(px, w, h, acX, 215, 96, 9, Conc1);
                HLine(px, w, h, acX + 2, 223, 92, Lit1);
                for (int gx = acX + 10; gx < acX + 86; gx += 6)
                {
                    VLine(px, w, h, gx, 216, 6, Shadow1);
                }
            }

            // 5. Passenger Windows with Interior Seats, Hanging Hand-Straps, Warm Emergency Glow & Jagged Glass Shards!
            int[] winPositions = { 44, 122, 286, 364 };
            foreach (int wx in winPositions)
            {
                // Recessed rubber window gasket
                Rect(px, w, h, wx - 4, 114, 62, 62, Shadow0);
                Rect(px, w, h, wx, 118, 54, 54, Rust0);
                // Lit amber interior backwall gradient
                Rect(px, w, h, wx + 2, 120, 50, 48, Amber0);
                Rect(px, w, h, wx + 8, 132, 38, 32, Amber1);
                Rect(px, w, h, wx + 16, 144, 22, 16, Amber2);

                // Interior silhouettes: overhead grab rail + 3 hanging passenger hand-straps + seat backs!
                HLine(px, w, h, wx + 2, 160, 50, Rust0);
                foreach (int st in new[] { wx + 12, wx + 26, wx + 40 })
                {
                    VLine(px, w, h, st, 151, 9, Rust0);
                    Rect(px, w, h, st - 1, 148, 3, 4, Shadow1);
                }
                Rect(px, w, h, wx + 4, 120, 14, 14, Shadow1);  // left seat silhouette
                Rect(px, w, h, wx + 36, 120, 14, 14, Shadow1); // right seat silhouette

                // Jagged shattered glass shards catching light along frame corners
                Line(px, w, h, wx + 1, 166, wx + 16, 152, Lit2);
                Line(px, w, h, wx + 1, 165, wx + 12, 158, Lit3);
                Line(px, w, h, wx + 52, 122, wx + 38, 135, Lit2);
            }

            // 6. Pried-Open Double Sliding Metro Doors (x = 198..270) revealing dark interior stairwell & grab pole
            Rect(px, w, h, 196, 38, 74, 146, Shadow0);
            // Left door leaf (jammed askew)
            Rect(px, w, h, 200, 40, 24, 142, Conc2);
            Rect(px, w, h, 205, 116, 14, 52, Shadow2);
            // Right door leaf
            Rect(px, w, h, 244, 40, 22, 142, Conc1);
            Rect(px, w, h, 248, 116, 14, 52, Shadow2);
            // Dark pried gap in center with interior chrome grab-pole catching amber glint
            Rect(px, w, h, 224, 40, 20, 142, Shadow0);
            VLine(px, w, h, 234, 42, 138, Amber1);
            VLine(px, w, h, 233, 42, 138, Rust1);

            // 7. Right-End Driver Cab: Cracked Panoramic Windshield, Console & Amber LED Destination Matrix "LINHA 7"
            Rect(px, w, h, 452, 114, 96, 66, Shadow0);
            Rect(px, w, h, 458, 120, 84, 44, Shadow2);
            // Destination LED matrix board at top of cab windshield
            Rect(px, w, h, 460, 167, 80, 9, Shadow0);
            for (int dx = 466; dx < 532; dx += 6)
            {
                Rect(px, w, h, dx, 169, 4, 5, Amber2);
            }
            // Spiderweb windshield crack
            Line(px, w, h, 476, 124, 514, 158, Lit2);
            Line(px, w, h, 495, 141, 526, 134, Lit1);
            Line(px, w, h, 495, 141, 484, 158, Lit1);
            // Headlight housing on front nose
            Rect(px, w, h, 552, 66, 12, 22, Shadow0);
            Rect(px, w, h, 555, 70, 8, 14, Amber2);

            // 8. Heavy Weathering: Soot, Rust Streaks & Scratches
            for (int rx = 58; rx < 520; rx += 53)
            {
                VLine(px, w, h, rx, 52, 40, Rust1);
                VLine(px, w, h, rx + 1, 62, 30, Rust0);
            }
            return px;
        }

        private static Color32[] PaintHeroTicketBoothAA()
        {
            // 288 x 224 px @ 64 PPU (= 4.5 x 3.5 units) — Armored Metro Ticket Kiosk with interior terminal & security bars
            int w = 288, h = 224;
            var px = new Color32[w * h];

            Rect(px, w, h, 4, 0, 280, 216, Shadow0);
            // Lower tiled & armored steel counter wall
            Rect(px, w, h, 8, 4, 272, 84, Conc0);
            for (int tx = 12; tx < 276; tx += 24)
            {
                VLine(px, w, h, tx, 4, 80, Shadow1);
                VLine(px, w, h, tx + 1, 4, 80, Conc1);
            }
            // Line 7 Ochre double frieze + stainless counter ledge
            Rect(px, w, h, 8, 62, 272, 12, Line0);
            Rect(px, w, h, 8, 65, 272, 6, Line2);
            Rect(px, w, h, 4, 86, 280, 10, Conc2);
            HLine(px, w, h, 4, 95, 280, Lit2);

            // Three Reinforced Teller Windows with Security Mesh, Brass Speak-Grilles & Interior Flickering Lamp!
            for (int i = 0; i < 3; i++)
            {
                int wx = 22 + i * 86;
                Rect(px, w, h, wx, 100, 72, 90, Shadow0);
                Color32 interiorBg = (i == 1) ? Rust1 : Shadow1;
                Rect(px, w, h, wx + 4, 104, 64, 82, interiorBg);

                if (i == 1)
                {
                    // Lit interior desk monitor & hanging emergency bulb hinting the secret inside!
                    Rect(px, w, h, wx + 16, 134, 32, 34, Amber1);
                    Rect(px, w, h, wx + 22, 142, 20, 18, Amber2);
                    Rect(px, w, h, wx + 10, 108, 22, 16, Shadow1); // desk CRT silhouette
                }

                // Vertical security bars
                for (int bx = wx + 12; bx < wx + 64; bx += 12)
                {
                    VLine(px, w, h, bx, 104, 82, Shadow0);
                }
                // Circular stainless speak-grille + coin tray
                Disc(px, w, h, wx + 36, 136, 10, Conc1);
                Disc(px, w, h, wx + 36, 136, 7, Shadow2);
                Rect(px, w, h, wx + 20, 105, 32, 6, Shadow0);
                Line(px, w, h, wx + 8, 174, wx + 30, 152, Lit2);
            }

            // Overhanging Brutalist Kiosk Cornice + Illuminated "BILHETERIA" Header Sign
            Rect(px, w, h, 0, 194, 288, 26, Conc1);
            HLine(px, w, h, 0, 219, 288, Lit2);
            Rect(px, w, h, 34, 199, 220, 15, Shadow0);
            for (int lx = 48; lx < 240; lx += 14)
            {
                Rect(px, w, h, lx, 203, 9, 7, Line3);
            }
            return px;
        }

        private static Color32[] PaintHeroWarPrototypeCarcassAA()
        {
            // 256 x 320 px @ 64 PPU (= 4.0 x 5.0 units) — Colossal Shelved Domus Corp War-Mecha Suspended on Chains!
            int w = 256, h = 320;
            var px = new Color32[w * h];

            // 1. Heavy Gantry Crane Spreader Beam, Winch Hooks & Dual Steel Chains
            FillBevel(px, w, h, 68, 284, 120, 18, Shadow0, Conc1, Lit1);
            FillBevel(px, w, h, 114, 302, 28, 18, Shadow0, Conc2, Lit2);
            for (int c = 0; c < 14; c++)
            {
                int cy = 234 + c * 4;
                Rect(px, w, h, 78 - c, cy, 5, 4, c % 2 == 0 ? Lit1 : Conc1);
                Rect(px, w, h, 173 + c, cy, 5, 4, c % 2 == 0 ? Lit1 : Conc1);
            }

            // 2. Massive Angular Mecha Shoulder Pauldrons & Layered Thoracic Armor
            FillBevel(px, w, h, 26, 152, 58, 86, Shadow0, Conc1, Lit1);   // Left pauldron
            FillBevel(px, w, h, 172, 158, 56, 78, Shadow0, Conc0, Conc2); // Right damaged pauldron
            FillBevel(px, w, h, 62, 144, 132, 92, Shadow0, Conc1, Conc3);
            FillBevel(px, w, h, 76, 162, 104, 66, Shadow1, Conc2, Lit1);

            // Domus hazard ochre chevrons on shoulder armor
            for (int s = 0; s < 4; s++)
            {
                Rect(px, w, h, 34 + s * 10, 220, 6, 10, Line2);
            }

            // 3. Torn-Open Ribcage Reactor Cavity Exposing Titanium Spine & Cyan Neural Conduits
            Rect(px, w, h, 90, 146, 76, 62, Shadow0);
            // Central spinal column
            Rect(px, w, h, 122, 104, 12, 102, Conc1);
            for (int ry = 154; ry < 202; ry += 9)
            {
                HLine(px, w, h, 94, ry, 68, Conc2);
                HLine(px, w, h, 94, ry + 1, 68, Shadow2);
                Rect(px, w, h, 124, ry - 1, 8, 4, Lit1);
            }
            // Faint glowing cyan reactor veins inside cavity
            VLine(px, w, h, 116, 96, 106, Cyan1);
            VLine(px, w, h, 140, 88, 112, Cyan0);

            // 4. Lowered Multi-Optic War Head with Half-Dead Cyclops Array
            FillBevel(px, w, h, 94, 206, 68, 42, Shadow0, Conc1, Lit1);
            Rect(px, w, h, 104, 216, 48, 18, Shadow0);
            Rect(px, w, h, 110, 220, 12, 8, Cyan2); // lingering half-lit optic
            Rect(px, w, h, 112, 222, 8, 4, Color.white);
            Rect(px, w, h, 134, 220, 12, 8, Rust1); // shattered right optic

            // 5. Colossal Left Siege-Arm & Hydraulic Claw (hanging down to y=34)
            FillBevel(px, w, h, 14, 76, 36, 96, Shadow0, Conc0, Conc2);
            // Exposed chrome hydraulic piston cylinder
            VLine(px, w, h, 38, 80, 86, Lit2);
            VLine(px, w, h, 39, 80, 86, Conc3);
            // Heavy rusted siege pincer
            FillBevel(px, w, h, 10, 32, 44, 46, Shadow0, Rust1, Rust3);
            Rect(px, w, h, 24, 32, 16, 24, Shadow0);

            // 6. Severed Right Shoulder Socket & Dangling Sub-Spinal Cables
            for (int c = 0; c < 9; c++)
            {
                int cx = 86 + c * 11;
                int len = 76 + (c % 3) * 22;
                for (int y = 144 - len; y < 144; y++)
                {
                    int sway = Mathf.RoundToInt(Mathf.Sin((144 - y) * 0.08f + c) * 3f);
                    Set(px, w, h, cx + sway, y, c == 4 ? Cyan1 : (c % 2 == 0 ? Shadow0 : Rust1));
                }
            }
            // Severed right arm cables
            for (int rc = 0; rc < 4; rc++)
            {
                VLine(px, w, h, 192 + rc * 7, 94 + rc * 10, 66, rc == 1 ? Cyan0 : Shadow0);
            }
            return px;
        }

        private static Color32[] PaintHeroGeneratorAA()
        {
            int w = 128, h = 128;
            var px = new Color32[w * h];
            FillBevel(px, w, h, 6, 0, 116, 16, Shadow0, Conc0, Conc2);
            FillBevel(px, w, h, 14, 16, 100, 88, Shadow0, Rust2, Line2);
            // Louvered cooling radiator grille
            Rect(px, w, h, 24, 28, 44, 62, Shadow0);
            for (int y = 32; y < 88; y += 6)
            {
                HLine(px, w, h, 26, y, 40, Conc2);
                HLine(px, w, h, 26, y + 1, 40, Rust1);
            }
            // Illuminated analog dials + warm amber core window + exhaust muffler stack
            FillBevel(px, w, h, 74, 48, 30, 36, Shadow0, Amber0, Amber2);
            Rect(px, w, h, 80, 54, 18, 24, Amber2);
            Disc(px, w, h, 82, 34, 6, Lit2);
            Disc(px, w, h, 96, 34, 6, Lit2);
            FillBevel(px, w, h, 24, 104, 16, 22, Shadow0, Conc1, Lit1);
            return px;
        }

        private static Color32[] PaintVendingMachineAA()
        {
            int w = 88, h = 136;
            var px = new Color32[w * h];
            FillBevel(px, w, h, 4, 0, 80, 132, Shadow0, Conc0, Conc2);
            // Cracked dimly-lit product display window
            Rect(px, w, h, 12, 38, 46, 82, Shadow0);
            Rect(px, w, h, 14, 40, 42, 78, Shadow2);
            for (int sy = 50; sy < 112; sy += 16)
            {
                HLine(px, w, h, 16, sy, 38, Conc2);
                for (int cx = 18; cx < 50; cx += 9)
                {
                    Rect(px, w, h, cx, sy + 2, 5, 9, (cx + sy) % 2 == 0 ? Mark1 : Cyan0);
                }
            }
            Line(px, w, h, 16, 110, 42, 76, Lit2);
            // Coin panel
            Rect(px, w, h, 62, 54, 14, 48, Shadow1);
            Rect(px, w, h, 66, 88, 6, 8, Amber1);
            Rect(px, w, h, 14, 10, 44, 16, Shadow0);
            return px;
        }

        private static Color32[] PaintTurnstileAA()
        {
            int w = 64, h = 64;
            var px = new Color32[w * h];
            FillBevel(px, w, h, 8, 0, 38, 48, Shadow0, Conc1, Lit1);
            HLine(px, w, h, 8, 48, 38, Lit2);
            // Tripod stainless arms
            Line(px, w, h, 44, 36, 61, 28, Lit2);
            Line(px, w, h, 44, 35, 61, 27, Conc2);
            Line(px, w, h, 44, 33, 58, 15, Conc2);
            // Card reader + locked crimson LED
            Rect(px, w, h, 34, 40, 8, 5, Shadow0);
            Rect(px, w, h, 36, 41, 4, 3, Mark2);
            return px;
        }

        private static Color32[] PaintMetroBenchAA()
        {
            int w = 128, h = 48;
            var px = new Color32[w * h];
            Rect(px, w, h, 16, 0, 8, 20, Shadow0);
            Rect(px, w, h, 104, 0, 8, 20, Shadow0);
            FillBevel(px, w, h, 4, 18, 120, 8, Line0, Line1, Line3);
            for (int s = 0; s < 4; s++)
            {
                FillBevel(px, w, h, 8 + s * 29, 26, 25, 18, Shadow0, Conc1, Lit1);
            }
            return px;
        }

        private static Color32[] PaintStationClockAA()
        {
            int w = 48, h = 48;
            var px = new Color32[w * h];
            Disc(px, w, h, 24, 24, 21, Shadow0);
            Disc(px, w, h, 24, 24, 19, Conc1);
            Disc(px, w, h, 24, 24, 16, Lit2);
            // Hour tick marks + hands frozen at 03:42
            for (int a = 0; a < 12; a++)
            {
                float rad = a * Mathf.PI / 6f;
                Set(px, w, h, 24 + Mathf.RoundToInt(Mathf.Cos(rad) * 13f), 24 + Mathf.RoundToInt(Mathf.Sin(rad) * 13f), Shadow0);
            }
            Line(px, w, h, 24, 24, 34, 24, Shadow0);
            Line(px, w, h, 24, 24, 15, 32, Mark1);
            Line(px, w, h, 18, 14, 30, 34, Conc2); // cracked glass
            return px;
        }

        private static Color32[] PaintLine7SignAA()
        {
            int w = 320, h = 56;
            var px = new Color32[w * h];
            FillBevel(px, w, h, 0, 0, w, h, Shadow0, Shadow1, Conc1);
            Rect(px, w, h, 4, 4, w - 8, h - 8, Shadow2);
            // Line 7 Ochre Square Emblem on left with bold "7"
            FillBevel(px, w, h, 10, 10, 36, 36, Line0, Line2, Line3);
            Rect(px, w, h, 19, 36, 18, 4, Shadow0);
            Line(px, w, h, 35, 36, 24, 15, Shadow0);
            Line(px, w, h, 36, 36, 25, 15, Shadow0);
            // Crisp pixel typography blocks for "ESTAÇÃO VALE-CINZA // LINHA 7"
            for (int lx = 60; lx < 298; lx += 11)
            {
                if (lx == 148 || lx == 214) continue;
                Rect(px, w, h, lx, 24, 8, 14, Lit3);
                Rect(px, w, h, lx, 14, 7, 4, Line2);
            }
            Rect(px, w, h, 4, 4, w - 8, 4, Line2);
            return px;
        }

        private static Color32[] PaintNetworkMapAA()
        {
            int w = 96, h = 72;
            var px = new Color32[w * h];
            FillBevel(px, w, h, 0, 0, w, h, Shadow0, Conc1, Lit0);
            Rect(px, w, h, 5, 5, w - 10, h - 10, Lit2);
            // Multi-line metro transit diagram with station transfer nodes
            Line(px, w, h, 12, 16, 82, 56, Line2);
            Line(px, w, h, 14, 56, 84, 22, Cyan0);
            Line(px, w, h, 46, 10, 52, 62, Mark1);
            foreach (var pt in new[] { (30, 26), (48, 36), (66, 47) })
            {
                Disc(px, w, h, pt.Item1, pt.Item2, 3, Shadow0);
                Disc(px, w, h, pt.Item1, pt.Item2, 2, Color.white);
            }
            // Torn bottom-right corner
            Rect(px, w, h, 68, 5, 23, 20, Conc0);
            return px;
        }

        private static Color32[] PaintTornPosterAA(int variant)
        {
            int w = 48, h = 64;
            var px = new Color32[w * h];
            Color32 accent = variant == 0 ? Cyan0 : Mark1;
            Rect(px, w, h, 3, 10, 42, 50, Lit1);
            Rect(px, w, h, 7, 28, 34, 26, accent);
            Rect(px, w, h, 12, 34, 24, 14, Lit3);
            for (int x = 3; x < 45; x++)
            {
                int tear = (x * 7 + variant * 5) % 11;
                for (int y = 0; y < 10 + tear; y++) px[y * w + x] = new Color32(0, 0, 0, 0);
            }
            return px;
        }

        private static Color32[] PaintResistanceGraffitiAA()
        {
            int w = 96, h = 96;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(48f, 50f));
                    if (d >= 23f && d <= 31f)
                    {
                        Set(px, w, h, x, y, d < 27.5f ? Mark2 : Mark1);
                    }
                }
            }
            for (int t = -4; t <= 4; t++)
            {
                Line(px, w, h, 22 + t, 18, 74 + t, 82, Mathf.Abs(t) <= 2 ? Mark2 : Mark0);
            }
            VLine(px, w, h, 35, 6, 20, Mark0);
            VLine(px, w, h, 59, 8, 18, Mark1);
            return px;
        }

        private static Color32[] PaintRubblePileAA(int w, int h, int seed)
        {
            var px = new Color32[w * h];
            var rng = new System.Random(seed);
            int chunks = w / 10;
            for (int i = 0; i < chunks; i++)
            {
                float t = (i + 0.5f) / chunks;
                int cx = Mathf.RoundToInt(Mathf.Lerp(10, w - 10, t));
                int maxH = Mathf.RoundToInt(Mathf.Sin(t * Mathf.PI) * (h - 8)) + 8;
                int rw = rng.Next(12, 26);
                int rh = rng.Next(7, Mathf.Max(10, maxH));
                FillBevel(px, w, h, cx - rw / 2, 0, rw, rh, Shadow0, Conc1, Lit1);
            }
            return px;
        }

        private static Color32[] PaintRebarChunkAA()
        {
            int w = 64, h = 80;
            var px = new Color32[w * h];
            FillBevel(px, w, h, 8, 0, 48, 30, Shadow0, Conc1, Lit0);
            Line(px, w, h, 20, 28, 12, 72, Rust3);
            Line(px, w, h, 21, 28, 13, 72, Rust1);
            Line(px, w, h, 32, 28, 36, 76, Rust3);
            Line(px, w, h, 44, 26, 54, 62, Rust2);
            return px;
        }

        private static Color32[] PaintServerRackAA()
        {
            int w = 80, h = 160;
            var px = new Color32[w * h];
            FillBevel(px, w, h, 4, 0, 72, 156, Shadow0, Conc0, Conc2);
            for (int y = 14; y < 142; y += 16)
            {
                Rect(px, w, h, 12, y, 56, 11, Shadow0);
                HLine(px, w, h, 12, y + 11, 56, Conc2);
                Rect(px, w, h, 16, y + 4, 5, 3, Cyan2);
                Rect(px, w, h, 24, y + 4, 5, 3, Cyan1);
                if (y % 32 == 14) Rect(px, w, h, 58, y + 4, 4, 3, Amber1);
            }
            return px;
        }

        private static Color32[] PaintCryoTankAA()
        {
            int w = 96, h = 176;
            var px = new Color32[w * h];
            FillBevel(px, w, h, 12, 0, 72, 28, Shadow0, Conc1, Lit1);
            FillBevel(px, w, h, 12, 148, 72, 24, Shadow0, Conc1, Lit1);
            Rect(px, w, h, 20, 28, 56, 120, Cyan0);
            Rect(px, w, h, 28, 30, 34, 116, Cyan1);
            Rect(px, w, h, 32, 34, 8, 108, Cyan2);
            // Suspended organic/circuit specimen silhouette inside tank!
            Rect(px, w, h, 42, 68, 14, 36, Shadow2);
            return px;
        }

        private static Color32[] PaintHangingCableAA()
        {
            int w = 32, h = 160;
            var px = new Color32[w * h];
            for (int y = 10; y < h; y++)
            {
                int sway = Mathf.RoundToInt(Mathf.Sin((h - y) * 0.04f) * 5f);
                Rect(px, w, h, 14 + sway, y, 4, 1, Shadow0);
                Set(px, w, h, 18 + sway, y, Conc2);
            }
            Rect(px, w, h, 15, 7, 3, 3, Amber2);
            return px;
        }

        private static Color32[] PaintMetroRatAA()
        {
            int w = 32, h = 20;
            var px = new Color32[w * h];
            Line(px, w, h, 2, 6, 10, 4, Rust2);
            FillBevel(px, w, h, 10, 2, 14, 8, Shadow0, Conc0, Conc2);
            FillBevel(px, w, h, 22, 4, 7, 6, Shadow0, Conc1, Conc2);
            Set(px, w, h, 27, 8, Amber2);
            return px;
        }

        private static Color32[] PaintSoftMote()
        {
            int w = 16, h = 16;
            var px = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(8f, 8f)) / 8f;
                    byte a = (byte)Mathf.RoundToInt(Mathf.Clamp01(1f - d) * 255f);
                    px[y * w + x] = new Color32(255, 255, 255, a);
                }
            }
            return px;
        }

        // ───────────────────────────── MATERIAL & IMPORTER PIPELINE (64 PPU) ─────────────────────────────

        private static Material BuildLit3DMaterial(string matName, Color32[] pixels, float smoothness, float metallic)
        {
            string texPath = $"{TexDir}/{matName}_Albedo.png";
            string normPath = $"{TexDir}/{matName}_Normal.png";
            WriteTileTexture(texPath, pixels, 128, 128, isNormal: false);
            WriteTileTexture(normPath, BuildTileNormalMap(pixels, 128, 128), 128, 128, isNormal: true);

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
                mat.SetFloat("_BumpScale", 1.05f);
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
            mat.SetFloat("_Surface", 1f);
            mat.SetFloat("_Blend", 0f);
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
            string normPath = $"{TexDir}/{name}_n.png";

            WritePngRaw(path, pixels, w, h);
            WritePngRaw(normPath, BuildPropNormalMap(pixels, w, h), w, h);

            AssetDatabase.ImportAsset(normPath, ImportAssetOptions.ForceSynchronousImport);
            var nImp = AssetImporter.GetAtPath(normPath) as TextureImporter;
            if (nImp != null)
            {
                nImp.textureType = TextureImporterType.NormalMap;
                nImp.filterMode = FilterMode.Point;
                nImp.textureCompression = TextureImporterCompression.Uncompressed;
                nImp.mipmapEnabled = false;
                nImp.SaveAndReimport();
            }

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

                var normalTex = AssetDatabase.LoadAssetAtPath<Texture2D>(normPath);
                if (normalTex != null)
                {
                    importer.secondarySpriteTextures = new[]
                    {
                        new SecondarySpriteTexture { name = "_BumpMap", texture = normalTex }
                    };
                }
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        private static void WritePngRaw(string path, Color32[] pixels, int w, int h)
        {
            var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
            tex.SetPixels32(pixels);
            tex.Apply();
            byte[] png = tex.EncodeToPNG();
            UnityEngine.Object.DestroyImmediate(tex);
            File.WriteAllBytes(path, png);
        }

        private static void WriteTileTexture(string path, Color32[] pixels, int w, int h, bool isNormal)
        {
            WritePngRaw(path, pixels, w, h);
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
                    Vector3 n = new Vector3((l - r) * 1.85f, (d - u) * 1.85f, 1f).normalized;
                    nrm[y * w + x] = new Color32(
                        (byte)Mathf.RoundToInt((n.x * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.y * 0.5f + 0.5f) * 255f),
                        (byte)Mathf.RoundToInt((n.z * 0.5f + 0.5f) * 255f),
                        255);
                }
            }
            return nrm;
        }

        private static Color32[] BuildPropNormalMap(Color32[] src, int w, int h)
        {
            var nrm = new Color32[w * h];
            for (int y = 0; y < h; y++)
            {
                for (int x = 0; x < w; x++)
                {
                    float l = ClampedLum(src, w, h, x - 1, y);
                    float r = ClampedLum(src, w, h, x + 1, y);
                    float d = ClampedLum(src, w, h, x, y - 1);
                    float u = ClampedLum(src, w, h, x, y + 1);
                    Vector3 n = new Vector3((l - r) * 1.7f, (d - u) * 1.7f, 1f).normalized;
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

        private static float ClampedLum(Color32[] src, int w, int h, int x, int y)
        {
            if (x < 0 || x >= w || y < 0 || y >= h) return 0f;
            Color32 c = src[y * w + x];
            if (c.a < 16) return 0f;
            return 0.3f + (c.r * 0.299f + c.g * 0.587f + c.b * 0.114f) / 255f * 0.7f;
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

        private static void FillBevel(Color32[] buf, int w, int h, int x, int y, int rw, int rh, Color32 dark, Color32 mid, Color32 lit)
        {
            Rect(buf, w, h, x, y, rw, rh, dark);
            if (rw > 2 && rh > 2)
            {
                Rect(buf, w, h, x + 1, y + 1, rw - 2, rh - 2, mid);
                HLine(buf, w, h, x + 1, y + rh - 2, rw - 2, lit);
                VLine(buf, w, h, x + 1, y + 2, rh - 3, Color32.Lerp(mid, lit, 0.5f));
            }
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
