using UnityEngine;
using UnderTheRain.Player;

namespace UnderTheRain.World
{
    /// <summary>
    /// Displays a diegetic pixel-framed contextual prompt above signposts/plaques when Dante stands nearby,
    /// using DESIGN.md neo-noir tokens (#161A20 panel, #3B424E 1px border, #EAE6DF ivory text).
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class TutorialSignpost : MonoBehaviour
    {
        [SerializeField] private string hintText = "[A/D] Mover  |  [Espaço] Pular";

        private bool _playerInRange;
        private Camera _mainCamera;
        private GUIStyle _style;
        private Texture2D _pixel;

        private static readonly Color BgPanel     = new Color32(0x16, 0x1A, 0x20, 0xEB);
        private static readonly Color BorderPixel = new Color32(0x3B, 0x42, 0x4E, 0xFF);
        private static readonly Color TextIvory   = new Color32(0xEA, 0xE6, 0xDF, 0xFF);
        private static readonly Color AccentOchre = new Color32(0xD4, 0x9A, 0x4A, 0xFF);

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            _mainCamera = Camera.main;
        }

        private void OnDestroy()
        {
            if (_pixel != null) Destroy(_pixel);
        }

        public void Configure(string text)
        {
            hintText = text;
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

        private void OnGUI()
        {
            if (!_playerInRange || string.IsNullOrEmpty(hintText)) return;
            if (_mainCamera == null) _mainCamera = Camera.main;
            if (_mainCamera == null) return;

            if (_pixel == null)
            {
                _pixel = new Texture2D(1, 1, TextureFormat.RGBA32, false) { filterMode = FilterMode.Point };
                _pixel.SetPixel(0, 0, Color.white);
                _pixel.Apply();
            }

            if (_style == null)
            {
                _style = new GUIStyle(GUI.skin.label)
                {
                    fontSize = 13,
                    fontStyle = FontStyle.Bold,
                    alignment = TextAnchor.MiddleCenter,
                    wordWrap = true,
                    normal = { textColor = TextIvory }
                };
            }

            Vector3 screenPos = _mainCamera.WorldToScreenPoint(transform.position + Vector3.up * 1.75f);
            if (screenPos.z < 0f) return;

            float guiY = Screen.height - screenPos.y;
            float width = Mathf.Clamp(hintText.Length * 7.8f + 28f, 180f, 520f);
            float height = hintText.Length > 62 ? 44f : 28f;
            float rx = Mathf.Round(screenPos.x - width * 0.5f);
            float ry = Mathf.Round(guiY - height * 0.5f);

            // Pixel-aligned frame + 2px top ochre bar
            DrawPixelRect(rx - 1f, ry - 1f, width + 2f, height + 2f, BorderPixel);
            DrawPixelRect(rx, ry, width, height, BgPanel);
            DrawPixelRect(rx, ry, width, 2f, AccentOchre);
            GUI.Label(new Rect(rx + 8f, ry + 2f, width - 16f, height - 4f), hintText, _style);
        }

        private void DrawPixelRect(float x, float y, float w, float h, Color c)
        {
            GUI.color = c;
            GUI.DrawTexture(new Rect(x, y, w, h), _pixel);
            GUI.color = Color.white;
        }
    }
}
