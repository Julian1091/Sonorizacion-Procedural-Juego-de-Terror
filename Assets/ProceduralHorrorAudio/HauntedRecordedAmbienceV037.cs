using UnityEngine;
using StealthGame;

/// <summary>
/// Sonidos grabados sin modificar el director musical o los ambientes existentes.
/// Se instala SOLO en el jugador, y los sonidos se reproducen de forma ocasional.
/// </summary>
[DisallowMultipleComponent]
public sealed class HauntedRecordedAmbienceV037 : MonoBehaviour
{
    [Header("Grabaciones del usuario")]
    public AudioClip thunderClip;
    public AudioClip knockingClip;

    [Header("Trueno ambiental (no continuo)")]
    public bool enableThunder = true;
    [Range(0f, 1f)] public float thunderVolume = .55f;
    [Min(5f)] public float firstThunderMin = 18f;
    [Min(5f)] public float firstThunderMax = 35f;
    [Min(15f)] public float thunderIntervalMin = 70f;
    [Min(15f)] public float thunderIntervalMax = 125f;

    [Header("Golpes cercanos: izquierda / derecha")]
    public bool enableRandomKnocks = true;
    [Range(0f, 1f)] public float knockVolume = .87f;
    [Min(5f)] public float firstKnockMin = 22f;
    [Min(5f)] public float firstKnockMax = 45f;
    [Min(12f)] public float knockIntervalMin = 45f;
    [Min(12f)] public float knockIntervalMax = 85f;
    [Range(0f, 1f)] public float panAmount = .92f;

    AudioSource thunderSource;
    AudioSource knockSource;
    GameEnding ending;
    float nextThunder;
    float nextKnock;

    void Start()
    {
        ending = FindFirstObjectByType<GameEnding>();
        thunderSource = MakeSource("HHA v037 - thunder (ambiente 2D)", thunderClip, 54);
        knockSource = MakeSource("HHA v037 - knocking (izq o der)", knockingClip, 36);
        nextThunder = Time.time + Random.Range(firstThunderMin, Mathf.Max(firstThunderMin + 1f, firstThunderMax));
        nextKnock = Time.time + Random.Range(firstKnockMin, Mathf.Max(firstKnockMin + 1f, firstKnockMax));
    }

    AudioSource MakeSource(string childName, AudioClip clip, int priority)
    {
        GameObject go = new GameObject(childName);
        go.transform.SetParent(transform, false);
        AudioSource src = go.AddComponent<AudioSource>();
        src.clip = clip;
        src.loop = false;
        src.playOnAwake = false;
        src.spatialBlend = 0f; // Trueno envolvente; golpes paneados con stereoPan.
        src.dopplerLevel = 0f;
        src.priority = priority;
        return src;
    }

    bool GameIsEnding()
    {
        return ending != null &&
               ((ending.caughtAudio != null && ending.caughtAudio.isPlaying) ||
                (ending.exitAudio != null && ending.exitAudio.isPlaying));
    }

    void Update()
    {
        if (GameIsEnding()) return;
        if (enableThunder && thunderClip != null && Time.time >= nextThunder)
        {
            PlayThunder();
            nextThunder = Time.time + Random.Range(thunderIntervalMin, Mathf.Max(thunderIntervalMin + 1f, thunderIntervalMax));
        }
        if (enableRandomKnocks && knockingClip != null && Time.time >= nextKnock)
        {
            PlayKnock(Random.value < .5f ? -1 : 1);
            nextKnock = Time.time + Random.Range(knockIntervalMin, Mathf.Max(knockIntervalMin + 1f, knockIntervalMax));
        }
    }

    void PlayThunder()
    {
        if (thunderSource == null || thunderClip == null) return;
        thunderSource.Stop();
        thunderSource.clip = thunderClip;
        thunderSource.volume = thunderVolume * Random.Range(.84f, 1f);
        thunderSource.pitch = Random.Range(.97f, 1.02f);
        thunderSource.panStereo = 0f;
        thunderSource.Play();
    }

    void PlayKnock(int side)
    {
        if (knockSource == null || knockingClip == null) return;
        knockSource.Stop();
        knockSource.clip = knockingClip;
        knockSource.volume = knockVolume * Random.Range(.86f, 1f);
        knockSource.panStereo = Mathf.Sign(side) * panAmount;
        knockSource.pitch = Random.Range(.96f, 1.04f);
        knockSource.Play();
    }

    [ContextMenu("PROBAR: trueno (Play Mode)")]
    void PreviewThunder() { if (Application.isPlaying) PlayThunder(); }

    [ContextMenu("PROBAR: golpe IZQUIERDA (Play Mode)")]
    void PreviewLeft() { if (Application.isPlaying) PlayKnock(-1); }

    [ContextMenu("PROBAR: golpe DERECHA (Play Mode)")]
    void PreviewRight() { if (Application.isPlaying) PlayKnock(1); }
}
