#if UNITY_EDITOR
using System;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StealthGame;

/// <summary>
/// Instalador aditivo para la DemoScene abierta. No modifica scripts existentes,
/// mixer, musica, room zones, gameplay, ni las grabaciones GhostlyTone/Wail.
/// </summary>
public static class HauntedRecordedSoundsInstallerV037
{
    const string Folder = "Assets/ProceduralHorrorAudio/V037_SampleAudio/";

    [MenuItem("Tools/Haunted House/SOLO: instalar audios grabados v0.3.7")]
    public static void Install()
    {
        if (Application.isPlaying)
        {
            EditorUtility.DisplayDialog("Haunted House", "Deten Play Mode antes de instalar.", "OK");
            return;
        }

        GameObject player = GameObject.Find("Player");
        if (player == null || !player.scene.IsValid())
        {
            EditorUtility.DisplayDialog("Haunted House", "Abre DemoScene. No se encontro Player en la escena activa.", "OK");
            return;
        }

        AudioClip ghost = Clip("Ghost_Nuevo.mp3");
        AudioClip clock = Clip("Reloj_TicTac_Nivelado.wav");
        AudioClip thunder = Clip("Trueno.mp3");
        AudioClip knocking = Clip("Golpes_Puerta.mp3");
        AudioClip doorClip = Clip("Puerta_Desbloquear.mp3");
        if (ghost == null || clock == null || thunder == null || knocking == null || doorClip == null)
        {
            EditorUtility.DisplayDialog("Haunted House", "No se encuentran los 5 MP3 dentro de " + Folder + ". Revisa que Unity haya terminado de importarlos.", "OK");
            return;
        }

        int countClock = 0, countDoors = 0, countRegularGhosts = 0;
        int oldClockDisabled = 0, oldDoorDisabled = 0, countShower = 0;
        HauntedRecordedAmbienceV037 global = Ensure<HauntedRecordedAmbienceV037>(player);
        Record(global);
        global.thunderClip = thunder;
        global.knockingClip = knocking;

        // Las puertas del tutorial se desbloquean con Door.cs y Destroy(gameObject).
        foreach (Door d in UnityEngine.Object.FindObjectsByType<Door>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!InScene(d.gameObject)) continue;
            HauntedDoorUnlockRecordedV037 component = Ensure<HauntedDoorUnlockRecordedV037>(d.gameObject);
            Record(component);
            component.openingDoorClip = doorClip;
            countDoors++;
            // Si esta instalado el parche 0.3.6, evitar el doble chirrido.
            foreach (MonoBehaviour mb in d.GetComponents<MonoBehaviour>())
                if (mb != null && mb.GetType().Name == "HauntedDoorAudioV036" && mb.enabled)
                {
                    Record(mb);
                    mb.enabled = false;
                    oldDoorDisabled++;
                }
        }

        // Todos los Clock de la escena (incluye instancias de prefab del mapa).
        foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!InScene(t.gameObject) || !string.Equals(t.name, "Clock", StringComparison.OrdinalIgnoreCase)) continue;
            HauntedClockRecordedV037 component = Ensure<HauntedClockRecordedV037>(t.gameObject);
            Record(component);
            component.tickingClip = clock;
            countClock++;
            foreach (MonoBehaviour mb in t.GetComponents<MonoBehaviour>())
                if (mb != null && mb.GetType().Name == "HauntedClockTickV036" && mb.enabled)
                {
                    Record(mb);
                    mb.enabled = false;
                    oldClockDisabled++;
                }
        }

        // Fantasmas que ya tienen HauntedMonsterAudio. Mantienen deteccion,
        // presencia y ducking; solo se silencia su voz mientras dura la prueba.
        foreach (HauntedMonsterAudio monster in UnityEngine.Object.FindObjectsByType<HauntedMonsterAudio>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!InScene(monster.gameObject) || monster.monsterType != HauntedMonsterType.Ghost) continue;
            HauntedGhostRecordedV037 component = Ensure<HauntedGhostRecordedV037>(monster.gameObject);
            Record(component);
            component.ghostClip = ghost;
            component.muteOriginalVoiceWhilePlaying = true;
            countRegularGhosts++;
        }

        // Objeto especial del juego, no confundir con un prefab externo del Project.
        foreach (Transform t in UnityEngine.Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (!InScene(t.gameObject) || !string.Equals(t.name, "Ghost Shower", StringComparison.OrdinalIgnoreCase)) continue;
            HauntedGhostRecordedV037 component = Ensure<HauntedGhostRecordedV037>(t.gameObject);
            Record(component);
            component.ghostClip = ghost;
            component.muteOriginalVoiceWhilePlaying = false;
            component.triggerRadius = 11f;
            countShower++;
        }

        EditorSceneManager.MarkSceneDirty(player.scene);
        Selection.activeGameObject = player;
        EditorUtility.DisplayDialog("Haunted House v0.3.7",
            "AUDIOS GRABADOS instalados en la escena actual:\n" +
            "- Trueno + golpes izq/der: Player (1)\n" +
            "- Relojes: " + countClock + "\n" +
            "- Puertas con llave: " + countDoors + "\n" +
            "- Ghost normales: " + countRegularGhosts + "\n" +
            "- Ghost Shower: " + countShower + "\n\n" +
            "Para evitar duplicados, se desactivaron " + oldClockDisabled + " relojes y " +
            oldDoorDisabled + " audios de puerta antiguos de v0.3.6.\n\n" +
            "El resto de los efectos v0.3.6, musica, ducking, monstruos, llave y finales permanecen iguales.\n" +
            "Guardar Ctrl+S. Pruebas: menu contextual de cada nuevo componente en Play Mode.", "OK");
    }

    static AudioClip Clip(string filename)
    {
        return AssetDatabase.LoadAssetAtPath<AudioClip>(Folder + filename);
    }

    static bool InScene(GameObject go)
    {
        return go != null && go.scene.IsValid() && go.scene.isLoaded;
    }

    static T Ensure<T>(GameObject go) where T : Component
    {
        T existing = go.GetComponent<T>();
        return existing != null ? existing : Undo.AddComponent<T>(go);
    }

    static void Record(UnityEngine.Object obj)
    {
        Undo.RecordObject(obj, "Haunted v0.3.7: configurar muestras");
        EditorUtility.SetDirty(obj);
    }
}
#endif
