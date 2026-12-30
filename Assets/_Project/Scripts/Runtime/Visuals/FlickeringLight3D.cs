using UnityEngine;

namespace UnderTheRain.Visuals
{
    public enum LightFlickerStyle
    {
        GentleBreath,
        FailingFluorescent,
        ElectricSpark,
        TerminalPulse
    }

    /// <summary>
    /// Animates practical 3D lights and optional HDR emissive renderers so every 2.5D room feels alive
    /// (art-bible §3.4 & §6: failing metro fluorescents, flickering amber emergency beacons, sparking cables,
    /// pulsing Domus lab terminals).
    /// </summary>
    public sealed class FlickeringLight3D : MonoBehaviour
    {
        [SerializeField] private Light targetLight;
        [SerializeField] private Renderer emissiveRenderer;
        [SerializeField] private LightFlickerStyle style = LightFlickerStyle.GentleBreath;
        [SerializeField, Min(0f)] private float baseIntensity = 2.2f;
        [SerializeField, Range(0f, 1f)] private float amplitude = 0.25f;
        [SerializeField, Min(0.1f)] private float speed = 2.4f;
        [SerializeField] private Color baseEmissionColor = new Color(0.94f, 0.71f, 0.36f, 1f);
        [SerializeField] private ParticleSystem sparkBurstOnDrop;

        private float _phaseOffset;
        private MaterialPropertyBlock _mpb;
        private bool _wasDropped;
        private static readonly int EmissionColorId = Shader.PropertyToID("_EmissionColor");
        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");

        public void Configure(
            Light lightComp,
            Renderer emissive,
            LightFlickerStyle mode,
            float intensity,
            float amp,
            float rate,
            Color emissionColor,
            ParticleSystem sparks = null)
        {
            targetLight = lightComp;
            emissiveRenderer = emissive;
            style = mode;
            baseIntensity = intensity;
            amplitude = amp;
            speed = rate;
            baseEmissionColor = emissionColor;
            sparkBurstOnDrop = sparks;
        }

        private void Awake()
        {
            if (targetLight == null) targetLight = GetComponent<Light>();
            _phaseOffset = Mathf.Abs(transform.position.x * 1.37f + transform.position.y * 0.73f);
            _mpb = new MaterialPropertyBlock();
        }

        private void Update()
        {
            float t = Time.time * speed + _phaseOffset;
            float factor = 1f;

            switch (style)
            {
                case LightFlickerStyle.GentleBreath:
                    factor = 1f + Mathf.Sin(t) * amplitude * 0.5f + Mathf.Sin(t * 2.3f) * amplitude * 0.2f;
                    break;

                case LightFlickerStyle.FailingFluorescent:
                    float n = Mathf.PerlinNoise(t * 2.8f, _phaseOffset);
                    bool stutter = n < 0.24f || (Mathf.Sin(t * 0.75f) > 0.88f && Mathf.Sin(t * 19f) > 0f);
                    factor = stutter ? (0.12f + n * 0.3f) : (1f + (n - 0.5f) * amplitude);
                    if (stutter && !_wasDropped && sparkBurstOnDrop != null)
                    {
                        sparkBurstOnDrop.Emit(4);
                    }
                    _wasDropped = stutter;
                    break;

                case LightFlickerStyle.ElectricSpark:
                    float burst = Mathf.PerlinNoise(t * 6.5f, _phaseOffset * 2.1f);
                    bool flash = burst > 0.74f;
                    factor = flash ? (1.4f + (burst - 0.74f) * 4.5f) : 0.06f;
                    if (flash && !_wasDropped && sparkBurstOnDrop != null)
                    {
                        sparkBurstOnDrop.Emit(6);
                    }
                    _wasDropped = flash;
                    break;

                case LightFlickerStyle.TerminalPulse:
                    factor = 0.85f + 0.25f * Mathf.Sin(t * 1.6f);
                    break;
            }

            if (targetLight != null)
            {
                targetLight.intensity = Mathf.Max(0f, baseIntensity * factor);
            }

            if (emissiveRenderer != null)
            {
                emissiveRenderer.GetPropertyBlock(_mpb);
                Color hdr = baseEmissionColor * Mathf.Max(0.08f, factor * 2.1f);
                _mpb.SetColor(EmissionColorId, hdr);
                _mpb.SetColor(BaseColorId, baseEmissionColor * Mathf.Clamp(factor, 0.2f, 1.2f));
                emissiveRenderer.SetPropertyBlock(_mpb);
            }
        }
    }
}
