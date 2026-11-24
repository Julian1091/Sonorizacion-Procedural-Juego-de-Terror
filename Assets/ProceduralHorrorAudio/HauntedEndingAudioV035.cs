using System.Collections.Generic;
using UnityEngine;
using StealthGame;

/// <summary>
/// Audio de victoria y derrota, compatible con el GameEnding del proyecto.
/// NO modifica HauntedAudioDirector, HauntedMonsterAudio ni GameEnding.cs.
/// Se instala en el mismo GameObject que GameEnding.
/// </summary>
[DisallowMultipleComponent]
[RequireComponent(typeof(GameEnding))]
public sealed class HauntedEndingAudioV035 : MonoBehaviour
{
    [Header("Finales (generados proceduralmente, archivos WAV)")]
    public AudioClip winClip;
    public AudioClip gameOverClip;

    [Header("Volumen de finales (0 = silencio, 1 = maximo)")]
    [Range(0f, 1f)] public float winVolume = 0.82f;
    [Range(0f, 1f)] public float gameOverVolume = 0.88f;

    [Header("Mezcla y pantalla final")]
    public bool reduceHouseAudioDuringEnding = true;
    [Range(0.1f, 3f)] public float houseFadeSeconds = 0.8f;
    [Range(0f, 1f)] public float houseEndLevel = 0.04f;
    public bool letFinalAudioFinish = true;
    [Min(0f)] public float endingTailSeconds = 0.35f;

    private GameEnding ending;
    private AudioSource winSource;
    private AudioSource gameOverSource;
    private HauntedAudioDirector director;
    private readonly List<AudioSource> houseSources = new List<AudioSource>();
    private readonly List<float> originalHouseVolumes = new List<float>();
    private bool endingTriggered;
    private bool previewing;
    private float endStartedAt;

    private void Awake()
    {
        ending = GetComponent<GameEnding>();
        if (winClip == null) winClip = Resources.Load<AudioClip>("HauntedFinales/HauntedWin");
        if (gameOverClip == null) gameOverClip = Resources.Load<AudioClip>("HauntedFinales/HauntedGameOver");

        if (winClip == null || gameOverClip == null)
        {
            Debug.LogError("Haunted Finales v0.3.5: faltan los WAV en Assets/Resources/HauntedFinales. Revisa la instalacion.", this);
            enabled = false;
            return;
        }

        // Fuentes nuevas bajo GameEnding, que permanece ACTIVO durante la partida.
        // Las fuentes originales de la escena estan bajo el objeto Audio desactivado.
        winSource = NewSource("HHA - Victoria (2D)", winClip, winVolume);
        gameOverSource = NewSource("HHA - Descubierto (2D)", gameOverClip, gameOverVolume);

        // Se usa el flujo NATIVO del juego: CaughtPlayer -> caughtAudio.Play,
        // y la salida -> exitAudio.Play. Sin inspeccionar campos privados.
        ending.exitAudio = winSource;
        ending.caughtAudio = gameOverSource;

        if (letFinalAudioFinish)
        {
            float minimumDisplayTime = Mathf.Max(winClip.length, gameOverClip.length)
                                       + endingTailSeconds - ending.fadeDuration;
            ending.displayImageDuration = Mathf.Max(ending.displayImageDuration,
                                                   Mathf.Max(0f, minimumDisplayTime));
        }

        director = FindFirstObjectByType<HauntedAudioDirector>();
    }

    private AudioSource NewSource(string objectName, AudioClip clip, float volume)
    {
        GameObject child = new GameObject(objectName);
        child.transform.SetParent(transform, false);
        AudioSource source = child.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f; // importante: no se atenue por distancia a la salida
        source.dopplerLevel = 0f;
        source.volume = volume;
        source.clip = clip;
        source.priority = 16; // prioriza los finales en caso de muchas fuentes activas
        return source;
    }

    private void LateUpdate()
    {
        if (winSource == null || gameOverSource == null) return;

        // El menu de pruebas no altera la mezcla durante toda la partida.
        if (previewing)
        {
            if (!winSource.isPlaying && !gameOverSource.isPlaying) previewing = false;
            return;
        }

        if (!endingTriggered && (winSource.isPlaying || gameOverSource.isPlaying))
        {
            endingTriggered = true;
            endStartedAt = Time.unscaledTime;
            CaptureHouseAudio();
        }

        if (!endingTriggered || !reduceHouseAudioDuringEnding) return;

        float progress = Mathf.Clamp01((Time.unscaledTime - endStartedAt) /
                                       Mathf.Max(0.1f, houseFadeSeconds));
        float multiplier = Mathf.Lerp(1f, houseEndLevel, progress);
        for (int i = 0; i < houseSources.Count; ++i)
        {
            AudioSource source = houseSources[i];
            if (source == null) continue;
            // El director v0.3.4 sigue ejecutando su ducking en Update.
            // Este tope en LateUpdate solo tiene efecto durante el final.
            source.volume = Mathf.Min(source.volume, originalHouseVolumes[i] * multiplier);
        }
    }

    private void CaptureHouseAudio()
    {
        if (director == null) director = FindFirstObjectByType<HauntedAudioDirector>();
        if (director == null) return;
        houseSources.Clear();
        originalHouseVolumes.Clear();
        // Solo las fuentes hijas del Director. No se tocan AudioSource de escenas ni enemigos.
        AudioSource[] sources = director.GetComponentsInChildren<AudioSource>(true);
        foreach (AudioSource source in sources)
        {
            if (source == null) continue;
            houseSources.Add(source);
            originalHouseVolumes.Add(source.volume);
        }
    }

    [ContextMenu("PROBAR: Victoria (solo sonido, en Play Mode)")]
    private void PreviewWin()
    {
        if (!Application.isPlaying || winSource == null) return;
        previewing = true;
        gameOverSource.Stop();
        winSource.volume = winVolume;
        winSource.Play();
    }

    [ContextMenu("PROBAR: Descubierto (solo sonido, en Play Mode)")]
    private void PreviewCaught()
    {
        if (!Application.isPlaying || gameOverSource == null) return;
        previewing = true;
        winSource.Stop();
        gameOverSource.volume = gameOverVolume;
        gameOverSource.Play();
    }
}
