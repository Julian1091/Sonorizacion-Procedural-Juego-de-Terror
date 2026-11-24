using UnityEngine;

public enum HauntedMonsterType { Ghost, Gargoyle }

// No AI edits required: ghosts moan and gargoyles grind as the player approaches.
public class HauntedMonsterAudio : MonoBehaviour
{
    public Transform player;
    public HauntedMonsterType monsterType=HauntedMonsterType.Ghost;
    [Header("Danger proximity (meters)")]
    [Range(3f,24f)] public float hearingRadius=14f;
    [Range(1f,12f)] public float alertRadius=5f;
    [Header("Harsh/low spectral voices")]
    [Range(0f,1f)] public float volume=.91f;
    [Min(2f)] public float minInterval=6f;
    [Min(3f)] public float maxInterval=12f;

    AudioSource source;
    HauntedAudioDirector director;
    float nextSound;
    bool wasClose;

    void Start()
    {
        director=FindFirstObjectByType<HauntedAudioDirector>();
        if (player==null && director!=null) player=director.player;
        if (player==null)
        {
            GameObject g=GameObject.Find("Player");
            if(g!=null) player=g.transform;
        }
        GameObject sp=new GameObject("Threatening monster sound - 3D");
        sp.transform.SetParent(transform,false);
        sp.transform.localPosition=Vector3.up*.7f;
        source=sp.AddComponent<AudioSource>();
        source.playOnAwake=false;
        source.spatialBlend=1f;
        source.rolloffMode=AudioRolloffMode.Linear;
        source.minDistance=4.2f;
        source.maxDistance=Mathf.Max(hearingRadius+4f,14f);
        source.dopplerLevel=0f;
        source.volume=volume;
        AudioLowPassFilter lp=sp.AddComponent<AudioLowPassFilter>();
        lp.cutoffFrequency=monsterType==HauntedMonsterType.Gargoyle?1350f:4200f;
        AudioReverbFilter rv=sp.AddComponent<AudioReverbFilter>();
        rv.reverbPreset=AudioReverbPreset.StoneCorridor;
        nextSound=Time.time+Random.Range(1.2f,3.8f);
    }

    void Update()
    {
        if (player==null || source==null) return;
        float dist=Vector3.Distance(player.position,transform.position);
        float hear=Mathf.Max(hearingRadius,alertRadius+1f);
        float threat=Mathf.Clamp01((hear-dist)/Mathf.Max(1f,hear-alertRadius));
        if(director!=null && dist<hear) director.ReportThreat(threat);
        bool close=dist<alertRadius;
        if(close && !wasClose)
        {
            Emit(true);
            if(director!=null) director.RequestScare(source.transform.position,
                                    monsterType==HauntedMonsterType.Ghost);
            nextSound=Time.time+Random.Range(minInterval,maxInterval);
        }
        wasClose=close;
        if(dist<hear && Time.time>=nextSound && !source.isPlaying)
        {
            Emit(close);
            float intervalScale=Mathf.Lerp(1f,.75f,threat);
            nextSound=Time.time+Random.Range(Mathf.Max(2f,minInterval),
                              Mathf.Max(minInterval+1f,maxInterval))*intervalScale;
        }
    }

    void Emit(bool alert)
    {
        HauntedCue cue=monsterType==HauntedMonsterType.Gargoyle ?
            (alert?HauntedCue.GargoyleAlert:HauntedCue.Gargoyle):
            (alert?HauntedCue.GhostAlert:HauntedCue.Ghost);
        source.clip=HauntedProceduralSynth.Get(cue);
        source.pitch=Random.Range(.91f,1.04f);
        source.volume=Mathf.Clamp01(volume);
        source.Play();
    }

    [ContextMenu("TEST - Monster audio while playing")]
    void TestMonster() { if(Application.isPlaying && source!=null) Emit(true); }
}
