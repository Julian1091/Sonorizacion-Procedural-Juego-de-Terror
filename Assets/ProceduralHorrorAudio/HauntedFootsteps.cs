using UnityEngine;

// Add to the moving Player root. Uses 2D playback so walking is always audible.
public class HauntedFootsteps : MonoBehaviour
{
    [Header("Pasos (v0.2: mas presentes)")]
    [Range(.25f, 1.2f)] public float metersPerStep = .52f;
    [Range(0f, 1f)] public float volume = .82f;
    [Min(0f)] public float minimumMovementSpeed = .11f;
    public bool tileSurface = false;
    public bool testStepOnStart = false;

    private AudioSource source;
    private Vector3 previousPosition;
    private float distanceSinceStep;
    private bool firstFrame = true;

    private void Awake()
    {
        GameObject speaker = new GameObject("Procedural footsteps - 2D (audible)");
        speaker.transform.SetParent(transform, false);
        source = speaker.AddComponent<AudioSource>();
        source.playOnAwake = false;
        source.loop = false;
        source.spatialBlend = 0f; // Do NOT attenuate footsteps by camera distance.
        source.dopplerLevel = 0f;
        source.volume = Mathf.Clamp01(volume);
    }

    private void Start()
    {
        previousPosition = transform.position;
        if (testStepOnStart) PlayStep();
    }

    private void Update()
    {
        if (firstFrame)
        {
            previousPosition = transform.position;
            firstFrame = false;
            return;
        }
        Vector3 position = transform.position;
        Vector3 delta = position - previousPosition;
        previousPosition = position;
        delta.y = 0f;
        float meters = delta.magnitude;
        float speed = meters / Mathf.Max(.0001f, Time.deltaTime);
        if (meters > 3f) // teleport/scene load
        {
            distanceSinceStep = 0f;
            return;
        }
        if (speed < minimumMovementSpeed)
        {
            distanceSinceStep = 0f;
            return;
        }
        distanceSinceStep += meters;
        if (distanceSinceStep >= metersPerStep)
        {
            distanceSinceStep = Mathf.Min(distanceSinceStep - metersPerStep, metersPerStep);
            PlayStep();
        }
    }

    private void PlayStep()
    {
        if (source == null) return;
        source.volume = Mathf.Clamp01(volume);
        source.pitch = Random.Range(.92f, 1.06f);
        source.PlayOneShot(HauntedProceduralSynth.Get(
            tileSurface ? HauntedCue.StepTile : HauntedCue.StepWood));
    }

    public void SetTileSurface(bool useTile)
    {
        tileSurface = useTile;
    }

    [ContextMenu("PROBAR: paso inmediato (Play Mode)")]
    private void TestFootstep()
    {
        if (Application.isPlaying) PlayStep();
    }
}
