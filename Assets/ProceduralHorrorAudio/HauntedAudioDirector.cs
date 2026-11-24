using System.Collections.Generic;
using UnityEngine;

public enum HauntedRoomType
{
    Corridor, Bedroom, Kitchen, Bathroom, DiningRoom, LivingRoom, Other
}

// v0.3: Silent suspense + original procedural organ score + local haunted events.
public class HauntedAudioDirector : MonoBehaviour
{
    [Header("Jugador (objeto Player de la escena)")]
    public Transform player;

    [Header("Mezcla - baja el ruido, destaca la musica")]
    [Range(0f,1f)] public float musicVolume = .48f;
    [Range(0f,1f)] public float organVolume = .90f;
    [Range(0f,1f)] public float ambienceVolume = .105f;
    [Range(0f,1f)] public float roomVolume = .32f;
    [Range(0f,1f)] public float eventsVolume = .72f;
    [Range(0f,1f)] public float dangerVolume = .27f;
    [Range(0f,1f)] public float windVolume = .028f;

    [Header("Ducking automatico - destacar fantasmas y gargolas")]
    [Tooltip("Reduce musica y capas ambientales cuando HauntedMonsterAudio reporta proximidad. No cambia clips ni sonidos de enemigos.")]
    public bool enableEnemyDucking = true;
    [Range(0f, .90f)] public float duckMusicDepth = .58f;
    [Range(0f, .90f)] public float duckRoomDepth = .55f;
    [Range(0f, .90f)] public float duckAmbienceDepth = .35f;
    [Tooltip("Ignora amenazas muy lejanas para que la musica no baje todo el tiempo.")]
    [Range(0f, .95f)] public float duckStartThreat = .22f;
    [Min(.05f)] public float duckAttackSpeed = 1.25f;
    [Min(.05f)] public float duckReleaseSpeed = .42f;

    [Header("Sorpresas y silencio (segundos)")]
    [Min(5f)] public float minRandomDelay = 13f;
    [Min(6f)] public float maxRandomDelay = 26f;
    [Min(4f)] public float scareCooldown = 14f;
    public bool roomEntryStinger = true;

    [Header("Diagnostico / sonidos de paquete original")]
    public bool showDebugOverlay = false;
    [Tooltip("Desactiva SOLO fuentes bajo GameObject Audio. Revisa si alli estan lose/win originales.")]
    public bool muteOriginalAudioObject = false;

    AudioSource drone, organ, wind, danger, roomA, roomB;
    AudioSource activeRoom;
    float nextEvent, threatFromEnemies, smoothedThreat, lastScareTime=-999f;
    float duckAmount;
    readonly List<HauntedRoomZone> zones = new List<HauntedRoomZone>();
    HauntedRoomType currentRoom = HauntedRoomType.Corridor;
    bool ready;

    public HauntedRoomType CurrentRoom { get { return currentRoom; } }
    public float Threat { get { return smoothedThreat; } }
    public float DuckAmount { get { return duckAmount; } }

    void Start()
    {
        if (player == null)
        {
            GameObject g = GameObject.Find("Player");
            if (g != null) player = g.transform;
        }
        if (player == null)
        {
            Debug.LogError("Haunted Audio v0.3: asigna Player al Director.",this);
            enabled=false;
            return;
        }
        if (muteOriginalAudioObject)
        {
            GameObject old = GameObject.Find("Audio");
            if (old!=null)
                foreach (AudioSource s in old.GetComponentsInChildren<AudioSource>(true))
                    s.mute=true;
        }
        drone = Loop("01 - House tones, NO white noise",HauntedCue.Drone,0f,false);
        organ = Loop("02 - ORIGINAL 48s haunted organ score",HauntedCue.OrganMusic,0f,true);
        wind = Loop("03 - Rare dry draft",HauntedCue.Wind,0f,false);
        danger = Loop("04 - Danger double heartbeat",HauntedCue.DangerPulse,0f,false);
        roomA = Loop("05 - Room texture A",HauntedCue.RoomCorridor,0f,false);
        roomB = Loop("06 - Room texture B",HauntedCue.RoomBedroom,0f,false);
        activeRoom=roomA;
        roomB.Stop();
        ready=true;
        NextEvent();
        Debug.Log("Haunted Audio v0.3: organo original, silencio ambiental y sustos activados.",this);
    }

