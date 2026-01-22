#if UNITY_EDITOR
using UnityEditor;
using UnityEditor.SceneManagement;

namespace CyberFishing.EditorTools
{
    [InitializeOnLoad]
    public static class PlayModeStartSceneSetter
    {
        private const string BaseScenePath = "Assets/Scenes/Demo/Scene7.unity";

        static PlayModeStartSceneSetter()
        {
            var sceneAsset = AssetDatabase.LoadAssetAtPath<SceneAsset>(BaseScenePath);
            if (sceneAsset == null) return;
            EditorSceneManager.playModeStartScene = sceneAsset;
        }
    }
}
#endif

