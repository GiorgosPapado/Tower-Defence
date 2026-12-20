using System;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEngine;

/// <summary>
/// Synthesises the game's sound effects and its ambient loop as small mono WAV files in Assets/Art/Audio. They are
/// original to this project (no third-party audio). Seeded, so a rebuild writes the same bytes.
/// </summary>
public static class AudioForge
{
    const string Dir = "Assets/Art/Audio";
    const int Rate = 22050;
    const float LoopSeconds = 24f;
    const float Tau = 2f * Mathf.PI;

    /// <summary>Writes the clips and puts an AudioManager that uses them into the open scene.</summary>
    public static void Place()
    {
        var audio = new GameObject("Audio").AddComponent<AudioManager>();
        audio.music = Clip("ambient-loop", Ambient(), 0.6f, true);
        audio.click = Clip("click", Click(), 0.5f, false);
        audio.shot = Clip("shot", Shot(), 0.7f, false);
        audio.missile = Clip("missile", Missile(), 0.7f, false);
        audio.kill = Clip("kill", Kill(), 0.8f, false);
        audio.build = Clip("build", Build(), 0.6f, false);
        audio.leak = Clip("leak", Leak(), 0.6f, false);
        audio.wave = Clip("wave", Notes(new[] { 146.8f, 196f }, 0.3f, 0.7f), 0.6f, false);
        audio.win = Clip("win", Notes(new[] { 220f, 277.2f, 329.6f, 440f }, 0.22f, 0.8f), 0.6f, false);
        audio.lose = Clip("lose", Notes(new[] { 220f, 174.6f, 146.8f, 110f }, 0.26f, 0.9f), 0.6f, false);
    }

    // ---------- the sounds ----------

    static float[] Render(float seconds, Func<float, float> sample)
    {
        var data = new float[(int)(seconds * Rate)];
        for (int i = 0; i < data.Length; i++) data[i] = sample(i / (float)Rate);
        return data;
    }

    // Low-passed white noise; 'cutoff' is the share of the new value taken per sample.
    static Func<float, float> Noise(int seed)
    {
        var random = new System.Random(seed);
        float state = 0f;
        return cutoff => state += cutoff * ((float)(random.NextDouble() * 2.0 - 1.0) - state);
    }

    static float Decay(float t, float rate) { return Mathf.Exp(-t * rate) * Mathf.Clamp01(t * 400f); }

    static float Sine(float f, float t) { return Mathf.Sin(Tau * f * t); }

    static float[] Click() { return Render(0.07f, t => Sine(720f, t) * Decay(t, 90f) + Sine(1440f, t) * Decay(t, 160f) * 0.3f); }

    static float[] Shot()
    {
        var n = Noise(1);
        return Render(0.14f, t => n(0.35f) * Decay(t, 45f) + Sine(150f - 300f * t, t) * Decay(t, 30f) * 0.7f);
    }

    static float[] Missile()
    {
        var n = Noise(2);
        return Render(0.42f, t => n(0.04f + 0.3f * t) * Decay(t, 9f) * 2f + Sine(95f, t) * Decay(t, 14f) * 0.6f);
    }

    static float[] Kill()
    {
        var n = Noise(3);
        return Render(0.45f, t => n(0.12f * Mathf.Exp(-t * 4f) + 0.02f) * Decay(t, 8f) * 2.5f + Sine(68f - 40f * t, t) * Decay(t, 10f));
    }

    static float[] Build()
    {
        Func<float, float> tap = t => t < 0f ? 0f : (Sine(310f, t) + Sine(497f, t) * 0.6f + Sine(823f, t) * 0.3f) * Decay(t, 32f);
        return Render(0.32f, t => tap(t) + tap(t - 0.11f) * 0.7f);
    }

    static float[] Leak()
    {
        return Render(0.55f, t =>
        {
            float phase = Tau * (260f * t - 110f * t * t);
            return (Mathf.Sin(phase) + Mathf.Sin(phase * 3f) * 0.25f) * Mathf.Min(1f, t * 60f) * Mathf.Clamp01((0.55f - t) * 4f);
        });
    }

