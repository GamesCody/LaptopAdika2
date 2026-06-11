using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DoorMinigameSceneSystem : MonoBehaviour
{
    private static DoorMinigameSceneSystem instance;

    public static bool IsDoorMinigameTransitionActive { get; private set; }

    public static bool IsDoorMinigameSceneLoaded =>
        instance != null &&
        !string.IsNullOrWhiteSpace(instance.currentMinigameSceneName) &&
        SceneManager.GetSceneByName(instance.currentMinigameSceneName).isLoaded;

    private GameObject cachedPlayer;
    private Scene ownerScene;
    private string currentMinigameSceneName = string.Empty;
    private bool isBusy;

    public static void StartMinigame(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return;

        DoorMinigameSceneSystem system = EnsureInstance();
        system.StartCoroutine(system.StartMinigameCoroutine(sceneName));
    }

    public static void CompleteMinigameAndReturn()
    {
        if (instance == null)
            return;

        instance.StartCoroutine(instance.CompleteMinigameAndReturnCoroutine());
    }

    public static void RestartCurrentMinigame()
    {
        if (instance == null)
            return;

        instance.StartCoroutine(instance.RestartCurrentMinigameCoroutine());
    }

    private static DoorMinigameSceneSystem EnsureInstance()
    {
        if (instance != null)
            return instance;

        GameObject systemObject = new GameObject("DoorMinigameSceneSystem");
        DontDestroyOnLoad(systemObject);
        instance = systemObject.AddComponent<DoorMinigameSceneSystem>();
        return instance;
    }

    private IEnumerator StartMinigameCoroutine(string sceneName)
    {
        if (isBusy || IsDoorMinigameSceneLoaded)
            yield break;

        isBusy = true;
        currentMinigameSceneName = sceneName;
        ownerScene = SceneManager.GetActiveScene();

        if (PlayerPositionManager.Instance != null)
            PlayerPositionManager.Instance.SavePlayerPositionNow();

        SetPlayerTransitionState(true);
        yield return new WaitForSeconds(0.2f);

        SetPlayerActive(false);

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        if (loadOperation == null)
        {
            SetPlayerActive(true);
            SetPlayerTransitionState(false);
            currentMinigameSceneName = string.Empty;
            isBusy = false;
            yield break;
        }

        while (!loadOperation.isDone)
            yield return null;

        Scene minigameScene = SceneManager.GetSceneByName(sceneName);
        if (minigameScene.IsValid() && minigameScene.isLoaded)
            SceneManager.SetActiveScene(minigameScene);

        isBusy = false;
    }

    private IEnumerator CompleteMinigameAndReturnCoroutine()
    {
        if (isBusy || string.IsNullOrWhiteSpace(currentMinigameSceneName))
            yield break;

        isBusy = true;

        if (ownerScene.IsValid() && ownerScene.isLoaded)
            SceneManager.SetActiveScene(ownerScene);

        Scene minigameScene = SceneManager.GetSceneByName(currentMinigameSceneName);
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
        currentMinigameSceneName = string.Empty;
        isBusy = false;
    }

    private IEnumerator RestartCurrentMinigameCoroutine()
    {
        if (isBusy || string.IsNullOrWhiteSpace(currentMinigameSceneName))
            yield break;

        isBusy = true;
        string sceneName = currentMinigameSceneName;
        Scene minigameScene = SceneManager.GetSceneByName(sceneName);

        if (minigameScene.IsValid() && minigameScene.isLoaded)
        {
            AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync(minigameScene);
            if (unloadOperation != null)
            {
                while (!unloadOperation.isDone)
                    yield return null;
            }
        }

        AsyncOperation loadOperation = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        if (loadOperation != null)
        {
            while (!loadOperation.isDone)
                yield return null;

            Scene reloadedScene = SceneManager.GetSceneByName(sceneName);
            if (reloadedScene.IsValid() && reloadedScene.isLoaded)
                SceneManager.SetActiveScene(reloadedScene);
        }

        isBusy = false;
    }

    private void SetPlayerActive(bool isActive)
    {
        if (cachedPlayer == null)
            cachedPlayer = GameObject.FindWithTag("Player");

        if (cachedPlayer == null)
            return;

        PlayerInteraction playerInteraction = cachedPlayer.GetComponent<PlayerInteraction>();
        if (playerInteraction != null && playerInteraction.interactionUI != null)
            playerInteraction.interactionUI.SetActive(false);

        cachedPlayer.SetActive(isActive);
    }

    private void SetPlayerTransitionState(bool isTransitionActive)
    {
        IsDoorMinigameTransitionActive = isTransitionActive;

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
