using System.Collections.Generic;
using UnityEngine;

// "Juice" = alles wat het spel lekker laat voelen: screenshake, punch-animaties en geluid.
// Geluiden worden in code gegenereerd (piepjes), zodat we nog geen audio-bestanden nodig hebben.
// Later kun je Play() laten verwijzen naar echte AudioClips.
public enum Sound { Tap, Good, Bad, Count, Go, Hit, Win, Join }

public class Juice : MonoBehaviour
{
    static Juice inst;
    static Juice I
    {
        get
        {
            if (inst == null)
            {
                inst = new GameObject("Juice").AddComponent<Juice>();
                DontDestroyOnLoad(inst.gameObject);
            }
            return inst;
        }
    }

    // ---------- Screenshake ----------
    float shakeTime, shakeStrength;
    Vector3 camBase;

    public static void Shake(float strength = 0.25f, float duration = 0.2f)
    {
        I.shakeStrength = Mathf.Max(I.shakeStrength, strength);
        I.shakeTime = Mathf.Max(I.shakeTime, duration);
    }

    void LateUpdate()
    {
        var cam = Camera.main;
        if (cam == null) return;
        if (shakeTime > 0)
        {
            shakeTime -= Time.deltaTime;
            cam.transform.position = camBase + (Vector3)(Random.insideUnitCircle * shakeStrength);
            if (shakeTime <= 0)
            {
                cam.transform.position = camBase;
                shakeStrength = 0;
            }
        }
        else camBase = cam.transform.position;
    }

    // ---------- Geluid ----------
    AudioSource[] sources;
    int nextSource;
    readonly Dictionary<Sound, AudioClip> clips = new Dictionary<Sound, AudioClip>();

    public static void Play(Sound sound, float pitch = 1f, float volume = 0.5f)
    {
        var j = I;
        if (j.sources == null)
        {
            // 8 AudioSources zodat geluiden over elkaar heen kunnen spelen
            j.sources = new AudioSource[8];
            for (int i = 0; i < j.sources.Length; i++) j.sources[i] = j.gameObject.AddComponent<AudioSource>();
        }
        if (!j.clips.TryGetValue(sound, out var clip)) j.clips[sound] = clip = MakeClip(sound);
        var src = j.sources[j.nextSource];
        j.nextSource = (j.nextSource + 1) % j.sources.Length;
        src.pitch = pitch;
        src.volume = volume;
        src.clip = clip;
        src.Play();
    }

    // Elk geluid = een paar tonen achter elkaar: (frequentie, duur, golfvorm)
    static AudioClip MakeClip(Sound s)
    {
        switch (s)
        {
            case Sound.Tap: return Synth(s, (900, 0.05f, 's'));
            case Sound.Good: return Synth(s, (660, 0.06f, 's'), (880, 0.06f, 's'), (1320, 0.12f, 's'));
            case Sound.Bad: return Synth(s, (160, 0.35f, 'w'));
            case Sound.Count: return Synth(s, (520, 0.15f, 's'));
            case Sound.Go: return Synth(s, (1040, 0.4f, 'q'));
            case Sound.Hit: return Synth(s, (0, 0.12f, 'n'));
            case Sound.Win: return Synth(s, (523, 0.1f, 'q'), (659, 0.1f, 'q'), (784, 0.1f, 'q'), (1046, 0.5f, 'q'));
            default: return Synth(s, (660, 0.07f, 's'), (990, 0.12f, 's')); // Join
        }
    }

    // golfvorm: 's' = sinus, 'q' = blok, 'w' = zaagtand, 'n' = ruis
    static AudioClip Synth(Sound name, params (float freq, float dur, char wave)[] notes)
    {
        const int rate = 44100;
        var samples = new List<float>();
        foreach (var n in notes)
        {
            int count = (int)(n.dur * rate);
            for (int i = 0; i < count; i++)
            {
                float t = (float)i / rate;
                float phase = t * n.freq % 1f;
                float v = n.wave switch
                {
                    'q' => phase < 0.5f ? 0.5f : -0.5f,
                    'w' => phase * 2f - 1f,
                    'n' => Random.value * 2f - 1f,
                    _ => Mathf.Sin(phase * Mathf.PI * 2f),
                };
                float envelope = Mathf.Min(1f, i / 200f) * Mathf.Exp(-4f * i / count); // snel aan, uitsterven
                samples.Add(v * envelope * 0.6f);
            }
        }
        var clip = AudioClip.Create(name.ToString(), samples.Count, 1, rate, false);
        clip.SetData(samples.ToArray(), 0);
        return clip;
    }
}
