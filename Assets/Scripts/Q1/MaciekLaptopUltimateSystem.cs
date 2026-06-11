using UnityEngine;
using System.Collections;
using UnityEngine.SceneManagement;

/// <summary>
/// Centralny manager etapow laptopa Macka.
/// Obserwuje znikanie kolejnych laptopow po podniesieniu i wlacza nastepny etap.
/// </summary>
public class MaciekLaptopUltimateSystem : MonoBehaviour
{
    public static MaciekLaptopUltimateSystem Instance { get; private set; }
    public static bool IsLinuxMinigameTransitionActive { get; private set; }

    private struct TransformSnapshot
    {
        public Vector3 localPosition;
        public Quaternion localRotation;
        public Vector3 localScale;
    }

    [Header("Laptop Stages")]
    [SerializeField] private GameObject laptopMackaObject;
    [SerializeField] private GameObject laptopMackaGreenObject;
    [SerializeField] private GameObject laptopMackaUltimateObject;

    [Header("Setup")]
    [SerializeField] private bool disableLaterStagesOnStart = true;
    [SerializeField] private float stateCheckInterval = 0.15f;
    [SerializeField] private bool verboseLogging = false;
    [SerializeField] private string linuxSceneName = "Linux";

    [Header("Quest")]
    [SerializeField] private InkDialogController dialogController;
    [SerializeField] private GameObject playerObject;

