using System;
using System.Collections.Generic;
using UnityEngine;

// v0.3.1 | MISMA musica v0.3. Solo las voces de fantasmas usan muestras proporcionadas.
// Sin samples externos, sin sonidos alien, sin cama de ruido blanco.
public enum HauntedCue
{
    StepWood = 0, StepTile = 1, Whistle = 2, Organ = 3,
    Laugh = 4, Ghost = 5, Gargoyle = 6,
    Creak = 8, Scream = 9, Drip = 10, Drone = 11,
    Wind = 12, OrganMusic = 13, DangerPulse = 14,
    RoomCorridor = 15, RoomBedroom = 16, RoomKitchen = 17,
    RoomBathroom = 18, RoomDining = 19, RoomLiving = 20,
    GhostAlert = 21, GargoyleAlert = 22, Knock = 23, Metal = 24,
    Whisper = 25, ScareSting = 26, Bell = 27
}

public static class HauntedProceduralSynth
{
    const int Hz = 24000;
    const float Tau = 6.283185307179586f;
    static readonly Dictionary<int, AudioClip> Clips = new Dictionary<int, AudioClip>();

    // v0.3.1: Only ghost voices use the user's recordings. Everything else is
    // exactly the v0.3 procedural synthesis, including the original organ score.
    // WAV clips live in Resources/HauntedGhost and play in 3D via AudioSource.
    static bool warnedMissingGhostFiles;

    public static AudioClip Get(HauntedCue cue)
    {
        if (cue == HauntedCue.Ghost || cue == HauntedCue.GhostAlert || cue == HauntedCue.Scream)
        {
            // Ordinary ghosts mostly use the subtle tone; close/alert ghosts use the wail.
            // The old synthetic shriek is also replaced: no more nasal rubber-duck sound.
            string name = (cue == HauntedCue.Ghost && UnityEngine.Random.value >= 0.18f)
                ? "GhostlyTone" : "GhostlyWail";
            AudioClip recording = Resources.Load<AudioClip>("HauntedGhost/" + name);
            if (recording != null) return recording;
            if (!warnedMissingGhostFiles)
            {
                warnedMissingGhostFiles = true;
                Debug.LogError("Haunted Audio v0.3.1: no encuentro HauntedGhost/" + name +
                    ". Copia ambas voces WAV a Assets/ProceduralHorrorAudio/Resources/HauntedGhost.");
            }
            // Never fall back to the old quacking synthetic ghost.
            return Get(HauntedCue.Whisper);
        }
        int variant = IsLoop(cue) ? 0 : UnityEngine.Random.Range(0, 4);
        int key = (int)cue * 8 + variant;
        AudioClip clip;
        if (Clips.TryGetValue(key, out clip) && clip != null) return clip;
        clip = Create(cue, variant);
        Clips[key] = clip;
        return clip;
    }

    static bool IsLoop(HauntedCue cue)
    {
        return cue == HauntedCue.OrganMusic || cue == HauntedCue.Drone ||
               cue == HauntedCue.Wind || cue == HauntedCue.DangerPulse ||
               (cue >= HauntedCue.RoomCorridor && cue <= HauntedCue.RoomLiving);
    }

    static float Duration(HauntedCue cue)
    {
        switch (cue)
        {
            case HauntedCue.OrganMusic: return 48f;
            case HauntedCue.Drone: return 16f;
            case HauntedCue.Wind: return 12f;
            case HauntedCue.DangerPulse: return 8f;
            case HauntedCue.StepWood: return .30f;
            case HauntedCue.StepTile: return .27f;
            case HauntedCue.Ghost: return 3.1f;
            case HauntedCue.GhostAlert: return 1.95f;
            case HauntedCue.Gargoyle: return 2.9f;
            case HauntedCue.GargoyleAlert: return 1.85f;
            case HauntedCue.Scream: return 1.55f;
            case HauntedCue.ScareSting: return 2.2f;
            case HauntedCue.Whisper: return 2.6f;
            case HauntedCue.Laugh: return 2.6f;
            case HauntedCue.Whistle: return 3.4f;
            case HauntedCue.Organ: return 5.3f;
            case HauntedCue.Creak: return 2.2f;
            case HauntedCue.Metal: return 2.2f;
            case HauntedCue.Drip: return .8f;
            case HauntedCue.Knock: return .65f;
            case HauntedCue.Bell: return 3.4f;
            default: return 12f;
        }
    }

