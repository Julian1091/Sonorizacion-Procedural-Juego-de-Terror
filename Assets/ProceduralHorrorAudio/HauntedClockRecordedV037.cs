using UnityEngine;

/// <summary>
/// Reloj grabado que suena solamente en el radio del reloj real en la escena.
/// No requiere colliders ni edita la habitacion.
/// </summary>
[DisallowMultipleComponent]
public sealed class HauntedClockRecordedV037 : MonoBehaviour
{
    public AudioClip tickingClip;
    public Transform player;
    [Range(0f, 1f)] public float volume = .70f;
    [Range(3f, 24f)] public float hearingRadius = 12f;
    [Range(.2f, 4f)] public float fadeSpeed = 1.5f;
    AudioSource source;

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
        GameObject child = new GameObject("HHA v037 - reloj grabado 3D");
        child.transform.SetParent(transform, false);
        source = child.AddComponent<AudioSource>();
        source.clip = tickingClip;
        source.playOnAwake = false;
        source.loop = true;
        source.spatialBlend = 1f;
        source.dopplerLevel = 0f;
        source.rolloffMode = AudioRolloffMode.Linear;
        source.minDistance = 3.5f;
        source.maxDistance = hearingRadius;
        source.priority = 110;
        source.volume = 0f;
    }

    void Update()
    {
        if (source == null || player == null || tickingClip == null) return;
        float distance = Vector3.Distance(player.position, transform.position);
        bool close = distance < hearingRadius;
        float target = close ? volume : 0f;
        source.volume = Mathf.MoveTowards(source.volume, target, fadeSpeed * Time.deltaTime);
        if (close && !source.isPlaying) source.Play();
        if (!close && source.isPlaying && source.volume < .001f) source.Stop();
    }

    [ContextMenu("PROBAR: tic-tac en reloj (Play Mode)")]
    void Preview() { if (Application.isPlaying && source != null && source.clip != null) {source.volume = volume; source.Play();} }
}
