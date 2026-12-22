using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine.SceneManagement;
using System.IO;

namespace OxygenZero.Editor
{
    internal static class FirstOpen
    {
        const string Intro="Assets/Scenes/Inicio.unity";
        [InitializeOnLoadMethod]
        static void OnLoad()
        {
            if(UnityEngine.Application.isBatchMode)return;
            EditorApplication.delayCall+=()=>
            {
                const string marker="Library/OxygenZero-primera-apertura";
                if(File.Exists(marker)||EditorApplication.isPlayingOrWillChangePlaymode)return;
                Scene scene=SceneManager.GetActiveScene();
                if(!scene.IsValid()||!scene.isLoaded||!File.Exists(Intro))return;
                File.WriteAllText(marker,"1");
                if(SceneManager.sceneCount==1&&scene.path==""&&!scene.isDirty)EditorSceneManager.OpenScene(Intro);
            };
        }

        [MenuItem("Oxygen Zero/Abrir Inicio")]
        static void Open()
        {
            if(!EditorApplication.isPlaying&&EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
                EditorSceneManager.OpenScene(Intro);
        }
    }
}
