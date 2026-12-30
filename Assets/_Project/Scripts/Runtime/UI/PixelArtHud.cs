using UnityEngine;
using UnderTheRain.Combat;
using UnderTheRain.Companion;
using UnderTheRain.Narrative;
using UnderTheRain.Player;

namespace UnderTheRain.UI
{
    /// <summary>
    /// Boxless pixel-art neo-noir gameplay HUD implementing docs/planning/ux/ux-Under-The-Rain-2026-11-13/DESIGN.md:
    /// - Zero background cards, zero rounded corners, zero CSS-like gradients.
    /// - Loose pixel-aligned elements directly over the 2.5D scene at top-left (16px margin, 8px gap):
    ///   1. Life capsules (#C94A4A) with 2px pixel-chamfered cells that crack/empty when damaged.
    ///   2. Thin segmented Battery bar (#4ECDC4) right below life capsules.
    ///   3. Pixel Medkit cross icon + monospace count, and Gear Parts icon + current/max monospace counter (#D49A4A).
    ///   4. Compact bottom-left Kitty Neural Pulse readiness/cooldown badge (#4ECDC4) + Baton weapon glyph.
    /// </summary>
    public sealed class PixelArtHud : MonoBehaviour
    {
        [SerializeField] private HealthComponent health;
        [SerializeField] private BatteryComponent battery;
        [SerializeField] private MedkitComponent medkit;
        [SerializeField] private PartsPackComponent partsPack;
        [SerializeField] private CatInterference catInterference;
        [SerializeField] private DialogueRunner dialogueRunner;

        // DESIGN.md exact tokens
        private static readonly Color BgVoid        = new Color32(0x0E, 0x10, 0x14, 0xFF);
        private static readonly Color SurfaceMetal  = new Color32(0x23, 0x29, 0x33, 0xFF);
        private static readonly Color BorderPixel   = new Color32(0x3B, 0x42, 0x4E, 0xFF);
        private static readonly Color TextIvory     = new Color32(0xEA, 0xE6, 0xDF, 0xFF);
        private static readonly Color TextMuted     = new Color32(0x8B, 0x93, 0x9E, 0xFF);
        private static readonly Color AccentLife    = new Color32(0xC9, 0x4A, 0x4A, 0xFF);
        private static readonly Color AccentLifeHi  = new Color32(0xEA, 0x76, 0x6E, 0xFF);
        private static readonly Color AccentBattery = new Color32(0x4E, 0xCD, 0xC4, 0xFF);
        private static readonly Color AccentBatHi   = new Color32(0xB8, 0xFF, 0xF4, 0xFF);
        private static readonly Color AccentParts   = new Color32(0xD4, 0x9A, 0x4A, 0xFF);

        private Texture2D _whitePixel;
        private Texture2D _medkitIcon;
        private Texture2D _partsIcon;
        private Texture2D _kittyIcon;
        private GUIStyle _monoStyle;
        private GUIStyle _smallMutedStyle;

        public void Configure(
            HealthComponent healthComp,
            BatteryComponent batteryComp,
            MedkitComponent medkitComp,
            PartsPackComponent partsComp,
            CatInterference catComp,
            DialogueRunner runner = null)
        {
            health = healthComp;
            battery = batteryComp;
            medkit = medkitComp;
            partsPack = partsComp;
            catInterference = catComp;
            dialogueRunner = runner;
        }

        private void Awake()
        {
            if (health == null) health = GetComponent<HealthComponent>();
            if (battery == null) battery = GetComponent<BatteryComponent>();
            if (medkit == null) medkit = GetComponent<MedkitComponent>();
            if (partsPack == null) partsPack = GetComponent<PartsPackComponent>();
            if (catInterference == null) catInterference = FindFirstObjectByType<CatInterference>();
            if (dialogueRunner == null) dialogueRunner = FindFirstObjectByType<DialogueRunner>();
        }

        private void OnDestroy()
        {
            if (_whitePixel != null) Destroy(_whitePixel);
            if (_medkitIcon != null) Destroy(_medkitIcon);
            if (_partsIcon != null) Destroy(_partsIcon);
            if (_kittyIcon != null) Destroy(_kittyIcon);
        }

