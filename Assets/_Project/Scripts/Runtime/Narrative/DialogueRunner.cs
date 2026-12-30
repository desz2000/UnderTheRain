using System;
using UnityEngine;
using UnderTheRain.Core.Input;
using UnderTheRain.Player;

namespace UnderTheRain.Narrative
{
    /// <summary>
    /// Neo-noir pixel-framed dialogue runner following DESIGN.md tokens:
    /// - Deep #161A20 panel with 2px pixel-stepped chamfered corners and 1px #3B424E pixel border (zero rounded web boxes).
    /// - Subtle #0E1014 backdrop dim strip, #EAE6DF ivory text, speaker accent bar, and crisp pixel prompt glyph.
    /// - Locks player locomotion while active and advances lines via the Interact input.
    /// </summary>
    public sealed class DialogueRunner : MonoBehaviour
    {
        [SerializeField] private GameInputReader input;
        [SerializeField] private PlayerController playerController;
        [SerializeField] private InputDeviceTracker deviceTracker;

        private DialogueSequenceSO _activeSequence;
        private int _lineIndex;
        private int _openedFrame = -1;
        private int _closedFrame = -1;
        private Action _onComplete;

        private GUIStyle _speakerStyle;
        private GUIStyle _bodyStyle;
        private GUIStyle _hintStyle;
        private Texture2D _pixelTex;

        private static readonly Color BgVoid      = new Color32(0x0E, 0x10, 0x14, 0xEC);
        private static readonly Color BgPanel     = new Color32(0x16, 0x1A, 0x20, 0xF6);
        private static readonly Color BorderPixel = new Color32(0x3B, 0x42, 0x4E, 0xFF);
        private static readonly Color TextIvory   = new Color32(0xEA, 0xE6, 0xDF, 0xFF);
        private static readonly Color TextMuted   = new Color32(0x8B, 0x93, 0x9E, 0xFF);
        private static readonly Color DefaultCyan = new Color32(0x4E, 0xCD, 0xC4, 0xFF);

        public bool IsPlaying => _activeSequence != null;

        /// <summary>
        /// True while a dialogue is open and also on the frame it closed. Interactables must check this
        /// (not IsPlaying) so the Interact press that closes a dialogue cannot immediately re-open it.
        /// </summary>
        public bool IsBusy => IsPlaying || Time.frameCount == _closedFrame;

        private void OnEnable()
        {
            if (input != null) input.OnInteractPressed += HandleInteractPressed;
        }

        private void OnDisable()
        {
            if (input != null) input.OnInteractPressed -= HandleInteractPressed;
        }

        private void OnDestroy()
        {
            if (_pixelTex != null)
            {
                Destroy(_pixelTex);
                _pixelTex = null;
            }
        }

        public void Initialize(GameInputReader inputReader, PlayerController player, InputDeviceTracker tracker = null)
        {
            if (input != null) input.OnInteractPressed -= HandleInteractPressed;
            input = inputReader;
            playerController = player;
            deviceTracker = tracker;
            if (isActiveAndEnabled && input != null)
            {
                input.OnInteractPressed += HandleInteractPressed;
            }
        }

        public bool Play(DialogueSequenceSO sequence, Action onComplete = null)
        {
            if (IsPlaying || sequence == null || sequence.lines == null || sequence.lines.Count == 0)
            {
                return false;
            }

            _activeSequence = sequence;
            _lineIndex = 0;
            _openedFrame = Time.frameCount;
            _onComplete = onComplete;
            playerController?.SetControlLocked(true);
            input?.SetActionsSuppressed(true);
            return true;
        }

        private void HandleInteractPressed()
        {
            if (!IsPlaying || Time.frameCount == _openedFrame) return;

            _lineIndex++;
            if (_lineIndex >= _activeSequence.lines.Count)
            {
                CompleteDialogue();
            }
        }

        private void CompleteDialogue()
        {
            var callback = _onComplete;
            _activeSequence = null;
            _lineIndex = 0;
            _onComplete = null;
            _closedFrame = Time.frameCount;
            playerController?.SetControlLocked(false);
            input?.SetActionsSuppressed(false);
            callback?.Invoke();
        }

