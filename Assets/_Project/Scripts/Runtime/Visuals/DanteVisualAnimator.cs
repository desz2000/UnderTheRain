using UnityEngine;
using UnityEngine.Rendering;
using UnderTheRain.Combat;
using UnderTheRain.Player;

namespace UnderTheRain.Visuals
{
    /// <summary>
    /// Drives Dante's 10–12 FPS pixel-art animation frames, emissive overlay, baton slash arc,
    /// and landing/running dust bursts without touching gameplay colliders or <see cref="PlayerMotor"/>.
    /// Expects a child visual SpriteRenderer at localScale (1,1,1) (or inverse parent scale) so pixels stay 1:1 at 32 PPU.
    /// </summary>
    public sealed class DanteVisualAnimator : MonoBehaviour
    {
        [Header("Renderers")]
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer emissionRenderer;
        [SerializeField] private SpriteRenderer slashArcRenderer;

        [Header("Animation Clips (10-12 FPS)")]
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] idleEmissionFrames;
        [SerializeField] private Sprite[] runFrames;
        [SerializeField] private Sprite[] runEmissionFrames;
        [SerializeField] private Sprite[] jumpFrames;
        [SerializeField] private Sprite[] fallFrames;
        [SerializeField] private Sprite[] wallSlideFrames;
        [SerializeField] private Sprite[] attack1Frames;
        [SerializeField] private Sprite[] attack2Frames;
        [SerializeField] private Sprite[] attack3Frames;
        [SerializeField] private Sprite[] shootFrames;
        [SerializeField] private Sprite[] hurtFrames;
        [SerializeField] private Sprite[] slashArcFrames;

        [Header("VFX")]
        [SerializeField] private ParticleSystem footstepDust;
        [SerializeField] private ParticleSystem hitSparkVfx;
        [SerializeField] private Light muzzleFlashLight;

        [SerializeField, Range(6f, 18f)] private float framesPerSecond = 11f;

        private PlayerController _controller;
        private PlayerMeleeCombat _melee;
        private PlayerRangedCombat _ranged;
        private HealthComponent _health;
        private Rigidbody2D _rb;

        private float _animTimer;
        private int _frameIndex;
        private float _shootAnimTimer;
        private float _hurtAnimTimer;
        private float _muzzleLightTimer;
        private PlayerLocomotionState _prevState;
        private int _lastAttackStep;

        private void Awake()
        {
            _controller = GetComponent<PlayerController>();
            _melee = GetComponent<PlayerMeleeCombat>();
            _ranged = GetComponent<PlayerRangedCombat>();
            _health = GetComponent<HealthComponent>();
            _rb = GetComponent<Rigidbody2D>();

            if (bodyRenderer != null)
            {
                bodyRenderer.shadowCastingMode = ShadowCastingMode.On;
                bodyRenderer.receiveShadows = true;
            }
            if (slashArcRenderer != null) slashArcRenderer.enabled = false;
            if (muzzleFlashLight != null) muzzleFlashLight.enabled = false;
        }

        private void OnEnable()
        {
            if (_ranged != null) _ranged.OnShotFired += HandleShotFired;
            if (_health != null) _health.OnDamaged += HandleDamaged;
        }

        private void OnDisable()
        {
            if (_ranged != null) _ranged.OnShotFired -= HandleShotFired;
            if (_health != null) _health.OnDamaged -= HandleDamaged;
        }

        private void HandleShotFired()
        {
            _shootAnimTimer = 0.24f;
            _muzzleLightTimer = 0.09f;
            if (muzzleFlashLight != null)
            {
                int dir = _controller != null ? _controller.FacingDirection : 1;
                muzzleFlashLight.transform.localPosition = new Vector3(dir * 0.75f, 0.15f, -0.35f);
                muzzleFlashLight.enabled = true;
            }
        }

        private void HandleDamaged(DamageContext ctx)
        {
            _hurtAnimTimer = 0.22f;
            if (hitSparkVfx != null) hitSparkVfx.Play();
        }