    static float Sin(float f, float t) { return Mathf.Sin(Tau * f * t); }
    static float Soft(float x) { return x / (1f + Mathf.Abs(x)); }
    static float Clamp01(float f) { return Mathf.Clamp01(f); }
    static float E(float t, float d) { return Mathf.Exp(-d * Mathf.Max(0f,t)); }

    // Dark pipe organ: sine ranks, not a wind noise oscillator.
    static float Pipe(float f, float t)
    {
        return .72f * Sin(f, t) + .20f * Sin(2.001f*f, t) +
               .095f * Sin(3.002f*f, t) + .105f * Sin(1.006f*f, t);
    }

    static float Vowel(float fundamental, float t, float formant1, float formant2)
    {
        float signal = 0f;
        for (int h = 1; h <= 13; h++)
        {
            float hz = fundamental * h;
            float a = .18f +
                      .95f * Mathf.Exp(-Mathf.Pow((hz - formant1) / 210f, 2f)) +
                      .70f * Mathf.Exp(-Mathf.Pow((hz - formant2) / 360f, 2f));
            signal += (a / Mathf.Sqrt(h)) * Sin(hz, t);
        }
        return signal * .19f;
    }

    static void AddOrganNote(float[] pcm, float start, float length, float freq, float gain, float attack = .15f)
    {
        int begin = Mathf.Clamp(Mathf.FloorToInt(start * Hz), 0, pcm.Length);
        int end = Mathf.Clamp(Mathf.CeilToInt((start + length) * Hz), 0, pcm.Length);
        for (int i = begin; i < end; i++)
        {
            float local = i / (float)Hz - start;
            float a = Clamp01(local / Mathf.Max(.015f, attack));
            float r = Clamp01((length - local) / Mathf.Min(1.2f, .28f * length));
            pcm[i] += gain * a * r * Pipe(freq, local);
        }
    }

    static void AddBell(float[] pcm, float start, float freq, float gain)
    {
        int begin = Mathf.Clamp(Mathf.FloorToInt(start * Hz), 0, pcm.Length);
        int end = Mathf.Clamp(begin + Mathf.RoundToInt(4f * Hz), 0, pcm.Length);
        for (int i = begin; i < end; i++)
        {
            float t = i / (float)Hz - start;
            pcm[i] += gain * (Sin(freq, t) + .42f * Sin(freq * 2.71f, t)) * E(t, 1.38f);
        }
    }

    static float[] Music(int count)
    {
        // Original 48-s score: silences, unresolved intervals, an old organ and sparse bells.
        // B minor / diminished flavor without copying any pre-existing song.
        float[] pcm = new float[count];
        AddOrganNote(pcm, 0f, 47.95f, 61.735f, .055f, 2.5f); // B1, low pedal
        AddOrganNote(pcm, 0f, 23f, 87.307f, .035f, 3f);
        AddOrganNote(pcm, 24f, 23.95f, 82.407f, .032f, 3f);
        AddOrganNote(pcm, 1.4f, 4.4f, 246.94f, .24f);
        AddOrganNote(pcm, 4.8f, 2.5f, 261.63f, .12f);
        AddOrganNote(pcm, 8.1f, 5.5f, 233.08f, .18f);
        AddOrganNote(pcm, 10.4f, 4.5f, 174.61f, .10f);
        AddOrganNote(pcm, 15.8f, 3.5f, 246.94f, .19f);
        AddOrganNote(pcm, 19.8f, 4.8f, 220.0f, .16f);
        AddOrganNote(pcm, 23.6f, 3.4f, 233.08f, .14f);
        AddOrganNote(pcm, 27.0f, 6.2f, 196.00f, .20f);
        AddOrganNote(pcm, 30.5f, 4.8f, 233.08f, .12f);
        AddOrganNote(pcm, 35.8f, 3.9f, 261.63f, .18f);
        AddOrganNote(pcm, 39.0f, 6.8f, 246.94f, .20f);
        AddOrganNote(pcm, 43.4f, 4.1f, 233.08f, .13f);
        AddBell(pcm, 7.3f, 739.99f, .045f);
        AddBell(pcm, 14.7f, 622.25f, .035f);
        AddBell(pcm, 25.8f, 698.46f, .040f);
        AddBell(pcm, 37.5f, 587.33f, .036f);
        // The last 0.5 seconds match the intro through a quiet crossfade.
        int cross = Hz / 2;
        for (int i = 0; i < cross; i++)
        {
            float w = i / (float)cross;
            pcm[count - cross + i] = (1f-w)*pcm[count - cross + i] + w*pcm[i];
        }
        return pcm;
    }

