#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Reversion quirurgica para v0.3.7. Quita SOLO el componente que introduce
/// Ghost_Nuevo.mp3; restaura automaticamente las voces v0.3.1 de HauntedMonsterAudio.
/// No toca fuentes, clips, mezclador ni contenido procedimental ya instalado.
/// </summary>
public static class HauntedRestoreGhostAudioV038
{
    const string Root = "Tools/Haunted House/";

    [MenuItem(Root + "v0.3.8 - Quitar Ghost nuevo y revisar musica")]
    public static void RemoveNewGhostAndCheck()
    {
        if (!EnsureEditMode()) return;
        int removed = RemoveNewGhostComponents();
        string status = DescribeDirector();
        EditorUtility.DisplayDialog("Haunted House - v0.3.8",
            "Quitados " + removed + " componentes de voz nueva (Ghost v0.3.7).\n\n" +
            "Vuelven a sonar las voces originales GhostlyTone/GhostlyWail de los Ghost regulares.\n" +
            "Los sonidos de reloj, trueno, puerta, musica, ambientes, monstruos, ducking y finales NO se cambiaron.\n\n" +
            status + "\n\n" +
            "Si la musica sigue demasiado baja, usa el otro menu:\n" +
            "Tools > Haunted House > v0.3.8 - Recuperar niveles de musica y ambiente\n\n" +
            "Guarda la escena con Ctrl+S y vuelve a Play.", "OK");
    }

    [MenuItem(Root + "v0.3.8 - Recuperar niveles de musica y ambiente")]
    public static void RecoverMusicLevels()
    {
        if (!EnsureEditMode()) return;
        HauntedAudioDirector[] directors = UnityEngine.Object.FindObjectsByType<HauntedAudioDirector>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        int count = 0;
        var messages = new List<string>();
        foreach (HauntedAudioDirector d in directors)
        {
            if (d == null || !IsSceneObject(d.gameObject)) continue;
            Undo.RecordObject(d, "Recuperar musica y ambiente v0.3.8");
            // Solo levanta valores que quedaron MUY bajos, y conserva el resto de
            // los ajustes ya realizados en el Inspector.
            float before = d.musicVolume * d.organVolume;
            if (before < .20f)
            {
                d.musicVolume = Mathf.Max(d.musicVolume, .38f);
                d.organVolume = Mathf.Max(d.organVolume, .65f);
            }
            d.ambienceVolume = Mathf.Max(d.ambienceVolume, .08f);
            d.roomVolume = Mathf.Max(d.roomVolume, .18f);
            if (!d.enabled) { d.enabled = true; messages.Add("Se habilito HauntedAudioDirector."); }
            if (!d.gameObject.activeInHierarchy)
                messages.Add("ADVERTENCIA: El GameObject del Director o su padre esta inactivo. Activalo manualmente.");
            EditorUtility.SetDirty(d);
            EditorSceneManager.MarkSceneDirty(d.gameObject.scene);
            count++;
            messages.Add("Director: " + d.name + "; Musica=" + d.musicVolume.ToString("0.00") +
                " x Organo=" + d.organVolume.ToString("0.00") +
                "; Ambiente=" + d.ambienceVolume.ToString("0.00") +
                "; Habitacion=" + d.roomVolume.ToString("0.00") +
                "; Ducking=" + (d.enableEnemyDucking ? "Activo" : "Desactivado") + ".");
        }
        EditorUtility.DisplayDialog("Haunted House - niveles musicales",
            (count == 0 ? "No se encontro HauntedAudioDirector en una escena cargada. Abre DemoScene."
                        : "Se revisaron " + count + " directores. No se modifico ningun clip o codigo de audio.\n\n" +
                          string.Join("\n", messages.ToArray())) +
            "\n\nGuarda la escena con Ctrl+S.\n" +
            "Si el audio solo baja al acercarte a enemigos, es el ducking funcionando; comprueba el indicador Ducking.",
            "OK");
    }

    static bool EnsureEditMode()
    {
        if (!EditorApplication.isPlaying && !EditorApplication.isPlayingOrWillChangePlaymode) return true;
        EditorUtility.DisplayDialog("Haunted House", "Deten Play Mode antes de aplicar este cambio.", "OK");
        return false;
    }

    static bool IsSceneObject(GameObject go)
    {
        return go != null && go.scene.IsValid() && go.scene.isLoaded && !EditorUtility.IsPersistent(go);
    }

    static int RemoveNewGhostComponents()
    {
        int count = 0;
        // No referencia la clase v0.3.7 directamente: funciona incluso si el usuario
        // tiene instalada una compilacion ligeramente distinta de esa version.
        MonoBehaviour[] all = UnityEngine.Object.FindObjectsByType<MonoBehaviour>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (MonoBehaviour mb in all)
        {
            if (mb == null || !IsSceneObject(mb.gameObject)) continue;
            if (mb.GetType().Name != "HauntedGhostRecordedV037") continue;
            Scene scene = mb.gameObject.scene;
            Undo.DestroyObjectImmediate(mb);
            EditorSceneManager.MarkSceneDirty(scene);
            count++;
        }
        return count;
    }

    static string DescribeDirector()
    {
        HauntedAudioDirector[] directors = UnityEngine.Object.FindObjectsByType<HauntedAudioDirector>(
            FindObjectsInactive.Include, FindObjectsSortMode.None);
        foreach (HauntedAudioDirector d in directors)
        {
            if (d == null || !IsSceneObject(d.gameObject)) continue;
            string warning = (!d.enabled || !d.gameObject.activeInHierarchy)
                ? "ATENCION: Director deshabilitado/inactivo. " : "";
            return warning + "Mezcla actual: Music=" + d.musicVolume.ToString("0.00") +
                ", Organ=" + d.organVolume.ToString("0.00") +
                ", Ambience=" + d.ambienceVolume.ToString("0.00") +
                ", Room=" + d.roomVolume.ToString("0.00") +
                ". Ducking=" + (d.enableEnemyDucking ? "activado" : "desactivado") + ".";
        }
        return "No se encontro HauntedAudioDirector en la escena; abre DemoScene y comprueba que existe.";
    }
}
#endif
