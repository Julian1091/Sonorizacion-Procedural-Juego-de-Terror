using UnityEngine;

// No Rigidbody necessary. The player's position is checked against the local BoxCollider.
[RequireComponent(typeof(BoxCollider))]
public class HauntedRoomZone : MonoBehaviour
{
    public HauntedAudioDirector director;
    public HauntedRoomType roomType = HauntedRoomType.Corridor;
    [Tooltip("Priority when volumes overlap. The last entered wins if priorities are equal.")]
    public int priority = 0;

    private BoxCollider zone;
    private bool wasInside;

    public Vector3 WorldCenter
    {
        get
        {
            BoxCollider b = zone != null ? zone : GetComponent<BoxCollider>();
            return b != null ? transform.TransformPoint(b.center) : transform.position;
        }
    }

    private void Reset()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        box.isTrigger = true;
        box.size = new Vector3(5f, 3f, 5f);
    }

    private void Awake()
    {
        zone = GetComponent<BoxCollider>();
        if (director == null) director = FindFirstObjectByType<HauntedAudioDirector>();
    }

    private void Update()
    {
        if (director == null || director.player == null || zone == null || !zone.enabled) return;
        Vector3 localPosition = transform.InverseTransformPoint(director.player.position);
        Vector3 relative = localPosition - zone.center;
        Vector3 half = zone.size * .5f;
        bool inside = Mathf.Abs(relative.x) <= half.x &&
                      Mathf.Abs(relative.y) <= half.y &&
                      Mathf.Abs(relative.z) <= half.z;
        if (inside != wasInside)
        {
            wasInside = inside;
            director.SetZoneInside(this, inside);
        }
    }

    private void OnDrawGizmosSelected()
    {
        BoxCollider box = GetComponent<BoxCollider>();
        if (box == null) return;
        Gizmos.color = new Color(.65f, .33f, .84f, .65f);
        Gizmos.matrix = transform.localToWorldMatrix;
        Gizmos.DrawWireCube(box.center, box.size);
    }

    private void OnDisable()
    {
        if (director != null && wasInside) director.SetZoneInside(this, false);
        wasInside = false;
    }
}
