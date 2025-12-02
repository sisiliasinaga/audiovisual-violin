using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(AudioSource))]
public class AudioFeatures : MonoBehaviour
{
    public AudioSource audioSource;
    public int fftSize = 1024;

    private float[] timeBuffer;
    private float[] spectrum;

    [Header("Features")]
    public float rms;
    public float spectralCentroid;
    public float onsetDensity;
    public float registerIndex;
    public float harmonicStability;
    public float rhythmicDrive;

    private float prevEnergy = 0f;
    private int[] onsetHistory;
    private int frameCount = 0;

    private float[] onsetEnvelope;
    private int envIndex = 0;

    public int historyFrames = 60;
    public int envSize = 240;

    private float prevCentroid = 0f;
    private float prevRegister = 0f;
    private float prevStability = 0f;
    private float tempoEstimate = 0f;

    private int fs = 44100;
    
    void Awake()
    {
        if (!audioSource)
            audioSource = GetComponent<AudioSource>();

        timeBuffer = new float[fftSize];
        spectrum = new float[fftSize];
        onsetHistory = new int[historyFrames];
        onsetEnvelope = new float[envSize];

        fs = AudioSettings.outputSampleRate;
    }

    private void Update()
    {
        ExtractFeatures();
    }

    void ExtractFeatures()
    {
        // time domain samples
        audioSource.GetOutputData(timeBuffer, 0);

        // RMS
        float sumSq = 0f;
        for (int i = 0; i < timeBuffer.Length; i++)
        {
            sumSq += timeBuffer[i] * timeBuffer[i];
        }
        float energy = Mathf.Sqrt(sumSq / timeBuffer.Length);
        rms = Mathf.Lerp(rms, energy, 0.2f);

        // onset density
        float diff = Mathf.Max(0f, energy - prevEnergy);
        prevEnergy = energy;

        bool isOnset = diff > 0.01f;  // tune this threshold

        int idx = frameCount % historyFrames;
        onsetHistory[idx] = isOnset ? 1 : 0;

        int onsetCount = 0;
        for (int i = 0; i < historyFrames; i++)
        {
            onsetCount += onsetHistory[i];
        }
        onsetDensity = (float)onsetCount / historyFrames;

        // save envelope for tempo
        onsetEnvelope[envIndex] = diff;
        envIndex = (envIndex + 1) % envSize;

        frameCount++;

        // frequency domain samples
        audioSource.GetSpectrumData(spectrum, 0, FFTWindow.BlackmanHarris);
        float nyquist = fs / 2f;
        float freqBinWidth = nyquist / (spectrum.Length - 1);

        // spectral centroid
        float magSum = 0f;
        float weightedSum = 0f;
        for (int i = 0; i < spectrum.Length; i++)
        {
            float mag = spectrum[i];
            float freq = i * freqBinWidth;
            magSum += mag;
            weightedSum += mag * freq;
        }

        float centroidHz = (magSum > 0f) ? (weightedSum / magSum) : 0f;
        float centroidNorm = centroidHz / nyquist;
        spectralCentroid = Mathf.Lerp(prevCentroid, centroidNorm, 0.2f);
        prevCentroid = spectralCentroid;

        // register via band energies
        float lowEnergy = 0f, midEnergy = 0f, highEnergy = 0f;
        for (int i = 0; i < spectrum.Length; i++)
        {
            float freq = i * freqBinWidth;
            float mag = spectrum[i];
            if (freq < 500f)
                lowEnergy += mag;
            else if (freq < 2000f)
                midEnergy += mag;
            else
                highEnergy += mag;
        }

        float totalEnergy = lowEnergy + midEnergy + highEnergy + 1e-6f;
        float regIdx = (lowEnergy / totalEnergy * 0f) + (midEnergy / totalEnergy * 0.5f) + (highEnergy / totalEnergy * 1f);

        registerIndex = Mathf.Lerp(prevRegister, regIdx, 0.2f);
        prevRegister = registerIndex;

        // spectral flatness as harmonic stability proxy
        int K = spectrum.Length;
        double logSum = 0.0;
        double linSum = 0.0;
        const double eps = 1e-12;
        for (int k = 0; k < K; k++)
        {
            double p = spectrum[k] * spectrum[k] + eps;
            logSum += Mathf.Log((float)p);
            linSum += p;
        }
        double geoMean = Mathf.Exp((float)logSum / K);
        double arithMean = linSum / K;
        double flatness = geoMean / arithMean;
        float stability = (float)(1.0 - flatness);
        harmonicStability = Mathf.Lerp(prevStability, stability, 0.2f);
        prevStability = harmonicStability;

        // rhythmic drive via autocorrelation of onset envelope
        if (frameCount % 10 == 0)
        {
            int maxLag = envSize / 2;
            float bestScore = 0f;
            int bestLag = 0;

            for (int lag = 10; lag < maxLag; lag++)
            {
                float score = 0f;
                for (int i = 0; i < envSize - lag; i++)
                {
                    score += onsetEnvelope[i] * onsetEnvelope[i + lag];
                }

                if (score > bestScore)
                {
                    bestScore = score;
                    bestLag = lag;
                }
            }

            if (bestLag > 0)
            {
                float secondsPerLag = bestLag * Time.deltaTime;
                float bpm = 60f / Mathf.Max(secondsPerLag, 0.001f);
                tempoEstimate = Mathf.Lerp(tempoEstimate, bpm, 0.2f);
            }
        }

        rhythmicDrive = Mathf.InverseLerp(60f, 180f, tempoEstimate);
    }
}
