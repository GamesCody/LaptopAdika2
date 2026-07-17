using System.Collections;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;

public class BattleSceneTimedResult : MonoBehaviour
{
    [Header("Timer")]
    public float timeLimitSeconds = 120f;

    [Header("Result")]
    public GameObject resultObject;
    public string resultObjectName = "ENDmini";

    [Header("Cleanup")]
    public bool disableMapObjectsOnFinish = true;
    public bool destroyMapObjectsInstead = false;
    public GameObject[] extraObjectsToKeep;

    private bool finished;

    private void Start()
    {
        if (resultObject == null)
            resultObject = FindSceneObjectByName(resultObjectName);

        StartCoroutine(TimerRoutine());
    }

    private IEnumerator TimerRoutine()
    {
        if (timeLimitSeconds > 0f)
            yield return new WaitForSeconds(timeLimitSeconds);

        ShowResult();
    }

    public void ShowResult()
    {
        if (finished)
            return;

        finished = true;

        if (resultObject == null)
            resultObject = FindSceneObjectByName(resultObjectName);

        if (resultObject != null)
            resultObject.SetActive(true);

        if (disableMapObjectsOnFinish)
            StartCoroutine(ClearSceneRootsNextFrame());
    }

    private IEnumerator ClearSceneRootsNextFrame()
    {
        // Let result UI scripts run first, so they can read health before the map is hidden.
        yield return null;

        GameObject resultRoot = resultObject != null ? resultObject.transform.root.gameObject : null;
        Scene scene = gameObject.scene;
        GameObject[] rootObjects = scene.GetRootGameObjects();

        for (int i = 0; i < rootObjects.Length; i++)
        {
            GameObject root = rootObjects[i];

            if (ShouldKeepRoot(root, resultRoot))
                continue;

            if (destroyMapObjectsInstead)
                Destroy(root);
            else
                root.SetActive(false);
        }
    }

    private bool ShouldKeepRoot(GameObject root, GameObject resultRoot)
    {
        if (root == null)
            return true;

        if (resultRoot != null && (root == resultRoot || resultRoot.transform.IsChildOf(root.transform)))
            return true;

        if (root.GetComponentInChildren<Camera>(true) != null)
            return true;

        if (root.GetComponentInChildren<EventSystem>(true) != null)
            return true;

        if (extraObjectsToKeep == null)
            return false;

        for (int i = 0; i < extraObjectsToKeep.Length; i++)
        {
            GameObject keepObject = extraObjectsToKeep[i];

            if (keepObject == null)
                continue;

            GameObject keepRoot = keepObject.transform.root.gameObject;

            if (root == keepRoot || keepRoot.transform.IsChildOf(root.transform))
                return true;
        }

        return false;
    }

    private GameObject FindSceneObjectByName(string objectName)
    {
        if (string.IsNullOrWhiteSpace(objectName))
            return null;

        GameObject[] objects = Resources.FindObjectsOfTypeAll<GameObject>();

        for (int i = 0; i < objects.Length; i++)
        {
            GameObject current = objects[i];

            if (current.scene == gameObject.scene && current.name == objectName)
                return current;
        }

        return null;
    }
}
