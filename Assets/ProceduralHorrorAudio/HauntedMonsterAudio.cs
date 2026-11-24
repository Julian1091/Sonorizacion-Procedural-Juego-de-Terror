using UnityEngine;

// Same enum and class names as the user's current project: existing components and .meta GUIDs are preserved.
public enum HauntedMonsterType { Ghost, Gargoyle }

/// <summary>
/// Local, proximity-driven monster audio. Does not change the audio director,
/// procedural music, room zones, or original monster AI.
/// </summary>
[DisallowMultipleComponent]
public class HauntedMonsterAudio : MonoBehaviour
{
    public Transform player;
    public HauntedMonsterType monsterType = HauntedMonsterType.Ghost;

    [Header("Proximidad (metros)")]
    [Range(4f, 30f)] public float hearingRadius = 18f;
    [Range(1f, 14f)] public float alertRadius = 6.5f;

    [Header("Intensidad de los enemigos")]
    [Range(0f, 1f)] public float volume = .98f;
    [Range(0f, 1f)] public float presenceVolume = .57f;
    [Min(2f)] public float minInterval = 2.7f;
    [Min(3f)] public float maxInterval = 6.8f;

    AudioSource vocalSource;
    AudioSource presenceSource;
    HauntedAudioDirector director;
    float nextSound;
    bool wasAudible;
    bool wasClose;

    static AudioClip ghostPresence;
    static AudioClip gargoylePresence;

    void Start()
    {
        director = FindFirstObjectByType<HauntedAudioDirector>();
        if (player == null && director != null) player = director.player;
        if (player == null)
        {
            GameObject g = GameObject.Find("Player");
            if (g != null) player = g.transform;
        }

        GameObject vocalObject = new GameObject("Enemigo - lamentos y alertas 3D");
        vocalObject.transform.SetParent(transform, false);
        vocalObject.transform.localPosition = Vector3.up * .75f;
        vocalSource = vocalObject.AddComponent<AudioSource>();
        vocalSource.playOnAwake = false;
        vocalSource.loop = false;
        vocalSource.spatialBlend = .55f; // 3D directional, but deliberately more present than v0.3.1
        vocalSource.rolloffMode = AudioRolloffMode.Linear;
        vocalSource.minDistance = 5.0f;
        vocalSource.maxDistance = Mathf.Max(hearingRadius + 10f, 24f);
        vocalSource.dopplerLevel = 0f;
        vocalSource.volume = 0f;
        AudioLowPassFilter vocalFilter = vocalObject.AddComponent<AudioLowPassFilter>();
        vocalFilter.cutoffFrequency = monsterType == HauntedMonsterType.Gargoyle ? 3400f : 6600f;
        AudioReverbFilter reverb = vocalObject.AddComponent<AudioReverbFilter>();
        reverb.reverbPreset = AudioReverbPreset.StoneCorridor;

        GameObject presenceObject = new GameObject("Enemigo - presencia grave por proximidad");
        presenceObject.transform.SetParent(transform, false);
        presenceObject.transform.localPosition = Vector3.up * .75f;
        presenceSource = presenceObject.AddComponent<AudioSource>();
        presenceSource.playOnAwake = false;
        presenceSource.loop = true;
        presenceSource.spatialBlend = .66f;
        presenceSource.rolloffMode = AudioRolloffMode.Linear;
        presenceSource.minDistance = 5.0f;
        presenceSource.maxDistance = Mathf.Max(hearingRadius + 10f, 24f);
        presenceSource.dopplerLevel = 0f;
        presenceSource.volume = 0f;
        presenceSource.clip = GetPresenceClip(monsterType);

        nextSound = Time.time + Random.Range(.2f, .7f);
    }