    AudioSource Loop(string name,HauntedCue cue,float volume,bool reverb)
    {
        GameObject go = new GameObject(name);
        go.transform.SetParent(transform,false);
        AudioSource s=go.AddComponent<AudioSource>();
        s.clip=HauntedProceduralSynth.Get(cue);
        s.loop=true;
        s.playOnAwake=false;
        s.spatialBlend=0f;
        s.volume=volume;
        s.dopplerLevel=0f;
        if(reverb)
        {
            AudioReverbFilter rv=go.AddComponent<AudioReverbFilter>();
            rv.reverbPreset=AudioReverbPreset.StoneCorridor;
        }
        s.Play();
        return s;
    }

    void Update()
    {
        if (!ready) return;
        float dt=Time.deltaTime;
        // El script de cada monstruo ya informa la amenaza con ReportThreat.
        // Ducking: bajar SOLO las capas continuas, nunca las voces ni los eventos.
        // Los valores del Inspector siguen siendo los volumenes base; no se modifican.
        float normalizedThreat = Mathf.InverseLerp(duckStartThreat, 1f, smoothedThreat);
        float targetDuck = enableEnemyDucking ? Mathf.SmoothStep(0f, 1f, normalizedThreat) : 0f;
        float duckSpeed = targetDuck > duckAmount ? duckAttackSpeed : duckReleaseSpeed;
        duckAmount = Mathf.MoveTowards(duckAmount, targetDuck, dt * duckSpeed);

        float musicGain = 1f - duckMusicDepth * duckAmount;
        float roomGain = 1f - duckRoomDepth * duckAmount;
        float ambienceGain = 1f - duckAmbienceDepth * duckAmount;

        // Se conserva la misma musica de organo y la misma mezcla base.
        float musicTarget = musicVolume * organVolume *
            (currentRoom == HauntedRoomType.DiningRoom ? 1.12f : 1f) * musicGain;
        organ.volume = Mathf.MoveTowards(organ.volume, musicTarget, dt * .55f);
        drone.volume = Mathf.MoveTowards(drone.volume, ambienceVolume * ambienceGain, dt * .35f);
        wind.volume = Mathf.MoveTowards(wind.volume,
            (currentRoom == HauntedRoomType.Corridor ? windVolume : windVolume * .20f) * ambienceGain,
            dt * .25f);
        // El pulso de peligro sigue exactamente igual; no tapamos sus alertas.
        danger.volume = Mathf.MoveTowards(danger.volume, dangerVolume * smoothedThreat, dt * .42f);
        roomA.volume = Mathf.MoveTowards(roomA.volume,
            activeRoom == roomA ? roomVolume * roomGain : 0f, dt * .55f);
        roomB.volume = Mathf.MoveTowards(roomB.volume,
            activeRoom == roomB ? roomVolume * roomGain : 0f, dt * .55f);
        if(Time.time>nextEvent)
        {
            RandomEvent();
            NextEvent();
        }
    }

    void LateUpdate()
    {
        if (!ready) return;
        smoothedThreat=Mathf.MoveTowards(smoothedThreat,threatFromEnemies,Time.deltaTime*.88f);
        threatFromEnemies=0f;
        // Thin out the music when danger rises: the danger pulse can be heard.
        organ.pitch=Mathf.MoveTowards(organ.pitch,1f-.014f*smoothedThreat,Time.deltaTime*.012f);
    }

    public void ReportThreat(float amount)
    {
        threatFromEnemies=Mathf.Max(threatFromEnemies,Mathf.Clamp01(amount));
    }

