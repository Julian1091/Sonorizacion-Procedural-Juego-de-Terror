#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

// One-click setup for Stealth Game: Haunted House 3D / DemoScene.
// Editor only: never runs in a shipped build.
public static class HauntedAudioInstaller
{
    [MenuItem("Tools/Haunted House/Restaurar audio v0.3.1 (fantasmas nuevos)")]
    public static void Install()
    {
        if (EditorApplication.isPlaying)
        {
            EditorUtility.DisplayDialog("Audio v0.3.1", "Sal del Play Mode antes de instalar.", "Entendido");
            return;
        }
        GameObject player = GameObject.Find("Player");
        GameObject level = GameObject.Find("Level");
        if (player == null || level == null)
        {
            EditorUtility.DisplayDialog("Audio v0.3.1",
                "Abre DemoScene: deben existir Player y Level en la Jerarquia. No se modifico la escena.", "Entendido");
            return;
        }

        HauntedAudioDirector director = Object.FindFirstObjectByType<HauntedAudioDirector>();
        if (director == null)
        {
            GameObject root = new GameObject("Procedural Audio Director");
            Undo.RegisterCreatedObjectUndo(root, "Create procedural audio director");
            director = Undo.AddComponent<HauntedAudioDirector>(root);
        }
        Undo.RecordObject(director, "Configure haunted music and environment");
        director.player = player.transform;
        director.musicVolume = .48f;
        director.organVolume = .90f;
        director.ambienceVolume = .105f;
        director.roomVolume = .32f;
        director.eventsVolume = .72f;
        director.dangerVolume = .27f;
        director.windVolume = .028f;
        director.scareCooldown = 14f;
        director.minRandomDelay = 13f;
        director.maxRandomDelay = 26f;
        director.roomEntryStinger = true;
        director.showDebugOverlay = false;
        EditorUtility.SetDirty(director);

        HauntedFootsteps feet = player.GetComponent<HauntedFootsteps>();
        if (feet == null) feet = Undo.AddComponent<HauntedFootsteps>(player);
        Undo.RecordObject(feet, "Boost player footsteps");
        feet.volume = .94f;
        feet.metersPerStep = .52f;
        feet.minimumMovementSpeed = .1f;
        EditorUtility.SetDirty(feet);

        int monsters = 0;
        foreach (Transform tr in Object.FindObjectsByType<Transform>(FindObjectsSortMode.None))
        {
            // Only immediate children of the original Enemies node, not individual meshes.
            if (tr.parent == null || tr.parent.name != "Enemies") continue;
            string lower = tr.name.ToLowerInvariant();
            HauntedMonsterType kind;
            if (lower.Contains("gargoyle")) kind = HauntedMonsterType.Gargoyle;
            else if (lower.Contains("ghost")) kind = HauntedMonsterType.Ghost;
            else continue;

            HauntedMonsterAudio m = tr.GetComponent<HauntedMonsterAudio>();
            if (m == null) m = Undo.AddComponent<HauntedMonsterAudio>(tr.gameObject);
            Undo.RecordObject(m, "Configure threatening monster audio");
            m.player = player.transform;
            m.monsterType = kind;
            m.volume = .91f;
            m.hearingRadius = kind == HauntedMonsterType.Gargoyle ? 15f : 13f;
            m.alertRadius = kind == HauntedMonsterType.Gargoyle ? 6f : 4.5f;
            m.minInterval = kind == HauntedMonsterType.Gargoyle ? 6f : 7f;
            m.maxInterval = kind == HauntedMonsterType.Gargoyle ? 11f : 13f;
            EditorUtility.SetDirty(m);
            monsters++;
        }

        int zones = 0;
        foreach (Transform room in level.transform)
        {
            HauntedRoomType roomType;
            if (!TryRoom(room.name, out roomType)) continue;
            HauntedRoomZone zone = room.GetComponentInChildren<HauntedRoomZone>(true);
            if (zone != null)
            {
                Undo.RecordObject(zone, "Update room sound theme");
                zone.director = director;
                zone.roomType = roomType;
                zone.priority = roomType == HauntedRoomType.Corridor ? 0 : 1;
                EditorUtility.SetDirty(zone);
                zones++;
                continue;
            }
            Bounds world;
            if (!GetWorldBounds(room, out world)) continue;
            GameObject zoneObject = new GameObject("AudioZone v0.3 - " + room.name);
            Undo.RegisterCreatedObjectUndo(zoneObject, "Create haunted room zone");
            zoneObject.transform.SetParent(room, false);
            // 8 world corners -> local coordinates (handles rotated/scaled prefabs).
            Bounds local = WorldToLocalBounds(zoneObject.transform, world);
            BoxCollider box = Undo.AddComponent<BoxCollider>(zoneObject);
            box.isTrigger = true;
            box.center = local.center;
            // Height mostly inside the floor/walls of the room, with small margin.
            box.size = local.size + new Vector3(.35f, .40f, .35f);
            zone = Undo.AddComponent<HauntedRoomZone>(zoneObject);
            zone.director = director;
            zone.roomType = roomType;
            zone.priority = roomType == HauntedRoomType.Corridor ? 0 : 1;
            EditorUtility.SetDirty(zone);
            zones++;
        }

        // v0.4's extra ending bridge is NOT part of v0.3. Undo its serialized
        // component in the open scene; original win/game-over game logic remains intact.
        int removedOldEndingBridges = 0;
        foreach (MonoBehaviour b in Object.FindObjectsByType<MonoBehaviour>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (b != null && b.GetType().Name == "HauntedEndingAudioBridge")
            {
                Undo.DestroyObjectImmediate(b);
                removedOldEndingBridges++;
            }
        }
        if (Resources.Load<AudioClip>("HauntedGhost/GhostlyTone") == null ||
            Resources.Load<AudioClip>("HauntedGhost/GhostlyWail") == null)
            Debug.LogWarning("Haunted v0.3.1: faltan las grabaciones WAV de los fantasmas; revisa Resources/HauntedGhost.");

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
        Selection.activeGameObject = director.gameObject;
        EditorGUIUtility.PingObject(director.gameObject);
        EditorUtility.DisplayDialog("Audio v0.3.1 preparado",
            "Componentes configurados:\n" +
            "- MISMA banda sonora v0.3 de organo (48 s)\n" +
            "- Pasos mas audibles, sin ruido blanco\n" +
            "- " + monsters + " monstruos: fantasma usa tus dos grabaciones\n" +
            "- " + zones + " zonas de habitacion\n" +
            "- Eliminados " + removedOldEndingBridges + " puentes de finales v0.4\n\n" +
            "Guarda la escena (Ctrl+S) y presiona Play.\n" +
            "Si conservas zonas antiguas manuales, revisa que no se superpongan.\n" +
            "Puedes apagar la musica/ambientes originales manualmente en el Inspector.",
            "Aceptar");
    }

