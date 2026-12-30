using UnityEngine;
using UnityEngine.Rendering;
using UnderTheRain.Combat;
using UnderTheRain.Enemies;

namespace UnderTheRain.Visuals
{
    /// <summary>
    /// Animates hive robots (Scout, Worker, Drone) at 10-12 FPS and updates their HDR emissive sensor eye
    /// and mini sensor light by perception state per art-bible §9:
    /// Dormant (off), Patrol (cold cyan-amber), Alerted (bright amber-orange), Chasing/Telegraph (crimson red),
    /// Hesitating from Kitty's neural anomaly (glitching cyan/gold strobe).
    /// </summary>
    public sealed class RobotVisualAnimator : MonoBehaviour
    {
        [SerializeField] private SpriteRenderer bodyRenderer;
        [SerializeField] private SpriteRenderer sensorEmissionRenderer;
        [SerializeField] private Light sensorLight;
        [SerializeField] private Sprite[] idleFrames;
        [SerializeField] private Sprite[] moveFrames;
        [SerializeField] private Sprite[] sensorFrames;
        [SerializeField, Range(6f, 16f)] private float fps = 10f;

        private PatrolInterferenceTarget _patrol;
        private EnemyAwareness _awareness;
        private HealthComponent _health;
        private Vector3 _lastPos;
        private float _timer;
        private int _frame;
        private float _hitFlashTimer;

        private static readonly Color PatrolSensor = new Color(0.28f, 0.85f, 0.82f, 1f) * 1.8f;
        private static readonly Color AlertSensor = new Color(1.0f, 0.68f, 0.20f, 1f) * 2.5f;
        private static readonly Color ChaseSensor = new Color(1.0f, 0.22f, 0.20f, 1f) * 3.0f;
        private static readonly Color HesitateA = new Color(0.306f, 0.804f, 0.769f, 1f) * 2.8f;
        private static readonly Color HesitateB = new Color(1.0f, 0.85f, 0.30f, 1f) * 1.2f;

        private void Awake()
        {
            _patrol = GetComponent<PatrolInterferenceTarget>();
            _awareness = GetComponent<EnemyAwareness>();
            _health = GetComponent<HealthComponent>();
            _lastPos = transform.position;

            if (bodyRenderer != null)
            {
                bodyRenderer.shadowCastingMode = ShadowCastingMode.On;
                bodyRenderer.receiveShadows = true;
            }
        }

        private void OnEnable()
        {
            if (_health != null) _health.OnDamaged += HandleDamaged;
        }

        private void OnDisable()
        {
            if (_health != null) _health.OnDamaged -= HandleDamaged;
        }

        private void HandleDamaged(DamageContext ctx)
        {
            _hitFlashTimer = 0.09f;
        }

        private void LateUpdate()
        {
            if (bodyRenderer == null) return;

            float dt = Time.deltaTime;
            if (_hitFlashTimer > 0f) _hitFlashTimer -= dt;

            float speed = dt > 0.0001f ? (transform.position - _lastPos).magnitude / dt : 0f;
            _lastPos = transform.position;

            bool flip = _patrol != null && _patrol.Facing < 0;
            bodyRenderer.flipX = flip;
            if (sensorEmissionRenderer != null) sensorEmissionRenderer.flipX = flip;

            bool dormant = _patrol != null && _patrol.IsDormant;
            bool hesitating = _patrol != null && _patrol.IsHesitating;
            bool telegraphing = _patrol != null && _patrol.IsTelegraphing;

            Sprite[] clip = (!dormant && !hesitating && speed > 0.25f && moveFrames != null && moveFrames.Length > 0)
                ? moveFrames
                : idleFrames;

            if (clip != null && clip.Length > 0)
            {
                if (!dormant && !hesitating)
                {
                    _timer += dt * (clip == moveFrames ? fps * 1.15f : fps * 0.75f);
                    if (_timer >= 1f)
                    {
                        int adv = Mathf.FloorToInt(_timer);
                        _timer -= adv;
                        _frame = (_frame + adv) % clip.Length;
                    }
                }
                int idx = _frame % clip.Length;
                bodyRenderer.sprite = clip[idx];
                if (sensorEmissionRenderer != null && sensorFrames != null && sensorFrames.Length > 0)
                {
                    sensorEmissionRenderer.sprite = sensorFrames[idx % sensorFrames.Length];
                }
            }

            // Keep body crisp white tint (lit by 3D lights), dim slightly only when dormant, flash on hit
            if (_hitFlashTimer > 0f)
            {
                bodyRenderer.color = new Color(2.2f, 2.2f, 2.2f, 1f);
            }
            else if (dormant)
            {
                bodyRenderer.color = new Color(0.52f, 0.55f, 0.62f, 1f);
            }
            else if (hesitating)
            {
                float jitter = Mathf.Sin(Time.time * 48f) * 0.03f;
                bodyRenderer.transform.localPosition = new Vector3(jitter, 0f, 0f);
                bodyRenderer.color = new Color(0.88f, 0.95f, 1f, 1f);
            }
            else
            {
                bodyRenderer.transform.localPosition = Vector3.zero;
                bodyRenderer.color = Color.white;
            }

            // Sensor eye state color (HDR emissive + 3D point light)
            Color sensorCol = Color.black;
            float lightIntensity = 0f;

            if (!dormant)
            {
                if (hesitating)
                {
                    bool phase = Mathf.PingPong(Time.time * 16f, 1f) > 0.5f;
                    sensorCol = phase ? HesitateA : HesitateB;
                    lightIntensity = phase ? 1.8f : 0.4f;
                }
                else if (telegraphing)
                {
                    sensorCol = ChaseSensor * 1.35f;
                    lightIntensity = 2.6f;
                }
                else if (_awareness != null)
                {
                    switch (_awareness.State)
                    {
                        case EnemyAwarenessState.Alerted:
                        case EnemyAwarenessState.Searching:
                            sensorCol = AlertSensor;
                            lightIntensity = 1.6f;
                            break;
                        case EnemyAwarenessState.Chasing:
                            sensorCol = ChaseSensor;
                            lightIntensity = 2.2f;
                            break;
                        default:
                            sensorCol = PatrolSensor;
                            lightIntensity = 0.95f;
                            break;
                    }
                }
                else
                {
                    sensorCol = PatrolSensor;
                    lightIntensity = 0.95f;
                }
            }

            if (sensorEmissionRenderer != null)
            {
                sensorEmissionRenderer.enabled = !dormant;
                sensorEmissionRenderer.color = sensorCol;
            }

            if (sensorLight != null)
            {
                sensorLight.enabled = !dormant && lightIntensity > 0.01f;
                float maxComp = Mathf.Max(sensorCol.r, Mathf.Max(sensorCol.g, sensorCol.b), 0.01f);
                sensorLight.color = new Color(sensorCol.r / maxComp, sensorCol.g / maxComp, sensorCol.b / maxComp, 1f);
                sensorLight.intensity = lightIntensity;
            }
        }
    }
}
