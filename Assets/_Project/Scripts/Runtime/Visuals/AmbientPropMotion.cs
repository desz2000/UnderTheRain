using UnityEngine;

namespace UnderTheRain.Visuals
{
    public enum AmbientMotionKind
    {
        PendulumSway,
        GentleBob,
        SubtleTremor,
        ScurryBackAndForth
    }

    /// <summary>
    /// Adds subtle environmental movement to hanging cables, chains, war-prototype carcass,
    /// floating holographic terminal readouts, and metro rats so no screen ever feels frozen (art-bible §3.4 & §8).
    /// </summary>
    public sealed class AmbientPropMotion : MonoBehaviour
    {
        [SerializeField] private AmbientMotionKind kind = AmbientMotionKind.PendulumSway;
        [SerializeField] private float amplitude = 3.5f;
        [SerializeField] private float frequency = 1.15f;
        [SerializeField] private float scurrySpan = 2.8f;

        private Vector3 _startLocalPos;
        private Quaternion _startLocalRot;
        private Vector3 _startLocalScale;
        private float _phase;
        private float _pauseTimer;
        private int _scurryDir = 1;
        private float _scurryOffset;

        public void Configure(AmbientMotionKind motionKind, float amp, float freq, float span = 2.8f)
        {
            kind = motionKind;
            amplitude = amp;
            frequency = freq;
            scurrySpan = span;
        }

        private void Awake()
        {
            _startLocalPos = transform.localPosition;
            _startLocalRot = transform.localRotation;
            _startLocalScale = transform.localScale;
            _phase = Mathf.Abs(transform.position.x * 0.91f + transform.position.y * 1.43f);
        }

        private void Update()
        {
            float t = Time.time * frequency + _phase;

            switch (kind)
            {
                case AmbientMotionKind.PendulumSway:
                    float angleZ = Mathf.Sin(t) * amplitude + Mathf.Sin(t * 2.1f) * (amplitude * 0.22f);
                    transform.localRotation = _startLocalRot * Quaternion.Euler(0f, 0f, angleZ);
                    break;

                case AmbientMotionKind.GentleBob:
                    float dy = Mathf.Sin(t) * amplitude;
                    transform.localPosition = _startLocalPos + new Vector3(0f, dy, 0f);
                    break;

                case AmbientMotionKind.SubtleTremor:
                    float jx = (Mathf.PerlinNoise(t * 8f, _phase) - 0.5f) * amplitude;
                    float jy = (Mathf.PerlinNoise(_phase, t * 8f) - 0.5f) * amplitude;
                    transform.localPosition = _startLocalPos + new Vector3(jx, jy, 0f);
                    break;

                case AmbientMotionKind.ScurryBackAndForth:
                    if (_pauseTimer > 0f)
                    {
                        _pauseTimer -= Time.deltaTime;
                        return;
                    }
                    _scurryOffset += _scurryDir * amplitude * Time.deltaTime;
                    if (Mathf.Abs(_scurryOffset) >= scurrySpan)
                    {
                        _scurryOffset = Mathf.Clamp(_scurryOffset, -scurrySpan, scurrySpan);
                        _scurryDir = -_scurryDir;
                        _pauseTimer = 1.4f + Mathf.PingPong(_phase, 1.8f);
                    }
                    transform.localPosition = _startLocalPos + new Vector3(_scurryOffset, Mathf.Abs(Mathf.Sin(Time.time * 18f)) * 0.03f, 0f);
                    transform.localScale = new Vector3(Mathf.Abs(_startLocalScale.x) * _scurryDir, _startLocalScale.y, _startLocalScale.z);
                    break;
            }
        }
    }
}
