#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using StealthGame;

public static class HauntedFinalesOnlyInstallerV035
{
    [MenuItem("Tools/Haunted House/SOLO: instalar Win y Game Over v0.3.5")]
    public static void Install()
    {
        GameEnding ending = Object.FindFirstObjectByType<GameEnding>(FindObjectsInactive.Include);
        if (ending == null)
        {
            EditorUtility.DisplayDialog("Finales Haunted House",
                "Abre DemoScene y vuelve a ejecutar la instalacion. No encuentro GameEnding en la escena.", "OK");
            return;
        }

        const string root = "Assets/Resources/HauntedFinales/";
        AudioClip win = AssetDatabase.LoadAssetAtPath<AudioClip>(root + "HauntedWin.wav");
        AudioClip loss = AssetDatabase.LoadAssetAtPath<AudioClip>(root + "HauntedGameOver.wav");
        if (win == null || loss == null)
        {
            EditorUtility.DisplayDialog("Finales Haunted House",
                "Faltan HauntedWin.wav y/o HauntedGameOver.wav. Copia la carpeta Resources del ZIP dentro de Assets.", "OK");
            return;
        }

        HauntedEndingAudioV035 component = ending.GetComponent<HauntedEndingAudioV035>();
        if (component == null) component = Undo.AddComponent<HauntedEndingAudioV035>(ending.gameObject);
        Undo.RecordObject(component, "Asignar sonidos Win y Game Over");
        component.winClip = win;
        component.gameOverClip = loss;
        component.winVolume = .82f;
        component.gameOverVolume = .88f;
        component.letFinalAudioFinish = true;
        component.reduceHouseAudioDuringEnding = true;
        EditorUtility.SetDirty(component);
        EditorSceneManager.MarkSceneDirty(ending.gameObject.scene);
        Selection.activeGameObject = ending.gameObject;

        EditorUtility.DisplayDialog("Finales Haunted House listos",
            "Instalado SOLO en GameEnding.\n\nNo se han modificado GameEnding.cs, HauntedAudioDirector.cs, habitaciones, monstruos ni la llave.\n\nGuarda la escena con Ctrl+S. Para escuchar sin terminar la partida, usa el menu del componente en Play Mode.", "OK");
    }
}
#endif
