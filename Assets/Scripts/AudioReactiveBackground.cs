using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(Renderer))]
public class AudioReactiveBackground : MonoBehaviour
{
    public AudioFeatures audioFeatures;

    [Header("Colors")]
    public Color lowBrightnessColor = new Color(0.1f, 0.0f, 0.2f);
    public Color highBrightnessColor = new Color(0.8f, 0.9f, 1.0f);

    [Header("Energy Mapping")]
    public float minRMS = 0.01f;
    public float maxRMS = 0.2f;
    public float energySmooth = 0.2f;

    [Header("Ripples & Distortion")]
    public float baseRippleSpeed = 0.5f;
    public float rippleSpeedGain = 2.0f;
    public float maxDistortion = 0.4f;

    private Material _mat;
    private float _energySmoothed;

    void Awake()
    {
        _mat = GetComponent<Renderer>().material;
    }

    void Update()
    {
        if (!audioFeatures || !_mat) return;

        // --- read features ---
        float rms = audioFeatures.rms;
        float brightness = Mathf.Clamp01(audioFeatures.spectralCentroid);
        float rhythmicDrive = Mathf.Clamp01(audioFeatures.rhythmicDrive);
        float stability = Mathf.Clamp01(audioFeatures.harmonicStability);

        // --- energy normalization ---
        float energyNorm = Mathf.InverseLerp(minRMS, maxRMS, rms);
        energyNorm = Mathf.Clamp01(energyNorm);
        _energySmoothed = Mathf.Lerp(_energySmoothed, energyNorm, energySmooth);

        // --- color from brightness ---
        Color bgColor = Color.Lerp(lowBrightnessColor, highBrightnessColor, brightness);
        _mat.SetColor("_BaseColor", bgColor);

        // --- ripple speed from rhythmic drive ---
        float rippleSpeed = baseRippleSpeed + rippleSpeedGain * rhythmicDrive;
        _mat.SetFloat("_RippleSpeed", rippleSpeed);

        // --- distortion from instability ---
        float instability = 1.0f - stability;
        float distortionAmount = maxDistortion * instability * (0.3f + 0.7f *_energySmoothed);
        _mat.SetFloat("_DistortionAmount", distortionAmount);

        // --- energy-based intensity ---
        _mat.SetFloat("_EnergyIntensity", _energySmoothed);

        _mat.SetFloat("_TimeParam", Time.time);
    }

    void OnDestroy()
    {
        if (Application.isPlaying && _mat)
        {
            Destroy(_mat);
        }
    }
}
