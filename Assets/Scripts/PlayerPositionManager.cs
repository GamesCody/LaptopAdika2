using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class PlayerPositionManager : MonoBehaviour
{
    public static PlayerPositionManager Instance;

    [SerializeField] private bool verboseLogging = false;

    public Vector3 savedPosition;
    public Quaternion savedRotation;
    public Quaternion savedCameraLocalRotation;
    public bool hasSavedTransform = false;

    [System.Serializable]
    public class DoorState
    {
        public bool isOpen;
        public Quaternion rotation;
    }

    [System.Serializable]
    public class NPCState
    {
        public Vector3 position;
        public Quaternion rotation;
    }

    [System.Serializable]
    public class ObjectState
    {
        public Vector3 position;
        public Quaternion rotation;
        public bool isActive;
    }

    [System.Serializable]
    public class TrackedObject
    {
        public string objectID;
        public string gameObjectName;
    }

    private readonly Dictionary<string, NPCState> npcStates = new Dictionary<string, NPCState>();
    private readonly Dictionary<string, ObjectState> objectStates = new Dictionary<string, ObjectState>();

    [SerializeField] private List<TrackedObject> trackedObjects = new List<TrackedObject>();

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        SceneManager.sceneLoaded += OnSceneLoaded;
        SceneManager.sceneUnloaded += OnSceneUnloaded;
    }

    private void OnDestroy()
    {
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneUnloaded -= OnSceneUnloaded;
    }

    public void SavePlayerTransform(Transform playerTransform, Transform cameraTransform = null)
    {
        if (playerTransform == null)
            return;

        savedPosition = playerTransform.position;
        savedRotation = playerTransform.rotation;
        savedCameraLocalRotation = cameraTransform != null ? cameraTransform.localRotation : Quaternion.identity;
        hasSavedTransform = true;

        Log($"[PlayerPositionManager] Zapisano gracza: {savedPosition}");
    }

    public void SavePlayerPositionNow()
    {
        GameObject player = GameObject.FindWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("[PlayerPositionManager] Nie znaleziono gracza z tagiem 'Player'");
            return;
        }

        Transform playerTransform = player.transform;
        Transform cameraTransform = FindPlayerCameraTransform(playerTransform);
        SavePlayerTransform(playerTransform, cameraTransform);
    }

    public void SaveNPCTransform(string npcID, Transform npcTransform)
    {
        if (string.IsNullOrWhiteSpace(npcID) || npcTransform == null)
            return;

        npcStates[npcID] = new NPCState
        {
            position = npcTransform.position,
            rotation = npcTransform.rotation
        };
    }

    public void RestoreNPCTransform(string npcID, Transform npcTransform)
    {
        if (string.IsNullOrWhiteSpace(npcID) || npcTransform == null)
            return;

        if (!npcStates.TryGetValue(npcID, out NPCState state))
            return;

        npcTransform.position = state.position;
        npcTransform.rotation = state.rotation;
    }

    public void SaveObjectState(string objectID, GameObject obj)
    {
        if (string.IsNullOrWhiteSpace(objectID) || obj == null)
            return;

        objectStates[objectID] = new ObjectState
        {
            position = obj.transform.position,
            rotation = obj.transform.rotation,
            isActive = obj.activeSelf
        };
    }

    public void RestoreObjectState(string objectID, GameObject obj)
    {
        if (string.IsNullOrWhiteSpace(objectID) || obj == null)
            return;

        if (!objectStates.TryGetValue(objectID, out ObjectState state))
            return;

        obj.transform.position = state.position;
        obj.transform.rotation = state.rotation;
        obj.SetActive(state.isActive);
    }

    public void SaveAllTrackedObjects()
    {
        if (trackedObjects == null || trackedObjects.Count == 0)
            return;

        foreach (TrackedObject tracked in trackedObjects)
        {
            if (tracked == null || string.IsNullOrWhiteSpace(tracked.gameObjectName))
                continue;

            GameObject obj = GameObject.Find(tracked.gameObjectName);
            if (obj != null)
                SaveObjectState(tracked.objectID, obj);
        }
    }

    public void RestoreAllTrackedObjects()
    {
        if (trackedObjects == null || trackedObjects.Count == 0)
            return;

        foreach (TrackedObject tracked in trackedObjects)
        {
            if (tracked == null || string.IsNullOrWhiteSpace(tracked.gameObjectName))
                continue;

            GameObject obj = GameObject.Find(tracked.gameObjectName);
            if (obj != null)
                RestoreObjectState(tracked.objectID, obj);
        }
    }

    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        Log($"[PlayerPositionManager] Zaladowano scene: {scene.name}");

        // Nie ruszaj gracza przy addytywnie doladowanych minigrach.
        if (mode == LoadSceneMode.Additive)
            return;

        StartCoroutine(RestorePlayerTransformDelayed());
    }

    private void OnSceneUnloaded(Scene scene)
    {
        Log($"[PlayerPositionManager] Rozladowano scene: {scene.name}");

        // Podczas aktywnej minigry nie zapisuj pozycji po obiekcie z minisceny.
        if (DoorMinigameSceneSystem.IsDoorMinigameSceneLoaded)
            return;

        GameObject player = GameObject.FindWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("[PlayerPositionManager] Nie znaleziono gracza z tagiem 'Player'");
            return;
        }

        Transform playerTransform = player.transform;
        Transform cameraTransform = FindPlayerCameraTransform(playerTransform);
        SavePlayerTransform(playerTransform, cameraTransform);
    }

    private IEnumerator RestorePlayerTransformDelayed()
    {
        yield return null;

        if (!hasSavedTransform)
            yield break;

        GameObject player = GameObject.FindWithTag("Player");
        if (player == null)
        {
            Debug.LogWarning("[PlayerPositionManager] Nie znaleziono gracza do przywrocenia");
            yield break;
        }

        Transform playerTransform = player.transform;
        playerTransform.position = savedPosition;
        playerTransform.rotation = savedRotation;

        if (savedCameraLocalRotation == Quaternion.identity)
            yield break;

        Transform cameraTransform = FindPlayerCameraTransform(playerTransform);
        if (cameraTransform != null)
            cameraTransform.localRotation = savedCameraLocalRotation;
    }

    private IEnumerator RestoreTrackedObjectsDelayed()
    {
        yield return null;
        RestoreAllTrackedObjects();
    }

    private static Transform FindPlayerCameraTransform(Transform playerTransform)
    {
        if (playerTransform == null)
            return null;

        return playerTransform.Find("Camera") ??
               playerTransform.Find("FirstPersonCamera") ??
               playerTransform.Find("Head") ??
               playerTransform.Find("CameraHolder");
    }

    private void Log(string message)
    {
        if (verboseLogging)
            Debug.Log(message);
    }
}