        private void OnGUI()
        {
            if (Event.current.type != EventType.Repaint) return;
            EnsureResources();

            float scale = Mathf.Clamp(Mathf.Round(Screen.height / 540f), 1f, 4f);
            float margin = 16f * (scale * 0.5f + 0.5f);
            float gap = 8f * (scale * 0.5f + 0.5f);

            float x = margin;
            float y = margin;

            // 1. LIFE CAPSULES (Zero outer box; individual pixel-chamfered cells)
            if (health != null)
            {
                int maxHp = Mathf.Max(1, health.MaxHealth);
                int curHp = Mathf.Clamp(health.CurrentHealth, 0, maxHp);
                float cellW = 11f * scale;
                float cellH = 15f * scale;
                float cellGap = 4f * scale;

                for (int i = 0; i < maxHp; i++)
                {
                    float cx = x + i * (cellW + cellGap);
                    bool filled = i < curHp;
                    DrawChamferedPixelCell(cx, y, cellW, cellH, scale, filled);
                }
                y += cellH + gap;
            }

            // 2. THIN SEGMENTED BATTERY BAR (#4ECDC4)
            if (battery != null)
            {
                int totalSegments = Mathf.Clamp(Mathf.RoundToInt(battery.MaxCharge / 10f), 5, 20);
                float fillRatio = battery.MaxCharge > 0.01f ? Mathf.Clamp01(battery.CurrentCharge / battery.MaxCharge) : 0f;
                float filledSegments = fillRatio * totalSegments;
                float segW = 9f * scale;
                float segH = 4f * scale;
                float segGap = 2f * scale;

                for (int i = 0; i < totalSegments; i++)
                {
                    float sx = x + i * (segW + segGap);
                    // 1px dark silhouette drop behind loose bar so it reads over bright sparks too
                    DrawPixelRect(sx - 1f, y - 1f, segW + 2f, segH + 2f, BgVoid);
                    DrawPixelRect(sx, y, segW, segH, SurfaceMetal);

                    float segFill = Mathf.Clamp01(filledSegments - i);
                    if (segFill > 0.01f)
                    {
                        DrawPixelRect(sx, y, Mathf.Round(segW * segFill), segH, AccentBattery);
                        DrawPixelRect(sx, y, Mathf.Round(segW * segFill), Mathf.Max(1f, scale), AccentBatHi);
                    }
                }
                y += segH + gap * 1.15f;
            }

            // 3. MEDKIT CHARGES & PARTS COUNTER (loose pixel icons + crisp pixel-shadowed monospace numbers)
            float iconSize = 10f * scale;
            _monoStyle.fontSize = Mathf.RoundToInt(9f * scale);
            _smallMutedStyle.fontSize = Mathf.RoundToInt(7.5f * scale);

            if (medkit != null)
            {
                GUI.DrawTexture(new Rect(x, y, iconSize, iconSize), _medkitIcon);
                DrawShadowedText(new Rect(x + iconSize + 4f * scale, y - 1f * scale, 64f * scale, iconSize + 4f),
                    $"{medkit.CurrentCharges}/{medkit.MaxCharges}", _monoStyle, TextIvory);
            }

            if (partsPack != null)
            {
                float pxOffset = x + 46f * scale;
                GUI.DrawTexture(new Rect(pxOffset, y, iconSize, iconSize), _partsIcon);
                DrawShadowedText(new Rect(pxOffset + iconSize + 4f * scale, y - 1f * scale, 96f * scale, iconSize + 4f),
                    $"{partsPack.CurrentParts:00}/{partsPack.MaxCapacity:00}", _monoStyle, AccentParts);
            }

            // 4. BOTTOM-LEFT COMPACT KITTY NEURAL PULSE BADGE (hidden during dialogues so bottom stays clean)
            if (catInterference != null && (dialogueRunner == null || !dialogueRunner.IsPlaying))
            {
                float by = Screen.height - margin - 14f * scale;
                bool ready = catInterference.IsReady && (battery == null || battery.CurrentCharge >= 50f);
                Color badgeTint = ready ? AccentBattery : TextMuted;

                GUI.color = badgeTint;
                GUI.DrawTexture(new Rect(x, by, 12f * scale, 12f * scale), _kittyIcon);
                GUI.color = Color.white;

                string status = catInterference.IsReady
                    ? (ready ? "[R] PULSO PRONTO" : "[R] BATERIA <50")
                    : $"[R] {catInterference.CooldownRemaining:0.0}s";
                DrawShadowedText(new Rect(x + 15f * scale, by + 1f * scale, 140f * scale, 14f * scale),
                    status, _smallMutedStyle, ready ? AccentBattery : TextMuted);
            }
        }

