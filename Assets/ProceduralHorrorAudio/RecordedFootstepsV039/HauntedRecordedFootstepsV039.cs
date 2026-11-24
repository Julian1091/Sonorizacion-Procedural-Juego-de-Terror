using UnityEngine;

/// <summary>
/// Reproduce pisadas reales segun el desplazamiento horizontal del Player.
/// Sin tocar la musica, habitaciones, monstruos, finales o audio ducking.
/// </summary>
[DisallowMultipleComponent]
public class HauntedRecordedFootstepsV039 : MonoBehaviour
{
    [Header("Grabacion de pasos (trozos del MP3 que compartiste)")]
    [Tooltip("El instalador carga automaticamente los clips Paso_Grabado_01..10")]
    public AudioClip[] steps;

    [Header("Mezcla de pasos")]
    [Range(0f, 1f)] public float volume = 0.80f;
    [Range(0.22f, 1.2f)] public float metersPerStep = 0.43f;
    [Range(0.02f, 1f)] public float minimumMovementSpeed = 0.10f;
    [Range(0.12f, 0.7f)] public float minimumStepInterval = 0.24f;
    [Range(0f, 0.12f)] public float pitchVariation = 0.035f;

    [Header("Evitar pasos duplicados (solo durante Play Mode)")]
    public bool muteOriginalPlayerSteps = true;
    public bool suspendOldProceduralFootsteps = true;

    private AudioSource stepSource;
    private AudioSource originalPlayerSource;
    private float originalPlayerVolume;
    private bool originalPlayerMuted;
    private HauntedFootsteps originalProcedural;
    private bool oldProceduralWasEnabled;
    private Vector3 lastPosition;
    private float accumulatedDistance;
    private float lastStepTime = -999f;
    private int lastIndex = -1;
    private bool started;

    private void Awake()
    {
        if (muteOriginalPlayerSteps)
        {
            // En el proyecto de Haunted House, PlayerMovement usa el AudioSource
            // del Player para sus pasos originales. NO desactivar el componente:
            // PlayerMovement llama a Play() y Stop() sobre él.
            originalPlayerSource = GetComponent<AudioSource>();
            if (originalPlayerSource != null)
            {
                originalPlayerVolume = originalPlayerSource.volume;
                originalPlayerSource.volume = 0f;
                originalPlayerMuted = true;
            }
        }

        if (suspendOldProceduralFootsteps)
        {
            originalProcedural = GetComponent<HauntedFootsteps>();
            if (originalProcedural != null)
            {
                oldProceduralWasEnabled = originalProcedural.enabled;
                originalProcedural.enabled = false;
            }
        }

        GameObject speaker = new GameObject("Pasos grabados v039 - 2D (jugador)");
        speaker.transform.SetParent(transform, false);
        stepSource = speaker.AddComponent<AudioSource>();
        stepSource.playOnAwake = false;
        stepSource.loop = false;
        stepSource.spatialBlend = 0f; // Sin atenuacion por distancia a la camara
        stepSource.dopplerLevel = 0f;
        stepSource.volume = Mathf.Clamp01(volume);
        lastPosition = transform.position;
    }

    private void Start()
    {
        started = true;
        lastPosition = transform.position;
        if (steps == null || steps.Length == 0)
            Debug.LogWarning("Pasos v0.3.9: faltan clips. Ejecuta el instalador de pasos desde Tools > Haunted House.", this);
    }

    private void Update()
    {
        if (!started || stepSource == null) return;
        Vector3 p = transform.position;
        Vector3 delta = p - lastPosition;
        lastPosition = p;
        delta.y = 0f; // No disparar pasos al caer o cambiar de altura
        float moved = delta.magnitude;
        float speed = moved / Mathf.Max(Time.deltaTime, 0.0001f);

        // No contar teletransportes, reposiciones ni inmovilidad.
        if (moved > 2.5f || speed < minimumMovementSpeed)
        {
            accumulatedDistance = 0f;
            return;
        }
        accumulatedDistance += moved;
        if (accumulatedDistance < metersPerStep || Time.time - lastStepTime < minimumStepInterval)
            return;

        accumulatedDistance = Mathf.Max(0f, accumulatedDistance - metersPerStep);
        PlayStep();
    }

    public void PlayStep()
    {
        if (stepSource == null || steps == null || steps.Length == 0) return;
        int idx = Random.Range(0, steps.Length);
        if (steps.Length > 1 && idx == lastIndex)
            idx = (idx + Random.Range(1, steps.Length)) % steps.Length;
        lastIndex = idx;
        AudioClip clip = steps[idx];
        if (clip == null) return;
        stepSource.volume = Mathf.Clamp01(volume);
        stepSource.pitch = Random.Range(1f - pitchVariation, 1f + pitchVariation);
        stepSource.PlayOneShot(clip, Random.Range(0.91f, 1f));
        lastStepTime = Time.time;
    }

    [ContextMenu("PROBAR: una pisada grabada (Play Mode)")]
    private void TestStep()
    {
        if (Application.isPlaying) PlayStep();
    }

    private void OnDisable()
    {
        // Restauracion en memoria; los scripts y configuraciones originales
        // no se guardan alterados en el proyecto.
        if (originalPlayerMuted && originalPlayerSource != null)
        {
            originalPlayerSource.volume = originalPlayerVolume;
            originalPlayerMuted = false;
        }
        if (originalProcedural != null && oldProceduralWasEnabled)
        {
            originalProcedural.enabled = true;
            oldProceduralWasEnabled = false;
        }
        if (stepSource != null) stepSource.Stop();
    }
}
