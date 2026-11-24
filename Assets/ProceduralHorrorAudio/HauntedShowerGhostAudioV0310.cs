using UnityEngine;

/// <summary>
/// Variacion EXCLUSIVA del Ghost Shower estatico.
/// Reutiliza las grabaciones GhostlyTone/GhostlyWail de v0.3.1 y crea
/// una resonancia grave procedural que aumenta con la cercania.
/// No modifica HauntedAudioDirector, los Ghost normales ni la IA.
/// </summary>
[DisallowMultipleComponent]
public sealed class HauntedShowerGhostAudioV0310 : MonoBehaviour
{
    [Header("Jugador (se detecta automaticamente)")]
    public Transform player;

    [Header("Proximidad del Ghost Shower")]
    [Range(4f, 25f)] public float hearingRadius = 14f;
    [Range(1f, 12f)] public float intenseRadius = 5.5f;
    [Range(0f, 1f)] public float voiceVolume = 0.92f;
    [Range(0f, 1f)] public float resonanceVolume = 0.48f;
    [Range(0.1f, 5f)] public float fadeSpeed = 1.8f;

    [Header("Ritmo de las apariciones")]
    [Min(3f)] public float minInterval = 8f;
    [Min(4f)] public float maxInterval = 14f;
    [Tooltip("Al entrar al radio cercano reproduce un lamento fuerte una vez.")]
    public bool wailOnCloseEntry = true;
    [Tooltip("Usa el ducking que ya existe en tu HauntedAudioDirector.")]
    public bool useExistingDucking = true;

    AudioSource voice;
    AudioSource resonance;
    AudioLowPassFilter voiceFilter;
    HauntedAudioDirector director;
    AudioClip ghostTone;
    AudioClip ghostWail;
    float nextVoiceTime;
    bool wasNear;
    bool wasAudible;
    bool playingWail;
    float wailStart;
    float searchAgain;
    static AudioClip resonanceClip;

    void Start()
    {
        director = FindFirstObjectByType<HauntedAudioDirector>();
        ResolvePlayer();
        // Los dos audios son exactamente los que usan los Ghost regulares.
        ghostTone = Resources.Load<AudioClip>("HauntedGhost/GhostlyTone");
        ghostWail = Resources.Load<AudioClip>("HauntedGhost/GhostlyWail");
        if (ghostTone == null || ghostWail == null)
            Debug.LogWarning("Ghost Shower v0.3.10: faltan GhostlyTone/GhostlyWail en Resources/HauntedGhost. Se escuchara solo la resonancia.", this);

        GameObject voiceObject = new GameObject("Ghost Shower - voz grave y reverberante (3D)");
        voiceObject.transform.SetParent(transform, false);
        voiceObject.transform.localPosition = Vector3.up * 0.4f;
        voice = voiceObject.AddComponent<AudioSource>();
        Setup3D(voice, 0.76f);
        voice.loop = false;
        voice.volume = 0f;
        voiceFilter = voiceObject.AddComponent<AudioLowPassFilter>();
        voiceFilter.cutoffFrequency = 3100f;
        AudioReverbFilter reverb = voiceObject.AddComponent<AudioReverbFilter>();
        reverb.reverbPreset = AudioReverbPreset.Cave;

        GameObject resonanceObject = new GameObject("Ghost Shower - resonancia espectral (3D)");
        resonanceObject.transform.SetParent(transform, false);
        resonanceObject.transform.localPosition = Vector3.up * 0.4f;
        resonance = resonanceObject.AddComponent<AudioSource>();
        Setup3D(resonance, 0.72f);
        resonance.loop = true;
        resonance.volume = 0f;
        if (resonanceClip == null) resonanceClip = BuildResonance();
        resonance.clip = resonanceClip;
        AudioLowPassFilter resonantFilter = resonanceObject.AddComponent<AudioLowPassFilter>();
        resonantFilter.cutoffFrequency = 1700f;
        nextVoiceTime = Time.time + 0.65f;
    }

    void Setup3D(AudioSource source, float spatialBlend)
    {
        source.playOnAwake = false;
        source.spatialBlend = spatialBlend;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 5.5f;
        source.maxDistance = Mathf.Max(hearingRadius + 7f, 18f);
        source.dopplerLevel = 0f;
        source.priority = 65; // Prioridad mayor que muchos ambientes decorativos.
    }

    void ResolvePlayer()
    {
        if (player != null) return;
        if (director == null) director = FindFirstObjectByType<HauntedAudioDirector>();
        if (director != null) player = director.player;
        if (player == null)
        {
            GameObject p = GameObject.Find("Player");
            if (p != null) player = p.transform;
        }
    }