        private void DrawChamferedPixelCell(float x, float y, float w, float h, float p, bool filled)
        {
            // Step-chamfered neo-noir pixel capsule (0px smooth radius, 1px pixel step at corners)
            DrawPixelRect(x + p, y, w - 2f * p, h, BgVoid);
            DrawPixelRect(x, y + p, w, h - 2f * p, BgVoid);

            // 1px metallic pixel border
            Color border = filled ? AccentLife : BorderPixel;
            DrawPixelRect(x + p, y, w - 2f * p, p, border);
            DrawPixelRect(x + p, y + h - p, w - 2f * p, p, border);
            DrawPixelRect(x, y + p, p, h - 2f * p, border);
            DrawPixelRect(x + w - p, y + p, p, h - 2f * p, border);

            if (filled)
            {
                DrawPixelRect(x + p, y + p, w - 2f * p, h - 2f * p, AccentLife);
                // Specular pixel highlight along top-left
                DrawPixelRect(x + 2f * p, y + 2f * p, w - 4f * p, p * 1.5f, AccentLifeHi);
            }
            else
            {
                // Empty/cracked capsule interior
                DrawPixelRect(x + p, y + p, w - 2f * p, h - 2f * p, SurfaceMetal);
                DrawPixelRect(x + 2f * p, y + h * 0.45f, w - 4f * p, p, BgVoid);
            }
        }

        private void DrawShadowedText(Rect r, string text, GUIStyle style, Color col)
        {
            style.normal.textColor = BgVoid;
            GUI.Label(new Rect(r.x + 1f, r.y + 1f, r.width, r.height), text, style);
            style.normal.textColor = col;
            GUI.Label(r, text, style);
        }

        private void DrawPixelRect(float x, float y, float w, float h, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(Mathf.Round(x), Mathf.Round(y), Mathf.Round(w), Mathf.Round(h)), _whitePixel);
            GUI.color = Color.white;
        }

        private void EnsureResources()
        {
            if (_whitePixel == null)
            {
                _whitePixel = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                _whitePixel.SetPixel(0, 0, Color.white);
                _whitePixel.Apply();
            }

            if (_medkitIcon == null) _medkitIcon = BuildMedkitPixelIcon();
            if (_partsIcon == null) _partsIcon = BuildPartsGearPixelIcon();
            if (_kittyIcon == null) _kittyIcon = BuildKittyPixelIcon();

            if (_monoStyle == null)
            {
                _monoStyle = new GUIStyle(GUI.skin.label)
                {
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
            }

            if (_smallMutedStyle == null)
            {
                _smallMutedStyle = new GUIStyle(GUI.skin.label)
                {
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleLeft
                };
            }
        }

        private static Texture2D BuildMedkitPixelIcon()
        {
            var tex = new Texture2D(10, 10, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[100];
            Color32 bg = new Color32(0x16, 0x1A, 0x20, 0xFF);
            Color32 red = new Color32(0xC9, 0x4A, 0x4A, 0xFF);
            Color32 ivory = new Color32(0xEA, 0xE6, 0xDF, 0xFF);
            for (int y = 1; y < 9; y++)
                for (int x = 1; x < 9; x++)
                    px[y * 10 + x] = (x == 1 || x == 8 || y == 1 || y == 8) ? bg : red;
            for (int i = 3; i <= 6; i++)
            {
                px[i * 10 + 4] = ivory; px[i * 10 + 5] = ivory;
                px[4 * 10 + i] = ivory; px[5 * 10 + i] = ivory;
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildPartsGearPixelIcon()
        {
            var tex = new Texture2D(10, 10, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[100];
            Color32 gold = new Color32(0xD4, 0x9A, 0x4A, 0xFF);
            Color32 dark = new Color32(0x0E, 0x10, 0x14, 0xFF);
            for (int y = 1; y < 9; y++)
            {
                for (int x = 1; x < 9; x++)
                {
                    float d = Vector2.Distance(new Vector2(x, y), new Vector2(4.5f, 4.5f));
                    if (d <= 3.7f && d >= 1.5f) px[y * 10 + x] = gold;
                    else if (d < 1.5f) px[y * 10 + x] = dark;
                }
            }
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }

        private static Texture2D BuildKittyPixelIcon()
        {
            var tex = new Texture2D(12, 12, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
            var px = new Color32[144];
            Color32 white = new Color32(0xFF, 0xFF, 0xFF, 0xFF);
            Color32 dark = new Color32(0x0E, 0x10, 0x14, 0xFF);
            // Cat head silhouette + pointed ears
            for (int y = 2; y <= 7; y++)
                for (int x = 2; x <= 9; x++)
                    px[y * 12 + x] = white;
            px[8 * 12 + 2] = white; px[8 * 12 + 3] = white; px[9 * 12 + 2] = white;
            px[8 * 12 + 8] = white; px[8 * 12 + 9] = white; px[9 * 12 + 9] = white;
            // Eyes cutout
            px[5 * 12 + 4] = dark;
            px[5 * 12 + 7] = dark;
            tex.SetPixels32(px);
            tex.Apply();
            return tex;
        }
    }
}
