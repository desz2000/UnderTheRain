using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnderTheRain.Player;

namespace UnderTheRain.World
{
    /// <summary>
    /// Fake wall: decor without collision that fades when Dante walks into it, revealing the secret behind.
    /// Supports both 2D SpriteRenderer covers and 2.5D MeshRenderer covers (via MaterialPropertyBlock _BaseColor/_Color)
    /// while preserving existing PlayMode tests that inspect SpriteRenderer.color.a.
    /// Stays revealed for the session (persistentId) until the save system lands.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    public sealed class SecretWallReveal : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer[] covers;
        [SerializeField] private Renderer[] meshCovers;
        [SerializeField, Range(0f, 1f)] private float revealedAlpha = 0.20f;
        [SerializeField, Min(0.01f)] private float fadeDuration = 0.35f;
        [SerializeField] private string persistentId;

        private static readonly HashSet<string> RevealedIds = new HashSet<string>();
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        private MaterialPropertyBlock _mpb;

        public bool IsRevealed { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        public static void ResetSession()
        {
            RevealedIds.Clear();
        }

        private void Awake()
        {
            GetComponent<Collider2D>().isTrigger = true;
            _mpb = new MaterialPropertyBlock();
            if (!string.IsNullOrEmpty(persistentId) && RevealedIds.Contains(persistentId))
            {
                IsRevealed = true;
                SetAlpha(revealedAlpha);
            }
        }

        private void OnEnable()
        {
            if (IsRevealed) SetAlpha(revealedAlpha);
        }

        private void OnTriggerEnter2D(Collider2D other)
        {
            if (IsRevealed || other.GetComponentInParent<PlayerController>() == null) return;
            Reveal();
        }

        public void Reveal()
        {
            if (IsRevealed) return;
            IsRevealed = true;
            if (!string.IsNullOrEmpty(persistentId)) RevealedIds.Add(persistentId);
            if (isActiveAndEnabled) StartCoroutine(FadeRoutine());
            else SetAlpha(revealedAlpha);
        }

        private IEnumerator FadeRoutine()
        {
            float t = 0f;
            while (t < fadeDuration)
            {
                t += Time.deltaTime;
                SetAlpha(Mathf.Lerp(1f, revealedAlpha, t / fadeDuration));
                yield return null;
            }
            SetAlpha(revealedAlpha);
        }

        private void SetAlpha(float alpha)
        {
            if (covers != null)
            {
                foreach (var cover in covers)
                {
                    if (cover == null) continue;
                    Color c = cover.color;
                    c.a = alpha;
                    cover.color = c;
                }
            }

            if (meshCovers != null)
            {
                _mpb ??= new MaterialPropertyBlock();
                foreach (var mr in meshCovers)
                {
                    if (mr == null) continue;
                    if (alpha <= 0.25f)
                    {
                        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                    }
                    mr.GetPropertyBlock(_mpb);
                    Color baseCol = mr.sharedMaterial != null && mr.sharedMaterial.HasProperty(BaseColorId)
                        ? mr.sharedMaterial.GetColor(BaseColorId)
                        : Color.white;
                    baseCol.a = alpha;
                    _mpb.SetColor(BaseColorId, baseCol);
                    _mpb.SetColor(ColorId, baseCol);
                    mr.SetPropertyBlock(_mpb);
                }
            }
        }
    }
}