        private void LateUpdate()
        {
            if (bodyRenderer == null) return;

            float dt = Time.deltaTime;
            if (_shootAnimTimer > 0f) _shootAnimTimer -= dt;
            if (_hurtAnimTimer > 0f) _hurtAnimTimer -= dt;
            if (_muzzleLightTimer > 0f)
            {
                _muzzleLightTimer -= dt;
                if (_muzzleLightTimer <= 0f && muzzleFlashLight != null) muzzleFlashLight.enabled = false;
            }

            int facing = _controller != null ? _controller.FacingDirection : 1;
            bool flip = facing < 0;
            bodyRenderer.flipX = flip;
            if (emissionRenderer != null) emissionRenderer.flipX = flip;

            PlayerLocomotionState state = _controller != null ? _controller.State : PlayerLocomotionState.Idle;

            // Landing dust burst
            if ((_prevState == PlayerLocomotionState.Fall || _prevState == PlayerLocomotionState.WallSlide) &&
                (state == PlayerLocomotionState.Idle || state == PlayerLocomotionState.Run))
            {
                if (footstepDust != null) footstepDust.Emit(7);
            }
            _prevState = state;

            // Running dust puff
            if (state == PlayerLocomotionState.Run && footstepDust != null && !footstepDust.isPlaying)
            {
                footstepDust.Play();
            }
            else if (state != PlayerLocomotionState.Run && footstepDust != null && footstepDust.isPlaying)
            {
                footstepDust.Stop(true, ParticleSystemStopBehavior.StopEmitting);
            }

            Sprite[] activeClip = idleFrames;
            Sprite[] activeEmission = idleEmissionFrames;
            bool loop = true;
            float fps = framesPerSecond;

            bool attacking = _melee != null && _melee.IsAttacking;
            if (_hurtAnimTimer > 0f && hurtFrames != null && hurtFrames.Length > 0)
            {
                activeClip = hurtFrames;
                activeEmission = null;
                fps = 12f;
            }
            else if (attacking)
            {
                int step = Mathf.Clamp(_melee.CurrentComboStep, 1, 3);
                if (step != _lastAttackStep)
                {
                    _lastAttackStep = step;
                    _frameIndex = 0;
                    _animTimer = 0f;
                }
                activeClip = step == 3 && attack3Frames != null && attack3Frames.Length > 0 ? attack3Frames
                    : step == 2 && attack2Frames != null && attack2Frames.Length > 0 ? attack2Frames
                    : attack1Frames != null && attack1Frames.Length > 0 ? attack1Frames : idleFrames;
                activeEmission = null;
                fps = 16f;
                loop = false;
            }
            else if (_shootAnimTimer > 0f && shootFrames != null && shootFrames.Length > 0)
            {
                activeClip = shootFrames;
                activeEmission = null;
                fps = 15f;
                loop = false;
            }
            else
            {
                _lastAttackStep = 0;
                switch (state)
                {
                    case PlayerLocomotionState.Run:
                        if (runFrames != null && runFrames.Length > 0)
                        {
                            activeClip = runFrames;
                            activeEmission = runEmissionFrames;
                            fps = 12f;
                        }
                        break;
                    case PlayerLocomotionState.JumpAscend:
                    case PlayerLocomotionState.WallJump:
                        if (jumpFrames != null && jumpFrames.Length > 0)
                        {
                            activeClip = jumpFrames;
                            activeEmission = null;
                            loop = false;
                        }
                        break;
                    case PlayerLocomotionState.Fall:
                        if (fallFrames != null && fallFrames.Length > 0)
                        {
                            activeClip = fallFrames;
                            activeEmission = null;
                        }
                        break;
                    case PlayerLocomotionState.WallSlide:
                        if (wallSlideFrames != null && wallSlideFrames.Length > 0)
                        {
                            activeClip = wallSlideFrames;
                            activeEmission = null;
                        }
                        break;
                }
            }

            if (activeClip != null && activeClip.Length > 0)
            {
                _animTimer += dt * fps;
                if (_animTimer >= 1f)
                {
                    int stepAdvance = Mathf.FloorToInt(_animTimer);
                    _animTimer -= stepAdvance;
                    _frameIndex = loop
                        ? (_frameIndex + stepAdvance) % activeClip.Length
                        : Mathf.Min(_frameIndex + stepAdvance, activeClip.Length - 1);
                }
                int idx = Mathf.Clamp(_frameIndex, 0, activeClip.Length - 1);
                bodyRenderer.sprite = activeClip[idx];

                if (emissionRenderer != null)
                {
                    if (activeEmission != null && idx < activeEmission.Length && activeEmission[idx] != null)
                    {
                        emissionRenderer.enabled = true;
                        emissionRenderer.sprite = activeEmission[idx];
                    }
                    else
                    {
                        emissionRenderer.enabled = false;
                    }
                }
            }

            // Crisp pixel-art baton slash arc
            if (slashArcRenderer != null)
            {
                if (attacking && slashArcFrames != null && slashArcFrames.Length > 0)
                {
                    slashArcRenderer.enabled = true;
                    slashArcRenderer.flipX = flip;
                    int step = Mathf.Clamp(_melee.CurrentComboStep, 1, 3);
                    slashArcRenderer.flipY = step == 2;
                    slashArcRenderer.transform.localPosition = new Vector3(facing * 0.92f, 0.05f, -0.05f);
                    int arcIdx = Mathf.Clamp(_frameIndex, 0, slashArcFrames.Length - 1);
                    slashArcRenderer.sprite = slashArcFrames[arcIdx];
                    slashArcRenderer.color = step == 3
                        ? new Color(1f, 0.62f, 0.25f, 0.95f)
                        : new Color(0.55f, 0.96f, 0.95f, 0.90f);
                }
                else
                {
                    slashArcRenderer.enabled = false;
                }
            }

            // Sync invulnerability alpha from root SpriteRenderer if present
            if (_health != null && _health.IsInvulnerable)
            {
                float flashAlpha = Mathf.PingPong(Time.time * 14f, 1f) > 0.45f ? 1f : 0.35f;
                Color c = bodyRenderer.color;
                c.a = flashAlpha;
                bodyRenderer.color = c;
            }
            else if (bodyRenderer.color.a < 0.99f)
            {
                Color c = bodyRenderer.color;
                c.a = 1f;
                bodyRenderer.color = c;
            }
        }
    }
}