        private void OnGUI()
        {
            if (!IsPlaying) return;

            EnsureStyles();
            DialogueLine line = _activeSequence.lines[_lineIndex];

            float scale = Mathf.Clamp(Mathf.Round(Screen.height / 540f), 1f, 3f);
            float step = 4f * scale;
            float width = Mathf.Round(Mathf.Min(880f * (scale * 0.5f + 0.5f), Screen.width - 64f));
            float height = Mathf.Round(156f * (scale * 0.35f + 0.65f));
            float x = Mathf.Round((Screen.width - width) * 0.5f);
            float y = Mathf.Round(Screen.height - height - 32f);

            Color accent = line.speakerColor.a > 0.05f ? line.speakerColor : DefaultCyan;

            // Pixel-chamfered Neo-Noir Frame (DESIGN.md §5 & §6: 0px border-radius, 4px pixel corner chamfer, 1px border)
            DrawRect(x + step, y - 2f, width - step * 2f, height + 4f, BgVoid);
            DrawRect(x - 2f, y + step, width + 4f, height - step * 2f, BgVoid);

            // 1px metallic pixel border (#3B424E)
            float b = Mathf.Max(2f, scale);
            DrawRect(x + step, y, width - step * 2f, b, BorderPixel);
            DrawRect(x + step, y + height - b, width - step * 2f, b, BorderPixel);
            DrawRect(x, y + step, b, height - step * 2f, BorderPixel);
            DrawRect(x + width - b, y + step, b, height - step * 2f, BorderPixel);
            // Corner chamfer steps
            DrawRect(x + step * 0.5f, y + step * 0.5f, step * 0.5f, b, BorderPixel);
            DrawRect(x + width - step, y + step * 0.5f, step * 0.5f, b, BorderPixel);
            DrawRect(x + step * 0.5f, y + height - step * 0.5f - b, step * 0.5f, b, BorderPixel);
            DrawRect(x + width - step, y + height - step * 0.5f - b, step * 0.5f, b, BorderPixel);

            // Panel fill (#161A20)
            DrawRect(x + b, y + step, width - b * 2f, height - step * 2f, BgPanel);
            DrawRect(x + step, y + b, width - step * 2f, height - b * 2f, BgPanel);

            // Speaker color vertical pixel bar & thin divider
            DrawRect(x + 16f, y + 16f, 3f * scale, 20f, accent);
            DrawRect(x + 16f, y + 42f, width - 32f, 1f, BorderPixel);

            _speakerStyle.normal.textColor = accent;
            GUI.Label(new Rect(x + 26f + 2f * scale, y + 13f, width - 52f, 26f), line.speakerName.ToUpperInvariant(), _speakerStyle);
            GUI.Label(new Rect(x + 20f, y + 50f, width - 40f, height - 84f), line.text, _bodyStyle);

            string promptKey = deviceTracker != null && deviceTracker.CurrentDevice == InputDeviceType.Gamepad
                ? "[Y]"
                : "[E]";
            string suffix = _lineIndex + 1 < _activeSequence.lines.Count ? "CONTINUAR" : "FECHAR";
            GUI.Label(new Rect(x + 20f, y + height - 28f, width - 40f, 20f),
                $"{promptKey} {suffix}  [{_lineIndex + 1}/{_activeSequence.lines.Count}]", _hintStyle);
        }

        private void DrawRect(float x, float y, float w, float h, Color col)
        {
            GUI.color = col;
            GUI.DrawTexture(new Rect(Mathf.Round(x), Mathf.Round(y), Mathf.Round(w), Mathf.Round(h)), _pixelTex);
            GUI.color = Color.white;
        }

        private void EnsureStyles()
        {
            if (_pixelTex == null)
            {
                _pixelTex = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                _pixelTex.SetPixel(0, 0, Color.white);
                _pixelTex.Apply();
            }

            if (_speakerStyle == null)
            {
                _speakerStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 15,
                    fontStyle = FontStyle.Bold
                };
            }

            if (_bodyStyle == null)
            {
                _bodyStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 16,
                    wordWrap = true,
                    normal = { textColor = TextIvory }
                };
            }

            if (_hintStyle == null)
            {
                _hintStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 12,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleRight,
                    normal = { textColor = TextMuted }
                };
            }
        }
    }
}
