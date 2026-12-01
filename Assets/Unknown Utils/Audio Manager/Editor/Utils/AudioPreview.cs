#if UNITY_EDITOR
using System;
using System.Reflection;
using UnityEditor;
using UnityEngine;

public static class AudioPreview {

    private static readonly System.Type audioUtilType = typeof(Editor).Assembly.GetType("UnityEditor.AudioUtil");

    private static readonly MethodInfo playAudioMethod = audioUtilType?.GetMethod(
            "PlayPreviewClip",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic,
            null,
            new[] { typeof(AudioClip), typeof(int), typeof(bool) },
            null
        );

    private static readonly MethodInfo stopAudioMethod =
        audioUtilType?.GetMethod(
            "StopAllPreviewClips",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic
        );

    private static readonly MethodInfo isPlayingMethod =
        audioUtilType?.GetMethod(
            "IsPreviewClipPlaying",
            BindingFlags.Static | BindingFlags.Public | BindingFlags.NonPublic
        );

    public static void Play(AudioClip clip, int startSample) {
        if(clip == null || playAudioMethod == null)
            return;

        Stop();

        playAudioMethod.Invoke(null, new object[] { clip, startSample, false });
    }

    public static void Stop() {
        stopAudioMethod?.Invoke(null, null);
    }

    public static bool IsPlaying() {
        if(isPlayingMethod == null)
            return false;

        return (bool)isPlayingMethod.Invoke(null, null);
    }

    #region preview image generation

    public static float[] GetWaveform(AudioClip audio, int size, float sensitivity = 1f) {
        if(audio == null || size <= 0)
            return Array.Empty<float>();

        int channels = audio.channels;
        int totalSamples = audio.samples * channels;

        float[] samples = new float[totalSamples];
        audio.GetData(samples, 0);

        float[] waveform = new float[size];
        int[] counts = new int[size];

        int packSize = Mathf.Max(1, audio.samples / size);

        for(int i = 0; i < samples.Length; i++) {
            int frame = i / channels;
            int bucket = Mathf.Min(frame / packSize, size - 1);

            waveform[bucket] += Mathf.Abs(samples[i]);
            counts[bucket]++;
        }

        float max = 0f;

        for(int i = 0; i < size; i++) {
            if(counts[i] > 0)
                waveform[i] /= counts[i];

            max = Mathf.Max(max, waveform[i]);
        }

        if(max > 0f) {
            float scale = Mathf.Max(0f, sensitivity) / max;

            for(int i = 0; i < size; i++)
                waveform[i] = Mathf.Clamp01(waveform[i] * scale);
        }

        return waveform;
    }

    public static Texture2D PaintWaveformSpectrum(float[] waveform, int height, Color color) {
        if(waveform == null || waveform.Length == 0 || height <= 0)
            return null;

        int width = waveform.Length;

        Texture2D texture = new Texture2D(
            width,
            height,
            TextureFormat.RGBA32,
            false
        );

        texture.filterMode = FilterMode.Point;
        texture.wrapMode = TextureWrapMode.Clamp;

        Color[] pixels = new Color[width * height];

        int mid = height / 2;

        for(int x = 0; x < width; x++) {
            int half = Mathf.RoundToInt(
                Mathf.Clamp01(waveform[x]) * mid
            );

            for(int y = 0; y <= half; y++) {
                int up = mid + y;
                int down = mid - y;

                if(up < height)
                    pixels[up * width + x] = color;

                if(down >= 0)
                    pixels[down * width + x] = color;
            }
        }

        texture.SetPixels(pixels);
        texture.Apply(false, false);

        return texture;
    }

    #endregion

}
#endif