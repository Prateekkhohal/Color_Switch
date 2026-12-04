using UnityEngine;

/// Procedural audio for Hue Hop: a chime pitched per colour on every hop, a rising arpeggio for stars
/// (higher with each combo step), sweeps for swap orbs, a noisy shatter on death, and a looping
/// chord-pad music bed. Everything is synthesized into AudioClips at start-up; no audio files.
public class HueHopAudio
{
    const int SR = 22050;
    // C5 E5 G5 A5: one note per colour index, so the hop chime tells you which colour you are.
    static readonly float[] HopHz = { 523.25f, 659.25f, 783.99f, 880f };

    readonly AudioSource fx, starFx, music;
    readonly AudioClip[] hop = new AudioClip[4];
    readonly AudioClip[] star = new AudioClip[13];
    AudioClip swap, die, milestone;
    bool started;

    public bool Muted { get; private set; }

    public HueHopAudio(Transform parent)
    {
        var go = new GameObject("HueHopAudio");
        go.transform.SetParent(parent, false);
        fx = go.AddComponent<AudioSource>(); fx.playOnAwake = false; fx.spatialBlend = 0; fx.volume = .55f;
        starFx = go.AddComponent<AudioSource>(); starFx.playOnAwake = false; starFx.spatialBlend = 0; starFx.volume = .4f;
        music = go.AddComponent<AudioSource>(); music.playOnAwake = false; music.loop = true; music.spatialBlend = 0; music.volume = .2f;

        for (int i = 0; i < 4; i++) hop[i] = Clip("hop", Synth(.3f, HopHz[i] * .9f, HopHz[i], 10f, .45f, .3f));
        for (int k = 0; k < star.Length; k++)
        {
            float b = 659.25f * Mathf.Pow(2f, k / 12f);
            var buf = new float[Mathf.RoundToInt(.45f * SR)];
            Add(buf, Synth(.22f, b, b, 9f, .32f, .2f), 0f);
            Add(buf, Synth(.22f, b * 1.26f, b * 1.26f, 9f, .32f, .2f), .06f);
            Add(buf, Synth(.3f, b * 1.5f, b * 1.5f, 6f, .32f, .2f), .12f);
            star[k] = Clip("star", buf);
        }
        swap = Clip("swap", Synth(.28f, 300f, 1200f, 5f, .3f, .15f));
        die = Clip("die", Synth(.6f, 240f, 40f, 4f, .5f, 0f, .5f));
        var m = new float[Mathf.RoundToInt(.7f * SR)];
        float[] chord = { 523.25f, 659.25f, 783.99f, 1046.5f };
        for (int i = 0; i < chord.Length; i++) Add(m, Synth(.5f, chord[i], chord[i], 4f, .28f, .2f), i * .07f);
        milestone = Clip("milestone", m);
        music.clip = Clip("music", MusicLoop());
    }

    static AudioClip Clip(string name, float[] data)
    {
        var c = AudioClip.Create(name, data.Length, 1, SR, false);
        c.SetData(data, 0);
        return c;
    }

    /// Sine with a 2nd harmonic, pitch glide f0 -> f1, exponential decay, optional noise. Click-free ends.
    static float[] Synth(float dur, float f0, float f1, float decay, float amp, float harm, float noise = 0f)
    {
        int n = Mathf.RoundToInt(dur * SR);
        var d = new float[n];
        float ph = 0;
        for (int i = 0; i < n; i++)
        {
            float t = i / (float)SR;
            float f = Mathf.Lerp(f0, f1, t / dur);
            ph += 2f * Mathf.PI * f / SR;
            float env = Mathf.Exp(-decay * t) * Mathf.Min(1f, t / .004f) * Mathf.Min(1f, (dur - t) / .03f);
            d[i] = amp * env * (Mathf.Sin(ph) + harm * Mathf.Sin(2f * ph) * Mathf.Exp(-t * 10f) + noise * (Random.value * 2f - 1f));
        }
        return d;
    }

    static void Add(float[] buf, float[] src, float at)
    {
        int o = Mathf.RoundToInt(at * SR);
        for (int i = 0; i < src.Length && o + i < buf.Length; i++)
            if (o + i >= 0) buf[o + i] += src[i];
    }

    /// Four-bar loop at 110 BPM: Am, F, C, G pads, an eighth-note pluck arpeggio and root bass.
    static float[] MusicLoop()
    {
        float beat = 60f / 110f, bar = beat * 4f;
        float[][] chords =
        {
            new[] { 110.00f, 130.81f, 164.81f },
            new[] { 87.31f, 110.00f, 130.81f },
            new[] { 130.81f, 164.81f, 196.00f },
            new[] { 98.00f, 123.47f, 146.83f },
        };
        int[] pattern = { 0, 1, 2, 1, 0, 1, 2, 1 };
        var buf = new float[Mathf.RoundToInt(bar * 4 * SR)];
        for (int b = 0; b < 4; b++)
        {
            float t0 = b * bar;
            var ch = chords[b];
            foreach (float f in ch) Add(buf, Synth(bar, f, f, .45f, .03f, .5f), t0);
            for (int e = 0; e < 8; e++)
            {
                float f = ch[pattern[e]] * 2f;
                Add(buf, Synth(.42f, f, f, 7f, .09f, .25f), t0 + e * beat * .5f);
            }
            Add(buf, Synth(beat * .9f, ch[0], ch[0], 3f, .16f, .15f), t0);
            Add(buf, Synth(beat * .9f, ch[0], ch[0], 3f, .14f, .15f), t0 + 2 * beat);
        }
        return buf;
    }

    /// First user gesture starts the music (browsers block audio before a click or key press).
    public void Unlock()
    {
        if (started) return;
        started = true;
        if (!Muted) music.Play();
    }

    public void ToggleMute()
    {
        Muted = !Muted;
        AudioListener.volume = Muted ? 0f : 1f;
    }

    public void SetPaused(bool paused)
    {
        AudioListener.pause = paused;
    }

    public void Hop(int colour) => fx.PlayOneShot(hop[colour]);
    public void Star(int combo) => starFx.PlayOneShot(star[Mathf.Clamp(combo, 0, star.Length - 1)]);
    public void Swap() => fx.PlayOneShot(swap);
    public void Die() => fx.PlayOneShot(die);
    public void Milestone() => fx.PlayOneShot(milestone);
}