    void Update()
    {
        if (player == null || vocalSource == null || presenceSource == null) return;

        float far = Mathf.Max(hearingRadius, alertRadius + 2f);
        float distance = Vector3.Distance(player.position, transform.position);
        bool audible = distance < far;
        bool close = distance <= alertRadius;
        float proximity = Mathf.Clamp01((far - distance) / Mathf.Max(1f, far));
        float immediateThreat = Mathf.Clamp01((far - distance) /
                            Mathf.Max(1f, far - alertRadius));

        if (director != null && audible)
            director.ReportThreat(immediateThreat); // Existing danger music stays untouched.

        float presenceTarget = audible
            ? Mathf.Clamp01(presenceVolume * volume * Mathf.Pow(proximity, 1.22f) * 1.1f)
            : 0f;
        presenceSource.volume = Mathf.MoveTowards(presenceSource.volume,
            presenceTarget, Time.deltaTime * .55f);
        if (audible && !presenceSource.isPlaying) presenceSource.Play();
        else if (!audible && presenceSource.isPlaying && presenceSource.volume < .003f)
            presenceSource.Stop();

        // The vocal grows progressively louder, rather than relying on Unity 3D falloff alone.
        if (vocalSource.isPlaying)
        {
            float voiceTarget = audible ? Mathf.Lerp(.09f, 1f, Mathf.Sqrt(proximity)) * volume : 0f;
            vocalSource.volume = Mathf.MoveTowards(vocalSource.volume,
                voiceTarget, Time.deltaTime * 3.5f);
        }

        // Entering the audible radius gives an early warning instead of waiting 6-13 seconds.
        if (audible && !wasAudible)
            nextSound = Time.time + Random.Range(.15f, .5f);

        if (close && !wasClose)
        {
            Emit(true, proximity);
            if (director != null)
                director.RequestScare(vocalSource.transform.position,
                    monsterType == HauntedMonsterType.Ghost);
            nextSound = Time.time + Random.Range(3.2f, 4.4f);
        }
        else if (audible && Time.time >= nextSound && !vocalSource.isPlaying)
        {
            Emit(close, proximity);
            float fast = Mathf.Max(2.2f, minInterval);
            float slow = Mathf.Max(fast + .5f, maxInterval);
            float nextInterval = Mathf.Lerp(slow, fast, proximity) * Random.Range(.83f, 1.12f);
            nextSound = Time.time + Mathf.Max(2.1f, nextInterval);
        }
        wasAudible = audible;
        wasClose = close;
    }

    void Emit(bool alert, float proximity)
    {
        HauntedCue cue = monsterType == HauntedMonsterType.Gargoyle
            ? (alert ? HauntedCue.GargoyleAlert : HauntedCue.Gargoyle)
            : (alert ? HauntedCue.GhostAlert : HauntedCue.Ghost);

        // Uses the two GhostlyTone/GhostlyWail samples already supplied by the user.
        vocalSource.Stop();
        vocalSource.clip = HauntedProceduralSynth.Get(cue);
        vocalSource.pitch = monsterType == HauntedMonsterType.Gargoyle
            ? Random.Range(.96f, 1.03f) : Random.Range(.98f, 1.02f);
        vocalSource.volume = Mathf.Clamp01(volume * Mathf.Lerp(.22f, 1f, Mathf.Sqrt(proximity)));
        if (vocalSource.clip != null) vocalSource.Play();
    }

    static AudioClip GetPresenceClip(HauntedMonsterType type)
    {
        if (type == HauntedMonsterType.Ghost)
        {
            if (ghostPresence == null) ghostPresence = BuildPresence(false);
            return ghostPresence;
        }
        if (gargoylePresence == null) gargoylePresence = BuildPresence(true);
        return gargoylePresence;
    }

    // Original procedural low-frequency presence: no samples or white noise,
    // no squeaky voices. The integer-period oscillators loop without a click.
    static AudioClip BuildPresence(bool gargoyle)
    {
        const int rate = 22050;
        const int seconds = 8;
        int count = rate * seconds;
        float[] data = new float[count];
        float twoPi = 2f * Mathf.PI;
        for (int i = 0; i < count; i++)
        {
            float t = i / (float)rate;
            float breathing = .62f + .20f * Mathf.Sin(twoPi * .25f * t);
            float x;
            if (gargoyle)
            {
                // Slow distorted stone growl, kept lower than the attack clips.
                x = .30f * Mathf.Sin(twoPi * 48f * t + .15f * Mathf.Sin(twoPi * 2f * t))
                  + .18f * Mathf.Sin(twoPi * 62f * t)
                  + .11f * Mathf.Sin(twoPi * 96f * t)
                  + .06f * Mathf.Sin(twoPi * 144f * t);
                x = x / (1f + Mathf.Abs(x));
            }
            else
            {
                // Dark, airy harmonic drone, not a nasal cartoon voice.
                x = .24f * Mathf.Sin(twoPi * 72f * t)
                  + .16f * Mathf.Sin(twoPi * 91f * t + .21f * Mathf.Sin(twoPi * .5f * t))
                  + .10f * Mathf.Sin(twoPi * 144f * t)
                  + .065f * Mathf.Sin(twoPi * 182f * t);
            }
            data[i] = Mathf.Clamp(x * breathing * 1.6f, -.8f, .8f);
        }
        AudioClip clip = AudioClip.Create(gargoyle ? "Gargoyle - danger presence" :
                            "Ghost - spectral presence", count, 1, rate, false);
        clip.SetData(data, 0);
        return clip;
    }

    void OnDisable()
    {
        if (vocalSource != null) vocalSource.Stop();
        if (presenceSource != null) presenceSource.Stop();
    }

    [ContextMenu("PROBAR: monstruo fuerte (en Play Mode)")]
    void TestMonster()
    {
        if (Application.isPlaying && vocalSource != null) Emit(true, 1f);
    }
}