    void Update()
    {
        if (voice == null || resonance == null) return;
        if (player == null)
        {
            if (Time.time >= searchAgain) { searchAgain = Time.time + 2f; ResolvePlayer(); }
            return;
        }

        float radius = Mathf.Max(hearingRadius, intenseRadius + 1f);
        float distance = Vector3.Distance(player.position, transform.position);
        float proximity = Mathf.Clamp01((radius - distance) / radius);
        // Diferencia audible entre 14m, 7m y 2m, sin un salto brusco.
        float intensity = Mathf.Pow(proximity, 0.78f);
        bool audible = distance < radius;
        bool near = distance <= intenseRadius;

        float targetResonance = audible ? resonanceVolume * intensity : 0f;
        resonance.volume = Mathf.MoveTowards(resonance.volume, targetResonance,
                                               fadeSpeed * Time.deltaTime);
        if (audible && !resonance.isPlaying) resonance.Play();
        if (!audible && resonance.isPlaying && resonance.volume < .002f) resonance.Stop();

        if (useExistingDucking && director != null && audible)
        {
            // Se conecta a la funcion ya existente; NO cambia su configuracion.
            float threat = Mathf.Clamp01((radius - distance) /
                                         Mathf.Max(1f, radius - intenseRadius));
            director.ReportThreat(threat * 0.72f);
        }

        if (audible && !wasAudible) nextVoiceTime = Time.time + 0.6f;
        if (near && !wasNear && wailOnCloseEntry && ghostWail != null)
        {
            PlayVoice(true, intensity);
            nextVoiceTime = Time.time + Random.Range(10f, 13f);
        }
        else if (audible && Time.time >= nextVoiceTime && !voice.isPlaying)
        {
            PlayVoice(near, intensity);
            float min = Mathf.Max(3f, minInterval);
            float max = Mathf.Max(min + 1f, maxInterval);
            nextVoiceTime = Time.time + Random.Range(min, max) * (near ? .85f : 1f);
        }

        if (voice.isPlaying)
        {
            float targetVoice = audible ? voiceVolume * Mathf.Lerp(.25f, 1f, intensity) : 0f;
            voice.volume = Mathf.MoveTowards(voice.volume, targetVoice, fadeSpeed * 2.3f * Time.deltaTime);
            // El lamento cae de tono lentamente: identidad distinta al Ghost normal.
            if (playingWail)
            {
                float sweep = Mathf.Clamp01((Time.time - wailStart) / 4.5f);
                voice.pitch = Mathf.Lerp(.77f, .61f, sweep);
            }
        }
        else playingWail = false;
        wasNear = near;
        wasAudible = audible;
    }

    void PlayVoice(bool intense, float intensity)
    {
        AudioClip clip = intense ? ghostWail : ghostTone;
        if (clip == null) clip = ghostTone != null ? ghostTone : ghostWail;
        if (clip == null || voice == null) return;
        voice.Stop();
        playingWail = clip == ghostWail;
        wailStart = Time.time;
        voice.clip = clip;
        voice.pitch = playingWail ? .77f : Random.Range(.59f, .66f);
        voiceFilter.cutoffFrequency = playingWail ? 3600f : 2800f;
        voice.volume = voiceVolume * Mathf.Lerp(.25f, .80f, intensity);
        voice.Play();
    }

    // Ocho segundos de modulaciones armonicas SIN ruido blanco y sin sonidos agudos cartoon.
    static AudioClip BuildResonance()
    {
        const int rate = 22050;
        const int seconds = 8;
        int samples = rate * seconds;
        float[] data = new float[samples];
        const float tau = 6.28318530718f;
        for (int i = 0; i < samples; i++)
        {
            float t = i / (float)rate;
            float pulse = .71f + .18f * Mathf.Sin(tau * .25f * t);
            float detune = .24f * Mathf.Sin(tau * .125f * t);
            float low = .22f * Mathf.Sin(tau * 63f * t)
                      + .17f * Mathf.Sin(tau * 94f * t + detune)
                      + .085f * Mathf.Sin(tau * 126f * t);
            float glass = .10f * Mathf.Sin(tau * 344f * t + .13f * Mathf.Sin(tau * .25f * t))
                        + .06f * Mathf.Sin(tau * 519f * t);
            data[i] = Mathf.Clamp((low + glass) * pulse * 1.4f, -.75f, .75f);
        }
        AudioClip result = AudioClip.Create("Ghost Shower - resonancia original", samples, 1, rate, false);
        result.SetData(data, 0);
        return result;
    }

    void OnDisable()
    {
        if (voice != null) voice.Stop();
        if (resonance != null) resonance.Stop();
    }

    [ContextMenu("PROBAR: voz EXCLUSIVA del Ghost Shower (Play Mode)")]
    void TestVoice()
    {
        if (Application.isPlaying) PlayVoice(true, 1f);
    }

    [ContextMenu("PROBAR: resonancia del Ghost Shower (Play Mode)")]
    void TestResonance()
    {
        if (Application.isPlaying && resonance != null && resonance.clip != null)
        {
            resonance.volume = resonanceVolume;
            resonance.Play();
        }
    }
}
