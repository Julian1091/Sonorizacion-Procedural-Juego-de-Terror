using UnityEngine;

/// <summary>
/// Procedurally produces a short metallic haunted-key pickup sound.
/// No prefab, AudioSource, music director, or WAV asset setup is required.
/// Called by the original StealthGame.Key immediately after AddKey().
/// </summary>
public static class HauntedKeyPickupAudio
{
    static AudioClip pickupClip;
    const int SampleRate = 24000;

    public static void PlayAt(Vector3 worldPosition)
    {
        if (pickupClip == null) pickupClip = BuildClip();
        if (pickupClip == null) return;

        // Independent 2D sound: audible even when the key GameObject is destroyed.
        GameObject speaker = new GameObject("SFX - Llave recogida");
        speaker.transform.position = worldPosition;
        AudioSource audio = speaker.AddComponent<AudioSource>();
        audio.playOnAwake = false;
        audio.spatialBlend = 0f;
        audio.dopplerLevel = 0f;
        audio.volume = .79f;
        audio.clip = pickupClip;
        audio.Play();
        Object.Destroy(speaker, pickupClip.length + .2f);
    }

    static AudioClip BuildClip()
    {
        float seconds = 1.55f;
        int count = Mathf.CeilToInt(SampleRate * seconds);
        float[] pcm = new float[count];
        float tau = 2f * Mathf.PI;

        for (int i = 0; i < count; i++)
        {
            float t = i / (float)SampleRate;
            // The physical 'key clicks into place' attack.
            float latch = Mathf.Exp(-t * 34f) *
                (.31f * Mathf.Sin(tau * 710f * t) +
                 .20f * Mathf.Sin(tau * 1577f * t) +
                 .10f * Mathf.Sin(tau * 2390f * t));

            // Two slightly dissonant, metallic, haunted chimes.
            float chime1 = 0f;
            if (t >= .10f)
            {
                float d = t - .10f;
                float envelope = (1f - Mathf.Exp(-d * 95f)) * Mathf.Exp(-d * 4.1f);
                chime1 = envelope * (.31f * Mathf.Sin(tau * 587.33f * d) +
                        .15f * Mathf.Sin(tau * 587.33f * 2.71f * d));
            }
            float chime2 = 0f;
            if (t >= .26f)
            {
                float d = t - .26f;
                float envelope = (1f - Mathf.Exp(-d * 75f)) * Mathf.Exp(-d * 3.4f);
                chime2 = envelope * (.23f * Mathf.Sin(tau * 440f * d) +
                        .09f * Mathf.Sin(tau * 440f * 2.39f * d));
            }
            pcm[i] = Mathf.Clamp(latch + chime1 + chime2, -.88f, .88f);
        }
        AudioClip clip = AudioClip.Create("Haunted key pickup - procedural", count, 1,
                                           SampleRate, false);
        clip.SetData(pcm, 0);
        return clip;
    }
}
