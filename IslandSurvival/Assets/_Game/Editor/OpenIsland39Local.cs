using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;

public static class OpenIsland39Local
{
    [MenuItem("Island Survival/Open Island 39 Local")]
    public static void Open()
    {
        const string path =
            "Assets/_Game/Generated/Island 39.unity";

        if (EditorApplication.isPlayingOrWillChangePlaymode)
        {
            Debug.LogError("Stop Play Mode first.");
            return;
        }

        AssetDatabase.Refresh();

        AssetDatabase.ImportAsset(
            path,
            ImportAssetOptions.ForceUpdate |
            ImportAssetOptions.ForceSynchronousImport
        );

        var asset = AssetDatabase.LoadAssetAtPath<SceneAsset>(path);

        Debug.Log("Island 39 GUID: " +
            AssetDatabase.AssetPathToGUID(path));

        Debug.Log("Island 39 imported: " + (asset != null));

        if (asset == null)
        {
            Debug.LogError("Island 39 scene asset not imported.");
            return;
        }

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo())
            return;

        var scene = EditorSceneManager.OpenScene(
            path, OpenSceneMode.Single
        );

        Debug.Log("Scene opened: " + scene.path);
        Debug.Log("Scene loaded: " + scene.isLoaded);
        Debug.Log("Root objects: " + scene.rootCount);
    }
}
