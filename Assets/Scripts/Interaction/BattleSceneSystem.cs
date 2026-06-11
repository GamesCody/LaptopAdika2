using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

public class BattleSceneSystem : MonoBehaviour
{
    private const string DanielObjectName = "Daniel";
    private const string DanielBattle2TargetName = "DanielSpaun2";
    private const string KarolObjectName = "Karol";
    private const string KarolBattle2TargetName = "KarolSpaun2";

    private static BattleSceneSystem instance;

    public static bool IsBattleSceneTransitionActive { get; private set; }

    public static bool IsBattleSceneLoaded =>
        instance != null &&
        !string.IsNullOrWhiteSpace(instance.currentBattleSceneName) &&
        SceneManager.GetSceneByName(instance.currentBattleSceneName).isLoaded;

    private GameObject cachedPlayer;
    private Scene ownerScene;
    private string currentBattleSceneName = string.Empty;
    private bool isBusy;

    public static void StartBattleScene(string sceneName)
    {
        if (string.IsNullOrWhiteSpace(sceneName))
            return;

        BattleSceneSystem system = EnsureInstance();
        system.StartCoroutine(system.StartBattleSceneCoroutine(sceneName));
    }

    public static void CompleteBattleAndReturn(bool playerWon)
    {
        if (instance == null)
            return;

        instance.StartCoroutine(instance.CompleteBattleAndReturnCoroutine(playerWon));
    }

    public static void RestartCurrentBattleScene()
    {
        if (instance == null)
            return;

        instance.StartCoroutine(instance.RestartCurrentBattleSceneCoroutine());
    }

    private static BattleSceneSystem EnsureInstance()
    {
        if (instance != null)
            return instance;

        GameObject systemObject = new GameObject("BattleSceneSystem");
        DontDestroyOnLoad(systemObject);
        instance = systemObject.AddComponent<BattleSceneSystem>();
        return instance;
    }

    private IEnumerator StartBattleSceneCoroutine(string sceneName)
    {
        if (isBusy || IsBattleSceneLoaded)
            yield break;

        isBusy = true;
        currentBattleSceneName = sceneName;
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
            currentBattleSceneName = string.Empty;
            isBusy = false;
            yield break;
        }

        while (!loadOperation.isDone)
            yield return null;

        Scene battleScene = SceneManager.GetSceneByName(sceneName);
        if (battleScene.IsValid() && battleScene.isLoaded)
            SceneManager.SetActiveScene(battleScene);

        isBusy = false;
    }

    private IEnumerator CompleteBattleAndReturnCoroutine(bool playerWon)
    {
        if (isBusy || string.IsNullOrWhiteSpace(currentBattleSceneName))
            yield break;

        isBusy = true;
        string completedBattleSceneName = currentBattleSceneName;

        if (playerWon)
        {
            InkVariableTransfer.WriteVariableBool(QuestVariables.PROFESOR_NPC_ID, QuestVariables.PROFESOR_BATTLE_WON, true);

            if (completedBattleSceneName == QuestVariables.SCENE_RITUAL_FIGHT)
                InkVariableTransfer.WriteGlobalVariableBool(QuestVariables.DANIEL_KAROL_BATTLE2_WON, true);
        }

        if (ownerScene.IsValid() && ownerScene.isLoaded)
            SceneManager.SetActiveScene(ownerScene);

        Scene battleScene = SceneManager.GetSceneByName(currentBattleSceneName);
        if (battleScene.IsValid() && battleScene.isLoaded)
        {
            AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync(battleScene);
            if (unloadOperation != null)
            {
                while (!unloadOperation.isDone)
                    yield return null;
            }
        }

        SetPlayerActive(true);
        SetPlayerTransitionState(false);
        currentBattleSceneName = string.Empty;
        isBusy = false;

        if (playerWon && completedBattleSceneName == QuestVariables.SCENE_RITUAL_FIGHT)
            StartCoroutine(MoveDanielAndKarolAfterBattle2Win());
    }

    private IEnumerator MoveDanielAndKarolAfterBattle2Win()
    {
        yield return null;

        MoveNpcToTarget(DanielObjectName, DanielBattle2TargetName);
        MoveNpcToTarget(KarolObjectName, KarolBattle2TargetName);
    }

    private static void MoveNpcToTarget(string npcObjectName, string targetObjectName)
    {
        Transform npcTransform = FindSceneTransformByName(npcObjectName);
        Transform targetTransform = FindSceneTransformByName(targetObjectName);

        if (npcTransform == null || targetTransform == null)
            return;

        CharacterActionRunner runner = npcTransform.GetComponent<CharacterActionRunner>();

        if (runner != null)
            runner.MoveToTarget(targetTransform.position, 0f);
        else
            npcTransform.position = targetTransform.position;
    }

    private static Transform FindSceneTransformByName(string objectName)
    {
        if (string.IsNullOrWhiteSpace(objectName))
            return null;

        GameObject activeObject = GameObject.Find(objectName);
        if (activeObject != null)
            return activeObject.transform;

        Transform[] allTransforms = Resources.FindObjectsOfTypeAll<Transform>();
        for (int i = 0; i < allTransforms.Length; i++)
        {
            Transform current = allTransforms[i];

            if (current != null &&
                current.hideFlags == HideFlags.None &&
                current.gameObject.scene.IsValid() &&
                current.name == objectName)
            {
                return current;
            }
        }

        return null;
    }

    private IEnumerator RestartCurrentBattleSceneCoroutine()
    {
        if (isBusy || string.IsNullOrWhiteSpace(currentBattleSceneName))
            yield break;

        isBusy = true;
        string sceneName = currentBattleSceneName;
        Scene battleScene = SceneManager.GetSceneByName(sceneName);

        if (battleScene.IsValid() && battleScene.isLoaded)
        {
            AsyncOperation unloadOperation = SceneManager.UnloadSceneAsync(battleScene);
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
        IsBattleSceneTransitionActive = isTransitionActive;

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
