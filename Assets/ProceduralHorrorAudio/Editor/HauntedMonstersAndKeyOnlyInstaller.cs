#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;

/// <summary>
/// Applies ONLY the proximity values to the monsters in the active scene.
/// Does not create or change HauntedAudioDirector, HauntedRoomZone, music, footsteps,
/// environments, ghost samples, win or game over.
/// The key is already connected by the one-line addition to Key.cs.
/// </summary>
public static class HauntedMonstersAndKeyOnlyInstaller
{
    [MenuItem("Tools/Haunted House/SOLO: mejorar monstruos y llave")]
    static void Apply()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Deten el juego", "Ejecuta este paso fuera de Play Mode.", "Aceptar");
            return;
        }

        Scene scene = SceneManager.GetActiveScene();
        GameObject playerObject = GameObject.Find("Player");
        Transform player = playerObject == null ? null : playerObject.transform;
        if (player == null)
        {
            StealthGame.PlayerMovement movement =
                Object.FindFirstObjectByType<StealthGame.PlayerMovement>(FindObjectsInactive.Include);
            if (movement != null) player = movement.transform;
        }

        int changed = 0;
        int created = 0;
        int ghosts = 0;
        int gargoyles = 0;

        // Existing audio scripts, no matter where they are attached.
        foreach (HauntedMonsterAudio monster in Object.FindObjectsByType<HauntedMonsterAudio>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (monster == null || monster.gameObject.scene != scene) continue;
            Configure(monster, player);
            changed++;
            if (monster.monsterType == HauntedMonsterType.Ghost) ghosts++; else gargoyles++;
        }

        // Also detect monsters that do not yet have the audio component. Uses the
        // same safe 'direct child of Enemies' criterion as the user's old installer.
        foreach (Transform tr in Object.FindObjectsByType<Transform>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (tr == null || tr.gameObject.scene != scene || tr.parent == null ||
                tr.parent.name != "Enemies") continue;

            string name = tr.name.ToLowerInvariant();
            bool ghost = name.Contains("ghost");
            bool gargoyle = name.Contains("gargoyle");
            if (!ghost && !gargoyle) continue;
            if (tr.GetComponent<HauntedMonsterAudio>() != null) continue;

            HauntedMonsterAudio monster = Undo.AddComponent<HauntedMonsterAudio>(tr.gameObject);
            Undo.RecordObject(monster, "Configurar solo audio de enemigo");
            monster.monsterType = ghost ? HauntedMonsterType.Ghost : HauntedMonsterType.Gargoyle;
            Configure(monster, player);
            created++;
            if (ghost) ghosts++; else gargoyles++;
        }

        if (changed + created > 0)
            EditorSceneManager.MarkSceneDirty(scene);

        EditorUtility.DisplayDialog("Parche selectivo aplicado",
            "Monstruos actualizados: " + changed + "\n" +
            "Componentes agregados: " + created + "\n" +
            "Fantasmas: " + ghosts + "; gárgolas: " + gargoyles + "\n\n" +
            "La llave suena desde Key.cs al recogerla.\n\n" +
            "NO se modificaron la musica, el director de audio, las zonas, los pasos " +
            "ni los sonidos Win/Game Over.\n\n" +
            "Guarda la escena (Ctrl+S) y prueba acercarte a un monstruo.", "Aceptar");
    }

    static void Configure(HauntedMonsterAudio m, Transform player)
    {
        Undo.RecordObject(m, "Intensificar sonido por proximidad");
        if (player != null) m.player = player;
        bool gargoyle = m.monsterType == HauntedMonsterType.Gargoyle;
        m.hearingRadius = gargoyle ? 19f : 18f;
        m.alertRadius = gargoyle ? 7.5f : 6.5f;
        m.volume = .98f;
        m.presenceVolume = gargoyle ? .61f : .57f;
        m.minInterval = gargoyle ? 2.6f : 2.8f;
        m.maxInterval = gargoyle ? 6.2f : 6.8f;
        EditorUtility.SetDirty(m);
        PrefabUtility.RecordPrefabInstancePropertyModifications(m);
    }
}
#endif
