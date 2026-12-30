using UnityEngine;
using UnityEngine.Rendering;
using UnderTheRain.Companion;

namespace UnderTheRain.Visuals
{
    /// <summary>
    /// Animates Kitty (white robotic cat companion) at 10-12 FPS with glowing #4ECDC4 HDR eyes/collar
    /// and a gentle mobile 3D Point Light ("fonte de luz ambulante", art-bible §9) plus pulse burst light on R.
    /// </summary>
    public sealed class KittyVisualAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer eyesEmissionRenderer;
        [SerializeField] private Light mobileGlowLight;
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] idleEyeFrames;
        [SerializeField] private Sprite[] runFrames;
        [SerializeField] private Sprite[] runEyeFrames;
        [SerializeField] private Sprite[] perchFrames;
        [SerializeField] private Sprite[] perchEyeFrames;
        [SerializeField, Range(6f, 16f)] private float fps = 10f;

        private CatController _controller;
        private CatInterference _interference;
        private Rigidbody2D _rb;
        private Vector3 _lastPos;
        private float _timer;
        private int _frame;
        private float _pulseFlashTimer;

        private static readonly Color CyanGlow = new Color(0.306f, 0.804f, 0.769f, 1f);

        private void Awake()
        {
            _controller = GetComponent<CatController>();
            _interference = GetComponent<CatInterference>();
            _rb = GetComponent<Rigidbody2D>();
            _lastPos = transform.position;

            if (bodyRenderer != null)
            {
                bodyRenderer.shadowCastingMode = ShadowCastingMode.On;
                bodyRenderer.receiveShadows = true;
            }
        }

        private void OnEnable()
        {
            if (_interference != null) _interference.OnInterferenceTriggered += HandlePulse;
        }

        private void OnDisable()
        {
            if (_interference != null) _interference.OnInterferenceTriggered -= HandlePulse;
        }

        private void HandlePulse(int affected)
        {
            _pulseFlashTimer = 0.35f;
        }

        private void LateUpdate()
        {
            float dt = Time.deltaTime;
            Vector3 delta = transform.position - _lastPos;
            float speed = dt > 0.0001f ? Mathf.Abs(delta.x) / dt : 0f;
            _lastPos = transform.position;

            if (Mathf.Abs(delta.x) > 0.005f && bodyRenderer != null)
            {
                bool flip = delta.x < 0f;
                bodyRenderer.flipX = flip;
                if (eyesEmissionRenderer != null) eyesEmissionRenderer.flipX = flip;
            }

            bool perched = _controller != null && _controller.IsPerched;
            Sprite[] clip = idleFrames;
            Sprite[] eyeClip = idleEyeFrames;
            float rate = fps;

            if (perched && perchFrames != null && perchFrames.Length > 0)
            {
                clip = perchFrames;
                eyeClip = perchEyeFrames;
                rate = 8f;
            }
            else if (speed > 0.6f && runFrames != null && runFrames.Length > 0)
            {
                clip = runFrames;
                eyeClip = runEyeFrames;
                rate = 13f;
            }

            if (bodyRenderer != null && clip != null && clip.Length > 0)
            {
                _timer += dt * rate;
                if (_timer >= 1f)
                {
                    int adv = Mathf.FloorToInt(_timer);
                    _timer -= adv;
                    _frame = (_frame + adv) % clip.Length;
                }
                int idx = _frame % clip.Length;
                bodyRenderer.sprite = clip[idx];

                if (eyesEmissionRenderer != null && eyeClip != null && idx < eyeClip.Length)
                {
                    eyesEmissionRenderer.sprite = eyeClip[idx];
                }
            }

            if (mobileGlowLight != null)
            {
                if (_pulseFlashTimer > 0f)
                {
                    _pulseFlashTimer = Mathf.Max(0f, _pulseFlashTimer - dt);
                    float boost = _pulseFlashTimer / 0.35f;
                    mobileGlowLight.intensity = Mathf.Lerp(1.35f, 5.5f, boost);
                    mobileGlowLight.range = Mathf.Lerp(4.2f, 8.5f, boost);
                    mobileGlowLight.color = CyanGlow;
                }
                else
                {
                    float breathe = 1.25f + 0.18f * Mathf.Sin(Time.time * 3.1f);
                    mobileGlowLight.intensity = breathe;
                    mobileGlowLight.range = 4.2f;
                    mobileGlowLight.color = CyanGlow;
                }
            }
        }
    }
}