    static AudioClip Create(HauntedCue cue, int variant)
    {
        int count = Mathf.RoundToInt(Duration(cue) * Hz);
        float[] data = cue == HauntedCue.OrganMusic ? Music(count) : new float[count];
        if (cue != HauntedCue.OrganMusic)
        {
            System.Random rnd = new System.Random(19093 + (int)cue * 7351 + variant * 109);
            float low = 0f, mid = 0f, high = 0f;
            float length = count / (float)Hz;
            float pitchShift = variant - 1.5f;
            for (int i = 0; i < count; i++)
            {
                float t = i / (float)Hz;
                float u = t / length;
                float raw = (float)rnd.NextDouble() * 2f - 1f;
                low = .997f * low + .003f * raw;
                mid = .968f * mid + .032f * raw;
                high = .79f * high + .21f * raw;
                float dusty = .65f * (mid - low) + .22f * (high - mid);
                float env = Mathf.Sin(Mathf.PI * u);
                float x = 0f;
                switch (cue)
                {
                    case HauntedCue.StepWood:
                        x = .97f * E(t, 29f) * Sin(102f - 10f * u, t) +
                            .55f * E(t, 20f) * Sin(198f + 17f * pitchShift, t) +
                            .11f * dusty * E(t, 22f);
                        break;
                    case HauntedCue.StepTile:
                        x = .60f * E(t, 39f) * Sin(126f, t) +
                            .48f * E(t, 52f) * Sin(780f + 23f*pitchShift, t) +
                            .18f * E(t, 44f) * raw;
                        break;
                    case HauntedCue.Whistle:
                    {
                        float f = 492f + 10f*pitchShift;
                        float trem = .93f + .07f*Sin(.39f, t);
                        x = env * env * trem * (.60f * Sin(f + 2.5f*Sin(.17f,t),t) + .12f*Sin(2f*f,t));
                        break;
                    }
                    case HauntedCue.Organ:
                        x = Clamp01(t/.46f) * Clamp01((length-t)/1.3f) *
                            (.52f*Pipe(123.47f,t) + .41f*Pipe(174.61f,t) + .30f*Pipe(185.00f,t));
                        break;
                    case HauntedCue.Gargoyle:
                    case HauntedCue.GargoyleAlert:
                    {
                        bool alert = cue == HauntedCue.GargoyleAlert;
                        float f = (alert ? 74f : 62f) - (alert ? 33f : 19f)*u;
                        float growl = .75f*Sin(f,t) + .47f*Sin(f*1.52f,t) +
                                      .28f*Sin(f*2.37f,t);
                        float grind = .30f*dusty*(1f+.4f*Sin(14f,t));
                        float impact = alert ? .35f*E(t,12f)*Sin(85f,t) : 0f;
                        x = .75f * env * Soft(2.4f * (growl + grind)) + impact;
                        break;
                    }
                    case HauntedCue.Whisper:
                    {
                        float breath = Mathf.Pow(Mathf.Max(0f,Sin(1.6f,t)),2.1f);
                        x = env * (breath*.26f*mid + .055f*Vowel(91f,t,550f,1200f));
                        break;
                    }
                    case HauntedCue.Laugh:
                    {
                        float pulse = Mathf.Pow(Mathf.Max(0f,Sin(2.9f,t)),3f);
                        x = env * pulse * (.75f*Vowel(113f-15f*u,t,530f,1400f) + .10f*mid);
                        break;
                    }
                    case HauntedCue.ScareSting:
                    {
                        float a = E(t,2.7f) * Clamp01(t/.035f);
                        x = a * (.53f*Pipe(138.59f,t) + .51f*Pipe(146.83f,t) +
                                 .32f*Pipe(207.65f,t) + .11f*Sin(930f,t));
                        break;
                    }
                    case HauntedCue.Creak:
                    {
                        float f = 165f - 77f*u + 8f*Sin(6.1f,t);
                        x = env*env*(.63f*Sin(f,t) + .32f*Sin(f*1.76f,t) + .06f*dusty);
                        break;
                    }
                    case HauntedCue.Drip:
                        x = E(t,12f)*(.79f*Sin(760f-52f*u,t)+.15f*Sin(1080f,t));
                        break;
                    case HauntedCue.Knock:
                        x = .86f*E(t,22f)*Sin(97f,t)+.13f*E(t,35f)*mid;
                        break;
                    case HauntedCue.Bell:
                        x = E(t,1.25f)*(.63f*Sin(594f,t)+.26f*Sin(994f,t)+.12f*Sin(1493f,t));
                        break;
                    case HauntedCue.Metal:
                        x = env*env*(.39f*Sin(273f,t)+.27f*Sin(449f,t)+.24f*Sin(764f,t));
                        break;
                    case HauntedCue.Drone:
                        x = .23f*Sin(41.2f,t)+.14f*Sin(42.0f,t)+
                            .06f*Sin(58.27f,t)+.065f*Sin(61.735f,t);
                        break;
                    case HauntedCue.Wind:
                        // Very quiet, narrow, and non-rhythmic; NOT a noise floor / ocean surf.
                        x = .13f*(mid-low)+.025f*Sin(183f,t);
                        break;
                    case HauntedCue.DangerPulse:
                    {
                        float phase = t%1.6f;
                        float beats = E(phase,34f)+ (phase>.27f ? .68f*E(phase-.27f,36f) : 0f);
                        x = .75f*beats*Sin(63f,t) + .065f*Sin(62.2f,t);
                        break;
                    }
                    case HauntedCue.RoomCorridor:
                    {
                        // Distant clock and empty air pressure, not broadband hiss.
                        float tick = t%3.20f;
                        x = .035f*Sin(56.3f,t)+.025f*Sin(57.1f,t)+
                            .21f*E(tick,48f)*Sin(1080f,tick);
                        break;
                    }
                    case HauntedCue.RoomBedroom:
                    {
                        float breath = .5f+.5f*Sin(.16f,t);
                        x = .045f*Sin(81.7f,t)+.035f*Sin(83.0f,t)+
                            .07f*Mathf.Pow(breath,2f)*mid;
                        break;
                    }
                    case HauntedCue.RoomKitchen:
                    {
                        float tick = t%4.1f;
                        x = .055f*Sin(105f,t)+.034f*Sin(210.0f,t) +
                            .31f*E(tick,6.2f)*(Sin(618f,tick)+.40f*Sin(934f,tick));
                        break;
                    }
                    case HauntedCue.RoomBathroom:
                    {
                        float drop = t%2.4f;
                        x = .065f*Sin(91.4f,t) +
                            .28f*E(drop,13f)*(Sin(730f,drop)+.25f*Sin(1020f,drop));
                        break;
                    }
                    case HauntedCue.RoomDining:
                    {
                        float part = t%5.9f;
                        x = .11f*Pipe(123.47f,t)+.07f*Pipe(130.81f,t) +
                            .17f*E(part,1.4f)*Sin(592f,part);
                        break;
                    }
                    case HauntedCue.RoomLiving:
                    {
                        float tick = t%1.3f;
                        x = .06f*Sin(98.0f,t) +
                            .24f*E(tick,45f)*Sin(960f,tick) +
                            .11f*E((t+.65f)%1.3f,47f)*Sin(780f,t);
                        break;
                    }
                }
                if (!IsLoop(cue))
                    x *= Clamp01(t/.01f)*Clamp01((length-t)/.02f);
                data[i] = x;
            }
        }

        if (IsLoop(cue) && cue != HauntedCue.OrganMusic)
        {
            // Crossfade last second with beginning, so repeated ambience is seamless.
            int tail = Mathf.Min(Hz, count/8);
            for (int i = 0; i < tail; i++)
            {
                float w = i/(float)tail;
                data[count-tail+i] = data[count-tail+i]*(1f-w)+data[i]*w;
            }
        }
        float peak = 0f;
        for (int i = 0; i < count; i++) peak = Mathf.Max(peak,Mathf.Abs(data[i]));
        float targetPeak = (cue == HauntedCue.OrganMusic) ? .74f :
                           (cue == HauntedCue.StepWood || cue == HauntedCue.StepTile) ? .90f :
                           (cue == HauntedCue.Wind) ? .22f :
                           (cue == HauntedCue.Drone) ? .40f :
                           (cue == HauntedCue.ScareSting) ? .72f :
                           (IsLoop(cue)) ? .52f : .82f;
        float gain = peak>0.0001f ? targetPeak/peak : 0f;
        for (int i = 0; i < count; i++) data[i] = Mathf.Clamp(data[i]*gain,-.96f,.96f);
        AudioClip result = AudioClip.Create("HHA_v03_"+cue+"_"+variant,count,1,Hz,false);
        if (!result.SetData(data,0)) Debug.LogError("Haunted audio: fallo AudioClip.SetData: "+cue);
        return result;
    }
}