    private bool wasFirstLaptopVisible;
    private bool wasGreenLaptopVisible;
    private bool wasUltimateLaptopVisible;
    private bool greenLaptopActivated;
    private bool ultimateLaptopActivated;
    private bool ultimateLaptopCollected;
    private bool linuxMinigameStarted;
    private float stateCheckTimer;
    private TransformSnapshot greenLaptopSnapshot;
    private TransformSnapshot ultimateLaptopSnapshot;
    private bool hasGreenLaptopSnapshot;
    private bool hasUltimateLaptopSnapshot;
    private Scene ownerScene;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
        ownerScene = gameObject.scene;
    }

    private void Start()
    {
        if (dialogController == null)
            dialogController = FindObjectOfType<InkDialogController>();

        if (playerObject == null)
            playerObject = GameObject.FindWithTag("Player");

        CacheLaptopSnapshot(laptopMackaGreenObject, ref greenLaptopSnapshot, ref hasGreenLaptopSnapshot);
        CacheLaptopSnapshot(laptopMackaUltimateObject, ref ultimateLaptopSnapshot, ref hasUltimateLaptopSnapshot);

        if (disableLaterStagesOnStart)
        {
            SetLaptopActive(laptopMackaGreenObject, false);
            SetLaptopActive(laptopMackaUltimateObject, false);
        }

        wasFirstLaptopVisible = IsVisible(laptopMackaObject);
        wasGreenLaptopVisible = IsVisible(laptopMackaGreenObject);
        wasUltimateLaptopVisible = IsVisible(laptopMackaUltimateObject);
        greenLaptopActivated = IsVisible(laptopMackaGreenObject);
        ultimateLaptopActivated = IsVisible(laptopMackaUltimateObject);
    }

    private void Update()
    {
        stateCheckTimer += Time.deltaTime;
        if (stateCheckTimer < stateCheckInterval)
            return;

        stateCheckTimer = 0f;

        RefreshVisibilityMemory();
        ActivateGreenLaptopIfNeeded();
        StartLinuxMinigameIfNeeded();
        CompleteQuestIfNeeded();
    }

    public void ActivateGreenLaptop()
    {
        if (greenLaptopActivated)
            return;

        SetLaptopActive(laptopMackaGreenObject, true);
        greenLaptopActivated = true;
        wasGreenLaptopVisible = IsVisible(laptopMackaGreenObject);
        Log("Wlaczono LaptopMackaGreen.");
    }

    public void ActivateUltimateLaptop()
    {
        if (ultimateLaptopActivated)
            return;

        SetLaptopActive(laptopMackaUltimateObject, true);
        ultimateLaptopActivated = true;
        Log("Wlaczono LaptopMackaUltimate.");
    }

    private void ActivateGreenLaptopIfNeeded()
    {
        if (greenLaptopActivated)
            return;

        if (!wasFirstLaptopVisible)
            return;

        if (IsVisible(laptopMackaObject))
            return;

        ActivateGreenLaptop();
    }

    private void StartLinuxMinigameIfNeeded()
    {
        if (linuxMinigameStarted)
            return;

        if (!wasGreenLaptopVisible)
            return;

        if (IsVisible(laptopMackaGreenObject))
            return;

        linuxMinigameStarted = true;
        StartCoroutine(LoadLinuxSceneCoroutine());
    }

    private void RefreshVisibilityMemory()
    {
        if (IsVisible(laptopMackaObject))
            wasFirstLaptopVisible = true;

        if (IsVisible(laptopMackaGreenObject))
            wasGreenLaptopVisible = true;

        if (IsVisible(laptopMackaUltimateObject))
            wasUltimateLaptopVisible = true;
    }

    private void CompleteQuestIfNeeded()
    {
        if (ultimateLaptopCollected)
            return;

        if (!wasUltimateLaptopVisible)
            return;

        if (IsVisible(laptopMackaUltimateObject))
            return;

        InkVariableTransfer.WriteVariableBool(QuestVariables.MACIEK_NPC_ID, QuestVariables.MACIEK_LAPTOP_RETURNED, true);

        if (dialogController == null)
            dialogController = FindObjectOfType<InkDialogController>();

        if (dialogController != null && dialogController.dialogId == QuestVariables.MACIEK_NPC_ID)
            dialogController.SetInkVariable(QuestVariables.MACIEK_LAPTOP_RETURNED, true);

        ultimateLaptopCollected = true;
        Log("Podniesiono LaptopMackaUltimate. Ustawiono laptopReturned = true dla Macka.");
    }

    private IEnumerator LoadLinuxSceneCoroutine()
    {
        SetPlayerTransitionState(true);
        yield return new WaitForSeconds(0.2f);

        Scene linuxScene = SceneManager.GetSceneByName(linuxSceneName);
        if (linuxScene.isLoaded)
            yield break;

        SetPlayerActive(false);

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(linuxSceneName, LoadSceneMode.Additive);
        if (loadOperation == null)
        {
            SetPlayerActive(true);
            SetPlayerTransitionState(false);
            linuxMinigameStarted = false;
            yield break;
        }

        while (!loadOperation.isDone)
            yield return null;

        linuxScene = SceneManager.GetSceneByName(linuxSceneName);
        if (linuxScene.IsValid() && linuxScene.isLoaded)
            SceneManager.SetActiveScene(linuxScene);

        Log("Zaladowano scene Linux addytywnie po podniesieniu LaptopMackaGreen.");
    }

    public void CompleteLinuxMinigameAndReturn()
    {
        StartCoroutine(CompleteLinuxMinigameAndReturnCoroutine());
    }

    private IEnumerator CompleteLinuxMinigameAndReturnCoroutine()
    {
        if (ownerScene.IsValid() && ownerScene.isLoaded)
            SceneManager.SetActiveScene(ownerScene);

        Scene linuxScene = SceneManager.GetSceneByName(linuxSceneName);
        if (linuxScene.IsValid() && linuxScene.isLoaded)
        {
            AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync(linuxScene);
            if (unloadOperation != null)
            {
                while (!unloadOperation.isDone)
                    yield return null;
            }
        }

        SetPlayerActive(true);
        SetPlayerTransitionState(false);
        ActivateUltimateLaptop();
        Log("Zamknieto scene Linux, przywrocono gracza i wlaczono LaptopMackaUltimate.");
    }

    private void SetLaptopActive(GameObject laptopObject, bool isActive)
    {
        if (laptopObject == null)
            return;

        if (isActive)
        {
            RestoreLaptopSnapshot(laptopObject);
            ActivateParentChain(laptopObject.transform);
        }

        laptopObject.SetActive(isActive);
        SetStatefulObjectState(laptopObject, isActive);

        if (isActive)
            StartCoroutine(RestoreLaptopSnapshotNextFrame(laptopObject));
    }

    private static bool IsVisible(GameObject targetObject)
    {
        return targetObject != null && targetObject.activeSelf && targetObject.activeInHierarchy;
    }

    private static void ActivateParentChain(Transform target)
    {
        Transform current = target;
        while (current != null)
        {
            if (!current.gameObject.activeSelf)
                current.gameObject.SetActive(true);

            current = current.parent;
        }
    }

    private void CacheLaptopSnapshot(GameObject laptopObject, ref TransformSnapshot snapshot, ref bool hasSnapshot)
    {
        if (laptopObject == null)
            return;

        Transform targetTransform = laptopObject.transform;
        snapshot.localPosition = targetTransform.localPosition;
        snapshot.localRotation = targetTransform.localRotation;
        snapshot.localScale = targetTransform.localScale;
        hasSnapshot = true;
    }

    private void RestoreLaptopSnapshot(GameObject laptopObject)
    {
        if (laptopObject == null)
            return;

        if (laptopObject == laptopMackaGreenObject && hasGreenLaptopSnapshot)
        {
            ApplySnapshot(laptopObject.transform, greenLaptopSnapshot);
            return;
        }

        if (laptopObject == laptopMackaUltimateObject && hasUltimateLaptopSnapshot)
            ApplySnapshot(laptopObject.transform, ultimateLaptopSnapshot);
    }

    private IEnumerator RestoreLaptopSnapshotNextFrame(GameObject laptopObject)
    {
        yield return null;
        RestoreLaptopSnapshot(laptopObject);
    }

    private static void ApplySnapshot(Transform targetTransform, TransformSnapshot snapshot)
    {
        targetTransform.localPosition = snapshot.localPosition;
        targetTransform.localRotation = snapshot.localRotation;
        targetTransform.localScale = snapshot.localScale;
    }

    private static void SetStatefulObjectState(GameObject targetObject, bool isActive)
    {
        StatefulObject statefulObject = targetObject != null ? targetObject.GetComponent<StatefulObject>() : null;
        if (statefulObject == null || GameStateManager.Instance == null)
            return;

        GameStateManager.Instance.SetState(statefulObject.ID, isActive);
    }

    private void SetPlayerActive(bool isActive)
    {
        if (playerObject == null)
            playerObject = GameObject.FindWithTag("Player");

        if (playerObject == null)
            return;

        PlayerInteraction playerInteraction = playerObject.GetComponent<PlayerInteraction>();
        if (playerInteraction != null && playerInteraction.interactionUI != null)
            playerInteraction.interactionUI.SetActive(false);

        playerObject.SetActive(isActive);
    }

    private void SetPlayerTransitionState(bool isTransitionActive)
    {
        IsLinuxMinigameTransitionActive = isTransitionActive;

        if (playerObject == null)
            playerObject = GameObject.FindWithTag("Player");

        if (playerObject == null)
            return;

        PlayerInteraction playerInteraction = playerObject.GetComponent<PlayerInteraction>();
        if (playerInteraction != null)
        {
            playerInteraction.enabled = !isTransitionActive;

            if (playerInteraction.interactionUI != null)
                playerInteraction.interactionUI.SetActive(false);
        }

        PlayerMovement playerMovement = playerObject.GetComponent<PlayerMovement>();
        if (playerMovement != null)
            playerMovement.enabled = !isTransitionActive;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    private void Log(string message)
    {
        if (verboseLogging)
            Debug.Log($"[MaciekLaptopUltimateSystem] {message}");
    }
}