    public void SetZoneInside(HauntedRoomZone zone,bool inside)
    {
        if (zone==null) return;
        zones.Remove(zone);
        if(inside) zones.Add(zone);
        HauntedRoomZone chosen=null;
        float closestSq=float.PositiveInfinity;
        // In an overlap, use non-corridor rooms first and the nearest room zone center.
        foreach (HauntedRoomZone z in zones)
        {
            if (z==null || !z.isActiveAndEnabled) continue;
            Vector3 diff=z.WorldCenter-player.position;
            diff.y=0f;
            float sq=diff.sqrMagnitude;
            if(chosen==null || z.priority>chosen.priority ||
               (z.priority==chosen.priority && sq<closestSq))
            {
                chosen=z;
                closestSq=sq;
            }
        }
        EnterRoom(chosen==null ? HauntedRoomType.Corridor : chosen.roomType,
                  chosen==null ? player.position : chosen.WorldCenter);
    }

    public void EnterRoom(HauntedRoomType type,Vector3 center)
    {
        if (!ready || type==currentRoom) return;
        currentRoom=type;
        AudioSource next=activeRoom==roomA?roomB:roomA;
        next.Stop();
        next.clip=HauntedProceduralSynth.Get(GetRoomCue(type));
        next.volume=0f;
        next.Play();
        activeRoom=next;

        HauntedFootsteps step=player.GetComponent<HauntedFootsteps>();
        if(step!=null) step.SetTileSurface(type==HauntedRoomType.Kitchen || type==HauntedRoomType.Bathroom);
        if(roomEntryStinger)
        {
            // Deliberately not a jumpscare every time; each space gets a small signature.
            PlayAt(RoomEntry(type),player.position+player.forward*2f+Vector3.up,
                   eventsVolume*.55f,13f);
        }
        NextEvent();
        Debug.Log("Haunted Audio v0.3: habitacion="+currentRoom,this);
    }

    static HauntedCue GetRoomCue(HauntedRoomType r)
    {
        switch(r)
        {
            case HauntedRoomType.Bedroom:return HauntedCue.RoomBedroom;
            case HauntedRoomType.Kitchen:return HauntedCue.RoomKitchen;
            case HauntedRoomType.Bathroom:return HauntedCue.RoomBathroom;
            case HauntedRoomType.DiningRoom:return HauntedCue.RoomDining;
            case HauntedRoomType.LivingRoom:return HauntedCue.RoomLiving;
            default:return HauntedCue.RoomCorridor;
        }
    }

    static HauntedCue RoomEntry(HauntedRoomType r)
    {
        switch(r)
        {
            case HauntedRoomType.Bedroom:return HauntedCue.Whisper;
            case HauntedRoomType.Kitchen:return HauntedCue.Metal;
            case HauntedRoomType.Bathroom:return HauntedCue.Drip;
            case HauntedRoomType.DiningRoom:return HauntedCue.Bell;
            case HauntedRoomType.LivingRoom:return HauntedCue.Knock;
            default:return HauntedCue.Creak;
        }
    }

    HauntedCue SelectEvent()
    {
        float r=Random.value;
        switch(currentRoom)
        {
            case HauntedRoomType.Bedroom:
                return r<.36f?HauntedCue.Whisper:r<.62f?HauntedCue.Ghost:r<.84f?HauntedCue.Laugh:HauntedCue.Creak;
            case HauntedRoomType.Kitchen:
                return r<.47f?HauntedCue.Metal:r<.79f?HauntedCue.Knock:HauntedCue.Creak;
            case HauntedRoomType.Bathroom:
                return r<.51f?HauntedCue.Drip:r<.76f?HauntedCue.Whisper:HauntedCue.Creak;
            case HauntedRoomType.DiningRoom:
                return r<.48f?HauntedCue.Organ:r<.75f?HauntedCue.Bell:HauntedCue.Creak;
            case HauntedRoomType.LivingRoom:
                return r<.44f?HauntedCue.Knock:r<.68f?HauntedCue.Whisper:HauntedCue.Organ;
            default:
                return r<.36f?HauntedCue.Whistle:r<.64f?HauntedCue.Creak:r<.83f?HauntedCue.Whisper:HauntedCue.Knock;
        }
    }

