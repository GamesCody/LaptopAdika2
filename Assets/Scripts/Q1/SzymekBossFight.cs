using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class SzymekBossFight : MonoBehaviour
{
    public static SzymekBossFight Instance { get; private set; }
    public static bool IsMinigameTransitionActive { get; private set; }

    private const string SzymekNpcId = "npc_8";

    [SerializeField] private InkDialogController dialogController;
    [SerializeField] private TextAsset szymekInkAsset;
    [SerializeField] private string minigameSceneName = "Papier";
    [SerializeField] private bool verboseLogging = false;

    [HideInInspector] public bool ma_zapalki = false;

    private bool hasStartedDialog = false;
    private bool lastMaZapalki = false;
    private static bool sceneLoadedThisSession = false;
    private GameObject cachedPlayer;
    private Scene ownerScene;

    private void Log(string message)
    {
        if (verboseLogging)
            Debug.Log(message);
    }

    void Awake()
    {
        Instance = this;
        ownerScene = gameObject.scene;
    }

    void Start()
    {
        if (dialogController == null)
            dialogController = FindObjectOfType<InkDialogController>();

        cachedPlayer = GameObject.FindWithTag("Player");

        if (dialogController != null)
            InkDialogController.OnDialogEnded += OnDialogFinished;
    }

    void OnDestroy()
    {
        if (Instance == this)
            Instance = null;

        if (dialogController != null)
            InkDialogController.OnDialogEnded -= OnDialogFinished;
    }

    void Update()
    {
        if (!hasStartedDialog || dialogController == null)
            return;

        if (dialogController.dialogId != SzymekNpcId || !dialogController.IsDialogActive)
            hasStartedDialog = false;
    }

    public void StartDialogWithSzymek()
    {
        if (hasStartedDialog)
            return;

        if (dialogController == null)
            dialogController = FindObjectOfType<InkDialogController>();

        if (dialogController == null || szymekInkAsset == null)
            return;

        dialogController.SetupNPC(SzymekNpcId, dialogController.clearOnGameStart);
        dialogController.StartDialog(szymekInkAsset);
        hasStartedDialog = true;
    }

    private void OnDialogFinished()
    {
        if (dialogController == null || dialogController.dialogId != SzymekNpcId)
            return;

        bool newMaZapalki;

        try
        {
            newMaZapalki = dialogController.GetInkVariable<bool>("ma_zapalki");
        }
        catch
        {
            return;
        }

        ma_zapalki = newMaZapalki;

        if (newMaZapalki && !lastMaZapalki && !sceneLoadedThisSession)
        {
            sceneLoadedThisSession = true;
            StartCoroutine(LoadMinigameSceneWithDelay());
        }

        lastMaZapalki = newMaZapalki;
    }

    private IEnumerator LoadMinigameSceneWithDelay()
    {
        SetPlayerTransitionState(true);
        yield return new WaitForSeconds(0.5f);

        Scene minigameScene = SceneManager.GetSceneByName(minigameSceneName);
        if (minigameScene.isLoaded)
        {
            Debug.LogWarning($"[SzymekBossFight] Scena '{minigameSceneName}' jest juz zaladowana.");
            SetPlayerTransitionState(false);
            yield break;
        }

        SetPlayerActive(false);

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(minigameSceneName, LoadSceneMode.Additive);
        if (loadOperation == null)
        {
            Debug.LogError($"[SzymekBossFight] Nie udalo sie zaladowac sceny '{minigameSceneName}'.");
            SetPlayerActive(true);
            SetPlayerTransitionState(false);
            sceneLoadedThisSession = false;
            yield break;
        }

        while (!loadOperation.isDone)
            yield return null;

        minigameScene = SceneManager.GetSceneByName(minigameSceneName);
        if (minigameScene.IsValid() && minigameScene.isLoaded)
        {
            SceneManager.SetActiveScene(minigameScene);
            Log($"[SzymekBossFight] Zaladowano scene '{minigameSceneName}' addytywnie.");
        }
    }

    public void CompleteMinigameAndReturn()
    {
        StartCoroutine(CompleteMinigameAndReturnCoroutine());
    }

    private IEnumerator CompleteMinigameAndReturnCoroutine()
    {
        if (ownerScene.IsValid() && ownerScene.isLoaded)
            SceneManager.SetActiveScene(ownerScene);

        Scene minigameScene = SceneManager.GetSceneByName(minigameSceneName);
        if (minigameScene.IsValid() && minigameScene.isLoaded)
        {
            AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync(minigameScene);
            if (unloadOperation != null)
            {
                while (!unloadOperation.isDone)
                    yield return null;
            }
        }

        SetPlayerActive(true);
        SetPlayerTransitionState(false);
        sceneLoadedThisSession = false;
        Log("[SzymekBossFight] Zamknieto scene minigierki i przywrocono gracza.");
    }

    private void SetPlayerActive(bool isActive)
    {
        if (cachedPlayer == null)
            cachedPlayer = GameObject.FindWithTag("Player");

        if (cachedPlayer == null)
        {
            Debug.LogWarning("[SzymekBossFight] Nie znaleziono Player do przelaczenia aktywnosci.");
            return;
        }

        PlayerInteraction playerInteraction = cachedPlayer.GetComponent<PlayerInteraction>();
        if (playerInteraction != null && playerInteraction.interactionUI != null)
            playerInteraction.interactionUI.SetActive(false);

        cachedPlayer.SetActive(isActive);
    }

    public void ResetBossFight()
    {
        hasStartedDialog = false;
        ma_zapalki = false;
        lastMaZapalki = false;
        sceneLoadedThisSession = false;
        SetPlayerTransitionState(false);
        SetPlayerActive(true);
    }

    private void SetPlayerTransitionState(bool isTransitionActive)
    {
        IsMinigameTransitionActive = isTransitionActive;

        if (cachedPlayer == null)
            cachedPlayer = GameObject.FindWithTag("Player");

        if (cachedPlayer == null)
            return;

        PlayerInteraction playerInteraction = cachedPlayer.GetComponent<PlayerInteraction>();
        if (playerInteraction != null)
        {
            playerInteraction.enabled = !isTransitionActive;

            if (playerInteraction.interactionUI != null)
                playerInteraction.interactionUI.SetActive(false);
        }

        PlayerMovement playerMovement = cachedPlayer.GetComponent<PlayerMovement>();
        if (playerMovement != null)
            playerMovement.enabled = !isTransitionActive;
    }
}