    // Soft horn notes, one after the other.
    static float[] Notes(float[] pitches, float step, float tail)
    {
        return Render(step * (pitches.Length - 1) + tail, t =>
        {
            float sum = 0f;
            for (int i = 0; i < pitches.Length; i++)
            {
                float u = t - i * step;
                if (u < 0f || u > tail) continue;
                float shape = Mathf.Min(1f, u * 25f) * Mathf.Exp(-u * 4f) * Mathf.Clamp01((tail - u) * 6f);
                sum += (Sine(pitches[i], u) + Sine(pitches[i] * 2f, u) * 0.3f + Sine(pitches[i] * 3f, u) * 0.1f) * shape;
            }
            return sum;
        });
    }

    // A slow minor pad over a little wind. Every frequency fits the loop a whole number of times, so it has no seam.
    static float[] Ambient()
    {
        float[] pitches = { 55f, 82.41f, 110f, 130.81f, 164.81f };
        float[] levels = { 1f, 0.6f, 0.45f, 0.25f, 0.18f };
        var n = Noise(4);
        float[] wind = Render(LoopSeconds + 1f, t => n(0.03f));
        float[] data = Render(LoopSeconds, t =>
        {
            float sum = 0f;
            for (int i = 0; i < pitches.Length; i++)
            {
                float f = Mathf.Round(pitches[i] * LoopSeconds) / LoopSeconds;
                float swell = 0.65f + 0.35f * Mathf.Sin(Tau * (i + 1) * t / LoopSeconds + i * 1.7f);
                sum += (Sine(f, t) + Sine(f + 2f / LoopSeconds, t)) * 0.5f * levels[i] * swell;
            }
            return sum;
        });
        int fade = data.Length >= Rate ? Rate : data.Length;
        for (int i = 0; i < data.Length; i++)
        {
            float noise = i < fade ? Mathf.Lerp(wind[data.Length + i], wind[i], i / (float)fade) : wind[i];
            data[i] += noise * 1.6f;
        }
        return data;
    }

    // ---------- files ----------

    static AudioClip Clip(string name, float[] data, float peak, bool loop)
    {
        Directory.CreateDirectory(Dir);
        string path = Dir + "/" + name + ".wav";
        byte[] wav = Wav(data, peak);
        File.WriteAllBytes(path, wav);
        AssetDatabase.ImportAsset(path);

        var importer = (AudioImporter)AssetImporter.GetAtPath(path);
        AudioImporterSampleSettings settings = importer.defaultSampleSettings;
        settings.compressionFormat = AudioCompressionFormat.Vorbis;
        settings.quality = 0.4f;
        settings.loadType = loop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
        importer.forceToMono = true;
        importer.defaultSampleSettings = settings;
        importer.SaveAndReimport();
        return AssetDatabase.LoadAssetAtPath<AudioClip>(path);
    }

    static byte[] Wav(float[] data, float peak)
    {
        float max = 1e-4f;
        foreach (float v in data) max = Mathf.Max(max, Mathf.Abs(v));
        var stream = new MemoryStream();
        using (var w = new BinaryWriter(stream, Encoding.ASCII))
        {
            w.Write(Encoding.ASCII.GetBytes("RIFF"));
            w.Write(36 + data.Length * 2);
            w.Write(Encoding.ASCII.GetBytes("WAVEfmt "));
            w.Write(16);
            w.Write((short)1);      // PCM
            w.Write((short)1);      // mono
            w.Write(Rate);
            w.Write(Rate * 2);
            w.Write((short)2);
            w.Write((short)16);
            w.Write(Encoding.ASCII.GetBytes("data"));
            w.Write(data.Length * 2);
            foreach (float v in data) w.Write((short)Mathf.RoundToInt(v / max * peak * 32767f));
        }
        return stream.ToArray();
    }
}