    private static bool TryRoom(string name, out HauntedRoomType room)
    {
        string s = name.ToLowerInvariant();
        if (s.Contains("bedroom")) { room = HauntedRoomType.Bedroom; return true; }
        if (s.Contains("bathroom")) { room = HauntedRoomType.Bathroom; return true; }
        if (s.Contains("kitchen")) { room = HauntedRoomType.Kitchen; return true; }
        if (s.Contains("dining")) { room = HauntedRoomType.DiningRoom; return true; }
        if (s.Contains("reading")) { room = HauntedRoomType.LivingRoom; return true; }
        if (s.Contains("hall") || s.Contains("corridor") || s.Contains("room start") || s.Contains("room finish"))
        { room = HauntedRoomType.Corridor; return true; }
        room = HauntedRoomType.Other;
        return false;
    }

    private static bool GetWorldBounds(Transform parent, out Bounds world)
    {
        world = new Bounds(parent.position, Vector3.zero);
        bool valid = false;
        foreach (Renderer renderer in parent.GetComponentsInChildren<Renderer>(true))
        {
            if (renderer is ParticleSystemRenderer || renderer is TrailRenderer || renderer is LineRenderer)
                continue;
            if (!valid) { world = renderer.bounds; valid = true; }
            else world.Encapsulate(renderer.bounds);
        }
        return valid;
    }

    private static Bounds WorldToLocalBounds(Transform tr, Bounds b)
    {
        Vector3 min = b.min, max = b.max;
        Bounds local = new Bounds(tr.InverseTransformPoint(min), Vector3.zero);
        for (int x = 0; x < 2; x++)
            for (int y = 0; y < 2; y++)
                for (int z = 0; z < 2; z++)
                {
                    Vector3 corner = new Vector3(x == 0 ? min.x : max.x,
                                                 y == 0 ? min.y : max.y,
                                                 z == 0 ? min.z : max.z);
                    local.Encapsulate(tr.InverseTransformPoint(corner));
                }
        return local;
    }
}
#endif
