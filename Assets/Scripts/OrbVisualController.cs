using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class OrbVisualController : MonoBehaviour
{
    [Header("Sources")]
    public AudioFeatures audioFeatures;

    [Header("Orb Visuals")]
    public Renderer orbRenderer;
    public Gradient colorByBrightness;
    public float minRms = 0.01f;
    public float maxRms = 0.2f;
    public Vector2 scaleRange = new Vector2(0.8f, 1.4f);
    public float emissionIntensity = 4f;

    [Header("Vertical Motion (Register)")]
    public bool useRegisterHeight = true;
    public Vector2 heightRange = new Vector2(-1f, 1.5f);
    public float heightLerpSpeed = 5f;

    [Header("Particles")]
    public ParticleSystem orbParticles;
    public float minEmissionRate = 5f;
    public float maxEmissionRate = 80f;

    [Header("Stability and turbulence")]
    public bool useStabilityForNoise = true;
    public float minNoiseStrength = 0f;
    public float maxNoiseStrength = 0.5f;

    // internal state
    private Material _orbMatInstance;
    private float _energySmooth;
    private float _baseY;
    private bool _initializedBaseY = false;

    void Awake()
    {  
        if (!orbRenderer)
            orbRenderer = GetComponent<Renderer>();
        // create material instance
        _orbMatInstance = orbRenderer.material;
    }

    void Start()
    {
        // store starting Y so we can offset from there
        _baseY = transform.position.y;
        _initializedBaseY = true;

        // set initial noise strength based on stability
        if (orbParticles != null && useStabilityForNoise && audioFeatures != null)
        {
            var noise = orbParticles.noise;
            noise.enabled = true;
        }
    }

    // Update is called once per frame
    void Update()
    {
        if (!audioFeatures)
            return;

        // read features
        float rms = audioFeatures.rms;
        float brightness = Mathf.Clamp01(audioFeatures.spectralCentroid);
        float registerIdx = Mathf.Clamp01(audioFeatures.registerIndex);
        float stability = Mathf.Clamp01(audioFeatures.harmonicStability);

        // normalize and smooth energy
        float energy = Mathf.InverseLerp(minRms, maxRms, rms);
        energy = Mathf.Clamp01(energy);
        _energySmooth = Mathf.Lerp(_energySmooth, energy, 0.3f);

        // color from brightness (centroid)
        Color orbColor = colorByBrightness.Evaluate(brightness);

        // orb scale
        float targetScale = Mathf.Lerp(scaleRange.x, scaleRange.y, _energySmooth);
        transform.localScale = Vector3.one * targetScale;

        // emission
        _orbMatInstance.SetColor("_Color", orbColor);
        Color emissionColor = orbColor * (_energySmooth * emissionIntensity);
        _orbMatInstance.SetColor("_EmissionColor", emissionColor);

        // vertical movement from register
        if (useRegisterHeight && _initializedBaseY)
        {
            float targetOffsetY = Mathf.Lerp(heightRange.x, heightRange.y, registerIdx);
            Vector3 pos = transform.position;
            float desiredY = _baseY + targetOffsetY;
            pos.y = Mathf.Lerp(pos.y, desiredY, Time.deltaTime * heightLerpSpeed);
            transform.position = pos;
        }

        // particle emission rate
        if (orbParticles != null)
        {
            var emission = orbParticles.emission;
            float emissionRate = Mathf.Lerp(minEmissionRate, maxEmissionRate, _energySmooth);
            emission.rateOverTime = emissionRate;

            // particle turbulence from stability
            if (useStabilityForNoise)
            {
                var noise = orbParticles.noise;
                float instability = 1f - stability;
                float noiseStrength = Mathf.Lerp(minNoiseStrength, maxNoiseStrength, instability);
                noise.strength = noiseStrength;
            }
        }
    }

    void OnDestroy()
    {
        // clean up instanced material
        if (Application.isPlaying && _orbMatInstance)
        {
            Destroy(_orbMatInstance);
        }
    }
}
