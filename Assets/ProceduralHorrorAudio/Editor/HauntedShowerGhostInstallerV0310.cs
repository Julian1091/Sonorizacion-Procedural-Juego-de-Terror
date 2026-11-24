#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Instala SOLO la variacion para el objeto exacto "Ghost Shower" de DemoScene.
/// No sobrescribe codigo ni afecta el resto de la mezcla ni a los otros Ghost.
/// </summary>
public static class HauntedShowerGhostInstallerV0310
{
    [MenuItem("Tools/Haunted House/SOLO: Ghost Shower por proximidad v0.3.10")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Haunted House", "Deten Play Mode antes de instalar.", "Aceptar");
            return;
        }
        Scene activeScene = SceneManager.GetActiveScene();
        Transform shower = null;
        foreach (Transform candidate in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include, FindObjectsSortMode.None))
            if (candidate.gameObject.scene == activeScene && candidate.name == "Ghost Shower")
            {
                shower = candidate;
                break;
            }
        if (shower == null)
        {
            EditorUtility.DisplayDialog("Haunted House", "No se encontro el objeto 'Ghost Shower'. Abre DemoScene y vuelve a intentarlo.", "Aceptar");
            return;
        }

        HauntedShowerGhostAudioV0310 component = shower.GetComponent<HauntedShowerGhostAudioV0310>();
        bool added = component == null;
        if (added) component = Undo.AddComponent<HauntedShowerGhostAudioV0310>(shower.gameObject);

        GameObject p = GameObject.Find("Player");
        if (p != null && component.player == null)
        {
            Undo.RecordObject(component, "Asignar jugador a Ghost Shower");
            component.player = p.transform;
        }
        if (!component.enabled)
        {
            Undo.RecordObject(component, "Habilitar Ghost Shower v0.3.10");
            component.enabled = true;
        }
        // Evita voces DOBLES solo en Ghost Shower. No modifica a ningun otro enemigo.
        int disabled = 0;
        foreach (MonoBehaviour mb in shower.GetComponents<MonoBehaviour>())
        {
            if (mb == null || mb == component || !mb.enabled) continue;
            string name = mb.GetType().Name;
            if (name != "HauntedMonsterAudio" && name != "HauntedGhostRecordedV037") continue;
            Undo.RecordObject(mb, "Evitar doble voz en Ghost Shower");
            mb.enabled = false;
            EditorUtility.SetDirty(mb);
            disabled++;
        }
        EditorUtility.SetDirty(component);
        EditorSceneManager.MarkSceneDirty(activeScene);
        Selection.activeGameObject = shower.gameObject;
        EditorUtility.DisplayDialog("Ghost Shower v0.3.10 instalado",
            (added ? "Se agrego un componente nuevo.\n" : "El componente ya existia; se conservo su configuracion.\n") +
            "Se desactivaron " + disabled + " componentes antiguos SOLO en Ghost Shower para evitar dobles voces.\n\n" +
            "La voz es una variacion grave y reverberante de GhostlyTone/GhostlyWail, con resonancia propia y volumen por proximidad.\n\n" +
            "No se modificaron los Ghost normales, Gargoyles, musica, ducking, habitaciones, pasos ni finales.\n\n" +
            "Guarda la escena con Ctrl+S y prueba acercarte al Ghost Shower.", "Aceptar");
    }
}
#endif
