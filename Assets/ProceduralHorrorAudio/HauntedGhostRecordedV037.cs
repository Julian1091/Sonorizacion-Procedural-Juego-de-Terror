using UnityEngine;

/// <summary>
/// Comparacion NO destructiva: superpone el archivo Ghost nuevo cuando el jugador
/// se aproxima. En enemigos Ghost puede silenciar temporalmente la voz vieja
/// MIENTRAS suena la muestra, sin desactivar IA, proximidad o ducking.
/// </summary>
[DisallowMultipleComponent]
public sealed class HauntedGhostRecordedV037 : MonoBehaviour
{
    public AudioClip ghostClip;
    public Transform player;
    [Range(3f, 25f)] public float triggerRadius = 12f;
    [Range(0f, 1f)] public float volume = .77f;
    [Min(2f)] public float cooldown = 20f;
    public bool muteOriginalVoiceWhilePlaying = true;

    AudioSource source;
    AudioSource oldVoice;
    bool originalMute;
    bool modifiedMute;
    bool armed = true;
    float nextAllowed;

    void Start()
    {
        if (player == null)
        {
            HauntedAudioDirector director = FindFirstObjectByType<HauntedAudioDirector>();
            if (director != null) player = director.player;
        }
        if (player == null)
        {
            GameObject p = GameObject.Find("Player");
            if (p != null) player = p.transform;
        }
        GameObject child = new GameObject("HHA v037 - ghost sample 3D");
        child.transform.SetParent(transform, false);
        source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = .62f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 5.0f;
        source.maxDistance = triggerRadius + 14f;
        source.dopplerLevel = 0f;
        source.priority = 42;
        source.volume = volume;
        source.clip = ghostClip;

        // Viejo audio vocal creado por HauntedMonsterAudio (no alteramos su codigo).
        if (GetComponent<HauntedMonsterAudio>() != null)
        {
            Transform voice = transform.Find("Enemigo - lamentos y alertas 3D");
            if (voice != null) oldVoice = voice.GetComponent<AudioSource>();
        }
        nextAllowed = Time.time + .3f;
    }

    void Update()
    {
        if (source == null || player == null || ghostClip == null) return;
        float distance = Vector3.Distance(transform.position, player.position);
        if (distance > triggerRadius + 2f) armed = true;
        if (distance <= triggerRadius && armed && Time.time >= nextAllowed)
            PlayGhost();
    }

    void LateUpdate()
    {
        // Orden de Start entre componentes no garantizado: el audio viejo
        // puede crear su AudioSource despues que esta clase.
        if (oldVoice == null && GetComponent<HauntedMonsterAudio>() != null)
        {
            Transform voice = transform.Find("Enemigo - lamentos y alertas 3D");
            if (voice != null) oldVoice = voice.GetComponent<AudioSource>();
        }
        if (oldVoice == null || !muteOriginalVoiceWhilePlaying || source == null)
        {
            RestoreOldVoice();
            return;
        }
        if (source.isPlaying && !modifiedMute)
        {
            originalMute = oldVoice.mute;
            oldVoice.mute = true;
            modifiedMute = true;
        }
        else if (!source.isPlaying) RestoreOldVoice();
    }

    void PlayGhost()
    {
        if (source == null || ghostClip == null) return;
        source.Stop();
        source.clip = ghostClip;
        source.volume = volume;
        source.pitch = Random.Range(.98f, 1.02f);
        source.Play();
        armed = false;
        nextAllowed = Time.time + Mathf.Max(cooldown, ghostClip.length + 1f);
    }

    void RestoreOldVoice()
    {
        if (modifiedMute && oldVoice != null) oldVoice.mute = originalMute;
        modifiedMute = false;
    }

    void OnDisable()
    {
        RestoreOldVoice();
        if (source != null) source.Stop();
    }

    [ContextMenu("PROBAR: NUEVA voz ghost (Play Mode)")]
    void Preview() { if (Application.isPlaying) PlayGhost(); }
}
