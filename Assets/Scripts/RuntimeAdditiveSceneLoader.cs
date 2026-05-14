using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class RuntimeAdditiveSceneLoader
{
    private const string MainSceneName = "Main Scene";

    private static readonly string[] SupportSceneNames =
    {
        "Mining Scene",
        "Shop Scene",
        "Grind Mill Scene",
        "Blacksmith Scene"
    };

    private static readonly HashSet<string> QueuedScenes = new HashSet<string>();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Initialize()
    {
        QueuedScenes.Clear();
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;

        QueueSupportScenesFor(SceneManager.GetActiveScene());
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        QueueSupportScenesFor(scene);
    }

    private static void QueueSupportScenesFor(Scene scene)
    {
        if(!scene.IsValid() || scene.name != MainSceneName)
            return;

        for(int i = 0; i < SupportSceneNames.Length; i++)
            QueueSupportScene(SupportSceneNames[i]);
    }

    private static void QueueSupportScene(string sceneName)
    {
        Scene existingScene = SceneManager.GetSceneByName(sceneName);
        if(existingScene.IsValid() && existingScene.isLoaded)
            return;

        if(QueuedScenes.Contains(sceneName))
            return;

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        if(loadOperation == null)
        {
            Debug.LogError("Could not load support scene '" + sceneName + "'. Make sure it is enabled in Build Settings.");
            return;
        }

        QueuedScenes.Add(sceneName);
        loadOperation.completed += _ => QueuedScenes.Remove(sceneName);
    }
}
