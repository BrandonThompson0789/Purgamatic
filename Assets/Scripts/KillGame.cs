using UnityEngine;

public class KillGame : MonoBehaviour
{
    public void KillGameFunction()
    {
        Application.Quit();
    }

    public void ActivateEndDemoWindow()
    {
        // FindGameObjectWithTag ignores inactive objects; this screen starts disabled.
        GameObject demoEndWindow = FindFirstWithTagIncludingInactive("DemoEndWindow");
        if (demoEndWindow != null)
            demoEndWindow.SetActive(true);
    }

    static GameObject FindFirstWithTagIncludingInactive(string tag)
    {
        foreach (Transform t in Object.FindObjectsByType<Transform>(
                     FindObjectsInactive.Include, FindObjectsSortMode.None))
        {
            if (t.CompareTag(tag))
                return t.gameObject;
        }

        return null;
    }
}
