using UnityEngine;
using UnderTheRain.Core.Input;
using UnderTheRain.Narrative;
using UnderTheRain.Player;

namespace UnderTheRain.World
{
    /// <summary>
    /// Interactive terminal that reveals a Domus Corp document and sets a narrative flag,
    /// rendering a pixel-aligned diegetic prompt badge above the terminal.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class NarrativeTerminal : MonoBehaviour
    {
        [SerializeField] private GameInputReader input;
        [SerializeField] private NarrativeState narrativeState;
        [SerializeField] private DialogueRunner dialogueRunner;
        [SerializeField] private DocumentDataSO document;
        [SerializeField] private DialogueSequenceSO readDialogue;
        [SerializeField] private string flagOnRead = NarrativeState.FlagDomusEvidenceFound;
        [SerializeField] private string promptLabel = "[E] Acessar Terminal";
        [SerializeField] private SpriteRenderer statusIndicator;
        [SerializeField] private Light statusLight;
        [SerializeField] private Color unreadColor = new Color(0.306f, 0.804f, 0.769f, 1f);
        [SerializeField] private Color readColor = new Color(0.35f, 0.45f, 0.50f, 1f);

        private bool _playerInRange;
        private Camera _mainCamera;
        private GUIStyle _promptStyle;
        private Texture2D _pixel;

        private static readonly Color BgPanel     = new Color32(0x16, 0x1A, 0x20, 0xF0);
        private static readonly Color BorderPixel = new Color32(0x3B, 0x42, 0x4E, 0xFF);
        private static readonly Color TextIvory   = new Color32(0xEA, 0xE6, 0xDF, 0xFF);

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            _mainCamera = Camera.main;
            UpdateIndicator();
        }

        private void OnDestroy()
        {
            if (_pixel != null) Destroy(_pixel);
        }

        private void OnEnable()
        {
            if (input != null) input.OnInteractPressed += HandleInteractPressed;
        }

        private void OnDisable()
        {
            if (input != null) input.OnInteractPressed -= HandleInteractPressed;
        }

        public void Configure(
            GameInputReader inputReader,
            NarrativeState state,
            DialogueRunner runner,
            DocumentDataSO doc,
            DialogueSequenceSO dialogue)
        {
            if (input != null) input.OnInteractPressed -= HandleInteractPressed;
            input = inputReader;
            narrativeState = state;
            dialogueRunner = runner;
            document = doc;
            readDialogue = dialogue;
            if (isActiveAndEnabled && input != null)
            {
                input.OnInteractPressed += HandleInteractPressed;
            }
            UpdateIndicator();
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() != null)
            {
                _playerInRange = true;
            }
        }

        private void OnTriggerExit2D(Collider2D other)
        {
            if (other.GetComponentInParent<PlayerController>() != null)
            {
                _playerInRange = false;
            }
        }

        private void HandleInteractPressed()
        {
            if (!_playerInRange) return;
            if (dialogueRunner != null && dialogueRunner.IsBusy) return;

            if (narrativeState != null)
            {
                if (document != null) narrativeState.CollectDocument(document);
                if (!string.IsNullOrEmpty(flagOnRead)) narrativeState.SetFlag(flagOnRead);
            }

            UpdateIndicator();

            if (dialogueRunner != null && readDialogue != null)
            {
                dialogueRunner.Play(readDialogue);
            }
        }

        private void UpdateIndicator()
        {
            bool alreadyRead = narrativeState != null && document != null && narrativeState.HasDocument(document);
            Color targetCol = alreadyRead ? readColor : unreadColor;
            if (statusIndicator != null) statusIndicator.color = targetCol;
            if (statusLight != null)
            {
                statusLight.color = targetCol;
                statusLight.intensity = alreadyRead ? 0.65f : 2.1f;
            }
        }

        private void OnGUI()
        {
            if (!_playerInRange) return;
            if (dialogueRunner != null && dialogueRunner.IsBusy) return;
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null) return;

            if (_pixel == null)
            {
                _pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                _pixel.SetPixel(0, 0, Color.white);
                _pixel.Apply();
            }

            if (_promptStyle == null)
            {
                _promptStyle = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    normal = { textColor = TextIvory }
                };
            }

            Vector3 screenPos = _mainCamera.WorldToScreenPoint(transform.position + Vector3.up * 1.55f);
            if (screenPos.z < 0f) return;

            float guiY = Screen.height - screenPos.y;
            float w = Mathf.Max(180f, promptLabel.Length * 8.2f + 24f);
            float h = 26f;
            float rx = Mathf.Round(screenPos.x - w * 0.5f);
            float ry = Mathf.Round(guiY - h * 0.5f);

            GUI.color = BorderPixel;
            GUI.DrawTexture(new Rect(rx - 1f, ry - 1f, w + 2f, h + 2f), _pixel);
            GUI.color = BgPanel;
            GUI.DrawTexture(new Rect(rx, ry, w, h), _pixel);
            GUI.color = unreadColor;
            GUI.DrawTexture(new Rect(rx, ry, 3f, h), _pixel);
            GUI.color = Color.white;

            GUI.Label(new Rect(rx + 6f, ry, w - 10f, h), promptLabel, _promptStyle);
        }
    }
}
