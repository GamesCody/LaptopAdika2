using System.Collections.Generic;
using Unity.Mathematics;
using UnityEngine;

using UnityEngine.SceneManagement;



[System.Serializable]

public struct ObjectState

{

    public string ID;

    public bool Active;

}



public class GameStateManager : MonoBehaviour

{

    public static GameStateManager Instance;
    [SerializeField] private bool verboseLogging = false;

   

    [Header("Opcjonalne ustawienia")]

    [Tooltip("JeĹ›li puste, manager dziaĹ‚a dla kaĹĽdej sceny. JeĹ›li ustawione, dziaĹ‚a tylko dla tej sceny.")]

    public string targetSceneName = "";

    public class DoorState
    {
        public DoorController.doorStates state;
        public Quaternion rotation;
    }

    [Header("Lista ID + stan")]

    public List<ObjectState> objectStates = new List<ObjectState>();

    // đź”Ą STAN WĹAMANYCH DRZWI - zapamiÄ™tywanie ktĂłre drzwi zostaĹ‚y juĹĽ wĹ‚amane
    private Dictionary<string,  DoorState> breakableDoorStates = new Dictionary<string,  DoorState>();
    
    // đź”Ą HEALTHVALUE Z MINIGRY - przechowywanie wartoĹ›ci zdrowia z minigry
    private int playerHealth = 0;
    
    // đźŽ® PAPIER KAMIEĹ NOĹ»YCE - informacja o wygranej gracza
    private bool playerWonPapierKamienNozyce = false;
    
    // đź”Ą OBIEKTY ZALEĹ»NE OD QUESTĂ“W - bÄ™dÄ… zarzÄ…dzane na podstawie postÄ™pu
    private GameObject[] questDependentObjectsToDeactivate;
    private GameObject[] questDependentObjectsToActivate;

    private void Log(string message)
    {
        if (verboseLogging)
            Debug.Log(message);
    }



    void Awake()

    {

        if (Instance == null)

        {

            Instance = this;

            DontDestroyOnLoad(gameObject);

            SceneManager.sceneLoaded += OnSceneLoaded;

            Log("[GSM] Awake - registered and will persist across scenes");

        }

        else

        {

            Destroy(gameObject);

        }

    }



    void OnDestroy()

