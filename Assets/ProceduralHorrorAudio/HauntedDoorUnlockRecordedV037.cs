using UnityEngine;
using StealthGame;

/// <summary>
/// Se dispara en la MISMA colision que Door.cs, sin cambiar Door.cs ni su logica.
/// El sonido vive en un objeto temporal para no cortarse cuando Destroy(door).
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(Door))]
public sealed class HauntedDoorUnlockRecordedV037 : MonoBehaviour
{
    public AudioClip openingDoorClip;
    [Range(0f, 1f)] public float volume = .84f;
    bool fired;

    void OnCollisionEnter(Collision collision)
    {
        if (fired || openingDoorClip == null) return;
        PlayerMovement player = collision.gameObject.GetComponent<PlayerMovement>();
        Door door = GetComponent<Door>();
        if (player == null || door == null || !player.OwnKey(door.KeyName)) return;
        fired = true;
        PlayDetached();
    }

    void PlayDetached()
    {
        GameObject sound = new GameObject("HHA v037 - abrir puerta (temporal)");
        sound.transform.position = transform.position;
        AudioSource src = sound.AddComponent<AudioSource>();
        src.playOnAwake = false;
        src.clip = openingDoorClip;
        src.spatialBlend = .55f;
        src.rolloffMode = AudioRolloffMode.Linear;
        src.minDistance = 3.5f;
        src.maxDistance = 20f;
        src.dopplerLevel = 0f;
        src.priority = 65;
        src.volume = volume;
        src.Play();
        Destroy(sound, openingDoorClip.length + .5f);
    }

    [ContextMenu("PROBAR: abrir puerta (Play Mode)")]
    void Preview() { if (Application.isPlaying && openingDoorClip != null) PlayDetached(); }
}
