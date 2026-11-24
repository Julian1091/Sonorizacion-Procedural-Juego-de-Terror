#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class HauntedInstallRecordedFootstepsV039
{
    private const string Root = "Assets/ProceduralHorrorAudio/RecordedFootstepsV039/Audio/";

    [MenuItem("Tools/Haunted House/SOLO: instalar pasos grabados v0.3.9")]
    public static void Install()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            EditorUtility.DisplayDialog("Pasos v0.3.9", "Deten el Play Mode antes de instalar.", "Entendido");
            return;
        }
        Scene scene = SceneManager.GetActiveScene();
        if (!scene.IsValid() || !scene.isLoaded)
        {
            EditorUtility.DisplayDialog("Pasos v0.3.9", "Abre DemoScene antes de instalar.", "Entendido");
            return;
        }
        GameObject player = null;
        foreach (GameObject root in scene.GetRootGameObjects())
        {
            Transform[] all = root.GetComponentsInChildren<Transform>(true);
            foreach (Transform item in all)
            {
                if (item.name == "Player")
                {
                    player = item.gameObject;
                    break;
                }
            }
            if (player != null) break;
        }
        if (player == null)
        {
            EditorUtility.DisplayDialog("Pasos v0.3.9", "No encontre el objeto Player en la escena. Abre DemoScene y comprueba su nombre.", "Entendido");
            return;
        }
        AudioClip[] loaded = new AudioClip[10];
        for (int i = 0; i < loaded.Length; i++)
        {
            string path = Root + "Paso_Grabado_" + (i + 1).ToString("00") + ".wav";
            loaded[i] = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            if (loaded[i] == null)
            {
                EditorUtility.DisplayDialog("Pasos v0.3.9", "Falta " + path + ". Extrae todo el ZIP en la raiz del proyecto.", "Entendido");
                return;
            }
        }

        HauntedRecordedFootstepsV039 component = player.GetComponent<HauntedRecordedFootstepsV039>();
        if (component == null) component = Undo.AddComponent<HauntedRecordedFootstepsV039>(player);
        Undo.RecordObject(component, "Configurar pasos grabados v0.3.9");
        component.steps = loaded;
        component.muteOriginalPlayerSteps = true;
        component.suspendOldProceduralFootsteps = true;
        EditorUtility.SetDirty(component);
        EditorSceneManager.MarkSceneDirty(scene);
        EditorUtility.DisplayDialog("Pasos v0.3.9 instalados",
            "Se configuraron 10 pisadas grabadas en Player. No se modificaron los componentes existentes de musica, ambiente, enemigos, llave ni finales. Al iniciar Play se silenciaran SOLO los pasos anteriores. Guarda la escena (Ctrl+S).",
            "Listo");
        Selection.activeGameObject = player;
    }
} 
#endif