    {

        SceneManager.sceneLoaded -= OnSceneLoaded;

    }



    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)

    {

        if (!string.IsNullOrEmpty(targetSceneName) && scene.name != targetSceneName)

        {

            Log($"[GSM] Scene '{scene.name}' ignored (target='{targetSceneName}').");

            return;

        }



        Log($"[GSM] Scene loaded: {scene.name} - starting RestoreStates");

        // odczekaj jednÄ… klatkÄ™, ĹĽeby scena byĹ‚a w peĹ‚ni zaĹ‚adowana

        StartCoroutine(RestoreStates());

    }



    private System.Collections.IEnumerator RestoreStates()

    {

        Log("[GSM] RestoreStates coroutine started");

        yield return null; // czekamy jednÄ… klatkÄ™



        Scene currentScene = UnityEngine.SceneManagement.SceneManager.GetActiveScene();



        // bierzemy rooty sceny

        GameObject[] roots = currentScene.GetRootGameObjects();



        // zamiast rÄ™cznej rekurencji, korzystamy z GetComponentsInChildren(true)

        // aby znaleĹşÄ‡ takĹĽe nieaktywne obiekty

        foreach (var root in roots)

        {

            StatefulObject[] statefuls = root.GetComponentsInChildren<StatefulObject>(true);

            foreach (var so in statefuls)

            {

                int index = objectStates.FindIndex(s => s.ID == so.ID);

                if (index >= 0)

                {

                    so.gameObject.SetActive(objectStates[index].Active);

                    Log($"[GSM] {so.ID} -> {objectStates[index].Active}");

                }

                else

                {

                    objectStates.Add(new ObjectState { ID = so.ID, Active = so.gameObject.activeSelf });

                    Log($"[GSM] Added {so.ID} -> {so.gameObject.activeSelf}");

                }

            }

        }

    }



    private void ProcessHierarchy(Transform t)

    {

        // metoda zastÄ…piona â€” uĹĽywamy GetComponentsInChildren(true) w RestoreStates

        return;

    }



    // do zmiany stanu w trakcie gry

    public void SetState(string id, bool active)

    {

        int index = objectStates.FindIndex(s => s.ID == id);

        if (index >= 0)

        {

            objectStates[index] = new ObjectState { ID = id, Active = active };

        }

        else

        {

            objectStates.Add(new ObjectState { ID = id, Active = active });

        }

    }
    
    /// <summary>
    /// Zapisuje stan GameObjectu do listy objectStates uĹĽywajÄ…c jego nazwy jako ID
    /// </summary>
    public void SaveObjectState(GameObject obj, bool activeState)
    {
        if (obj == null) return;
        
        string objectID = obj.name;
        SetState(objectID, activeState);
        Log($"[GSM] đź’ľ SaveObjectState: {objectID} = {activeState}");
    }

    // STAN WLAMANYCH DRZWI
    public void setDoorState(string doorID, DoorController.doorStates state, Transform doorTransform) {
        string normalizedDoorID = NormalizeDoorID(doorID);
        if (string.IsNullOrWhiteSpace(normalizedDoorID))
            return;

        Quaternion rotation = doorTransform != null ? doorTransform.rotation : Quaternion.identity;
        breakableDoorStates[normalizedDoorID] = new DoorState { state = state, rotation = rotation };
    }
    public void setDoorState(string doorID, DoorController.doorStates state) {
        string normalizedDoorID = NormalizeDoorID(doorID);
        if (string.IsNullOrWhiteSpace(normalizedDoorID))
            return;

        Quaternion rotation = Quaternion.identity;
        if (breakableDoorStates.TryGetValue(normalizedDoorID, out DoorState existingState))
            rotation = existingState.rotation;

        breakableDoorStates[normalizedDoorID] = new DoorState { state = state, rotation = rotation };
    }
    public DoorState getDoorState(string doorID) {
        string normalizedDoorID = NormalizeDoorID(doorID);
        if (string.IsNullOrWhiteSpace(normalizedDoorID))
            return new DoorState { state = DoorController.doorStates.closed, rotation = Quaternion.identity };

        if (breakableDoorStates.TryGetValue(normalizedDoorID, out DoorState state))
            return state;

        DoorState defaultState = new DoorState {
            state = DoorController.doorStates.closed,
            rotation = Quaternion.identity
        };

        breakableDoorStates[normalizedDoorID] = defaultState;
        return defaultState;
    }

    public bool HasDoorState(string doorID)
    {
        string normalizedDoorID = NormalizeDoorID(doorID);
        if (string.IsNullOrWhiteSpace(normalizedDoorID))
            return false;

        return breakableDoorStates.ContainsKey(normalizedDoorID);
    }

    private static string NormalizeDoorID(string doorID)
    {
        if (string.IsNullOrWhiteSpace(doorID))
            return string.Empty;

        return doorID.Replace("BreakableDoor_", "").Replace("Door_", "").Trim();
    }


    // đź”Ą ZAPISZ HEALTHVALUE Z MINIGRY

    public void SetPlayerHealth(int health)

    {

        playerHealth = health;

        Log($"[GSM] Zapisano playerHealth: {health}");

    }

    // đź”Ą ODCZYTAJ HEALTHVALUE Z MINIGRY

    public int GetPlayerHealth()

    {

        return playerHealth;

    }

    // đźŽ® ZAPISZ STAN WYGRANEJ W PAPIER KAMIEĹ NOĹ»YCE

    public void SetPlayerWonPapierKamienNozyce(bool won)

    {

        playerWonPapierKamienNozyce = won;

        Log($"[GSM] Zapisano playerWonPapierKamienNozyce: {won}");

    }

    // đźŽ® ODCZYTAJ STAN WYGRANEJ W PAPIER KAMIEĹ NOĹ»YCE

    public bool GetPlayerWonPapierKamienNozyce()

    {

        return playerWonPapierKamienNozyce;

    }

    // đź”Ą USTAW OBIEKTY ZALEĹ»NE OD QUESTĂ“W

    /// <summary>

    /// Rejestruje obiekty ktĂłre bÄ™dÄ… zarzÄ…dzane na podstawie postÄ™pu questĂłw

    /// </summary>

    public void SetQuestDependentObjects(GameObject[] toDeactivate, GameObject[] toActivate)

    {

        questDependentObjectsToDeactivate = toDeactivate;

        questDependentObjectsToActivate = toActivate;

        Log($"[GSM] Zarejestrowano obiekty zaleĹĽne od questĂłw: deactivate={toDeactivate?.Length ?? 0}, activate={toActivate?.Length ?? 0}");

        

        // Natychmiast zastosuj warunki

        ApplyQuestRequirements();

    }

    

    // đź”Ą SPRAWDZENIE I ZASTOSOWANIE WARUNKĂ“W QUESTĂ“W

    /// <summary>

    /// Deaktywuje/aktywuje obiekty na podstawie postÄ™pu questĂłw

    /// </summary>

    public void ApplyQuestRequirements()

    {

        // Pobierz InkDialogController

        InkDialogController dialogController = FindObjectOfType<InkDialogController>();

        if (dialogController == null)

        {

            Debug.LogWarning("[GSM] InkDialogController nie znaleziony!");

            return;

        }

        

        try

        {

            bool czyZnaPlan = dialogController.GetInkVariable<bool>("czy_zna_plan");

            int liczbaSwiec = dialogController.GetInkVariable<int>("liczba_swiec");

            

            Log($"[GSM] ApplyQuestRequirements: czy_zna_plan={czyZnaPlan}, liczba_swiec={liczbaSwiec}");

            

            bool questsCompleted = czyZnaPlan && liczbaSwiec >= 3;
            
            // objectsToDeactivate - WYĹÄ„CZONE
            if (questDependentObjectsToDeactivate != null)
            {
                foreach (var obj in questDependentObjectsToDeactivate)
                {
                    if (obj != null)
                    {
                        obj.SetActive(false);
                        Log($"[GSM] âťŚ SetActive(false): {obj.name}");
                    }
                }
            }
            
            // objectsToActivate - WĹÄ„CZONE
            if (questDependentObjectsToActivate != null)
            {
                foreach (var obj in questDependentObjectsToActivate)
                {
                    if (obj != null)
                    {
                        obj.SetActive(true);
                        Log($"[GSM] âś… SetActive(true): {obj.name}");
                    }
                }
            }

        }

        catch (System.Exception ex)

        {

            Debug.LogWarning($"[GSM] BĹ‚Ä…d w ApplyQuestRequirements: {ex.Message}");

        }

    }

    

    // đź”Ą ZASTOSOWANIE STANU WYGRANEJ W MINIGRE

    /// <summary>

    /// Deaktywuje obiekty z tabeli deactivate i aktywuje z tabeli activate

    /// </summary>

    public void ApplyWinState()

    {

        Log("â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•");

        Log("[GSM] đź”Ą APPLY WIN STATE - AktywujÄ™/DezaktywujÄ™ obiekty");

        Log("â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•â•");

        

        if (questDependentObjectsToDeactivate != null)

        {

            foreach (var obj in questDependentObjectsToDeactivate)

            {

                if (obj != null)

                {

                    obj.SetActive(false);

                    var statefulObj = obj.GetComponent<StatefulObject>();

                    if (statefulObj != null)

                        statefulObj.enabled = false;

                    Log($"[GSM] âťŚ Deaktywowano (win): {obj.name}");

                }

            }

        }

        

        if (questDependentObjectsToActivate != null)

        {

            foreach (var obj in questDependentObjectsToActivate)

            {

                if (obj != null)

                {

                    obj.SetActive(true);

                    Log($"[GSM] âś… AKTYWUJÄ (win): {obj.name}");

                }

            }

        }

        

        // Resetuj flagÄ™

        playerWonPapierKamienNozyce = false;

        Log("[GSM] đź”„ ResetujÄ™ playerWonPapierKamienNozyce na false");

    }

}