    void RandomEvent()
    {
        if (player==null) return;
        // Rare isolated scare, followed by a long cooldown. No incessant shrieks.
        if (smoothedThreat>.62f && Random.value<.10f && Time.time-lastScareTime>scareCooldown)
        {
            RequestScare(player.position+player.forward*2f);
            return;
        }
        float a=Random.value*Mathf.PI*2f;
        float d=Random.Range(2.4f,4.6f);
        Vector3 pos=player.position+new Vector3(Mathf.Cos(a)*d,1.2f,Mathf.Sin(a)*d);
        PlayAt(SelectEvent(),pos,eventsVolume*.76f,15f);
    }

    void NextEvent()
    {
        nextEvent=Time.time+Random.Range(Mathf.Max(5f,minRandomDelay),
                                          Mathf.Max(minRandomDelay+1f,maxRandomDelay));
    }

    public bool RequestScare(Vector3 from,bool intense=false)
    {
        if (!ready || Time.time-lastScareTime<scareCooldown) return false;
        lastScareTime=Time.time;
        PlayAt(HauntedCue.ScareSting,from,eventsVolume*(intense ? .88f : .64f),14f);
        if (intense)
            PlayAt(HauntedCue.Scream,from+Vector3.up*.6f,eventsVolume*.87f,13f);
        return true;
    }

    public void PlayAt(HauntedCue cue,Vector3 position,float volume=.7f,float range=16f)
    {
        if (!Application.isPlaying) return;
        GameObject go=new GameObject("Haunted Event - "+cue);
        go.transform.position=position;
        AudioSource s=go.AddComponent<AudioSource>();
        s.playOnAwake=false;
        s.clip=HauntedProceduralSynth.Get(cue);
        s.spatialBlend=.86f;
        s.rolloffMode=AudioRolloffMode.Linear;
        s.minDistance=3.8f;
        s.maxDistance=Mathf.Max(8f,range);
        s.volume=Mathf.Clamp01(volume);
        s.pitch=Random.Range(.97f,1.02f);
        s.dopplerLevel=0f;
        if (cue==HauntedCue.Ghost || cue==HauntedCue.Scream || cue==HauntedCue.Whistle ||
            cue==HauntedCue.Organ || cue==HauntedCue.Whisper)
        {
            AudioReverbFilter rv=go.AddComponent<AudioReverbFilter>();
            rv.reverbPreset=AudioReverbPreset.StoneCorridor;
        }
        s.Play();
        Destroy(go,s.clip.length/.97f+.4f);
    }

    [ContextMenu("TEST - Organo fuerte")]
    void TestOrgan() { if (Application.isPlaying) PlayAt(HauntedCue.Organ,player.position+player.forward*2f,1f); }
    [ContextMenu("TEST - Susto")]
    void TestScare() { if (Application.isPlaying) {lastScareTime=-999f;RequestScare(player.position+player.forward*2f,true);} }
    [ContextMenu("TEST - Susurro")]
    void TestWhisper() { if (Application.isPlaying) PlayAt(HauntedCue.Whisper,player.position+player.forward*2f,1f); }
    [ContextMenu("TEST - Habitación dormitorio")]
    void TestBedroom() { if (Application.isPlaying) EnterRoom(HauntedRoomType.Bedroom,player.position); }
    [ContextMenu("TEST - Habitación cocina")]
    void TestKitchen() { if (Application.isPlaying) EnterRoom(HauntedRoomType.Kitchen,player.position); }

    void OnGUI()
    {
        if (!Application.isPlaying || !showDebugOverlay) return;
        GUI.Box(new Rect(14,14,400,92),"HAUNTED AUDIO | MUSICA: "+(organ!=null&&organ.isPlaying?"ON":"OFF")+
                "\nHabitacion: "+currentRoom+" | Amenaza: "+smoothedThreat.ToString("0.00")+
                "\nDucking: "+duckAmount.ToString("0.00")+" | Musica restante: "+((1f - duckMusicDepth*duckAmount)*100f).ToString("0")+"%"+
                "\nRuido blanco continuo: NO | Sustos: proximidad + aleatorios raros");
    }
}
