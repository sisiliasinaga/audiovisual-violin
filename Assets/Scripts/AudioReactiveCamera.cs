using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class AudioReactiveCamera : MonoBehaviour
{
    [Header("Sources")]
    public AudioFeatures audioFeatures;
    public Transform target;

    [Header("Base Positioning")]
    public float baseDistance = 5f;
    public Vector3 baseOffset = new Vector3(0f, 1.5f, 0f);
    public float followLerpSpeed = 5f;

    [Header("Energy-Based Zoom")]
    public float minDistance = 4f;
    public float maxDistance = 7f;
    public float energyZoomSmooth = 0.2f;

    [Header("Orbit and Sway (Rhythmic Drive)")]
    public bool enableOrbit = true;
    public float baseOrbitSpeed = 10f;
    public float maxExtraOrbitSpeed = 40f;
    public float swayAmplitude = 0.4f;
    public float swaySpeed = 1.5f;

    [Header("Register-Based Framing")]
    public bool useRegisterYOffset = true;
    public float registerYOffsetFactor = 0.8f;
    public float registerLerpSpeed = 3f;

    [Header("Instability Shake (Harmonic Stability)")]
    public bool enableShake = true;
    public float maxShakeAmplitude = 0.15f;
    public float shakeFrequency = 20f;

    private float _energyZoomFactor;
    private float _orbitAngle;
    private float _registerOffsetY;

    // Start is called before the first frame update
    void Start()
    {
        // initialize orbit angle based on current camera position relative to target
        if (target != null)
        {
            Vector3 toCamera = transform.position - target.position;
            _orbitAngle = Mathf.Atan2(toCamera.x, toCamera.z) * Mathf.Rad2Deg;
        }
    }

    // late update to ensure it runs after orb moves
    void LateUpdate()
    {
        if (!audioFeatures || !target) return;

        // --- read features ---
        float rms = audioFeatures.rms;
        float rhythmicDrive = Mathf.Clamp01(audioFeatures.rhythmicDrive);
        float stability = Mathf.Clamp01(audioFeatures.harmonicStability);
        float registerIdx = Mathf.Clamp01(audioFeatures.registerIndex);

        // --- energy-based zoom ---
        float energyNorm = Mathf.InverseLerp(0.01f, 0.2f, rms);
        energyNorm = Mathf.Clamp01(energyNorm);
        _energyZoomFactor = Mathf.Lerp(_energyZoomFactor, energyNorm, energyZoomSmooth);
        float distance = Mathf.Lerp(maxDistance, minDistance, _energyZoomFactor);

        // --- register-based Y offset ---
        if (useRegisterYOffset)
        {
            float targetOffsetY = Mathf.Lerp(-registerYOffsetFactor, registerYOffsetFactor, registerIdx);
            _registerOffsetY = Mathf.Lerp(_registerOffsetY, targetOffsetY, Time.deltaTime * registerLerpSpeed);
        }
        else
        {
            _registerOffsetY = 0f;
        }

        // --- orbit and sway ---
        float orbitSpeed = baseOrbitSpeed + maxExtraOrbitSpeed * rhythmicDrive;
        if (enableOrbit)
        {
            _orbitAngle += orbitSpeed * Time.deltaTime;
        }

        float orbitRad = _orbitAngle * Mathf.Deg2Rad;
        Vector3 orbitDir = new Vector3(Mathf.Sin(orbitRad), 0f, Mathf.Cos(orbitRad));

        // --- horizontal sway based on time and drive ---
        float sway = swayAmplitude * rhythmicDrive * Mathf.Sin(Time.time * swaySpeed * orbitRad);
        Vector3 right = Vector3.Cross(Vector3.up, orbitDir).normalized;
        Vector3 swayOffset = right * sway;

        // --- base camera position (no shake yet) ---
        Vector3 desiredPos = target.position + baseOffset + Vector3.up * _registerOffsetY + orbitDir * (-distance) + swayOffset;

        // --- instability shake ---
        if (enableShake)
        {
            float shakeAmp = maxShakeAmplitude * (1f - stability);

            float sx = (Mathf.PerlinNoise(Time.time * shakeFrequency, 0.0f) - 0.5f) * 2f;
            float sy = (Mathf.PerlinNoise(0.0f, Time.time * shakeFrequency) - 0.5f) * 2f;

            Vector3 shakeOffset = new Vector3(sx, sy, 0f) * shakeAmp;
            desiredPos += shakeOffset;
        }

        // --- smoothly move camera and look at target ---
        transform.position = Vector3.Lerp(transform.position, desiredPos, Time.deltaTime * followLerpSpeed);
        transform.LookAt(target.position + baseOffset + Vector3.up * _registerOffsetY);
    }
}
