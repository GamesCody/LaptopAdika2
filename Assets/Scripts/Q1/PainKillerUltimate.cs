using UnityEngine;

/// <summary>
/// Etapowy quest Grzegorza.
/// Po odpowiedniej linii dialogu wlacza kolejny przedmiot do podniesienia.
/// Po zebraniu przedmiotu zapisuje postep w Ink i odblokowuje kolejny dialog.
/// </summary>
public class PainKillerUltimate : MonoBehaviour
{
    private const string DefaultNpcId = QuestVariables.GRZEGORZ_NPC_ID;
    private const string ProgressVariableName = QuestVariables.GRZEGORZ_COLLECTED_COUNT;
    private const string QuestStartedVariableName = QuestVariables.GRZEGORZ_QUEST_STARTED;
    private const string QuestCompletedVariableName = QuestVariables.GRZEGORZ_QUEST_COMPLETED;
    private const string LegacyPainkillersStageLabel = "Leki przeciwbolowe";
    private const string LegacyPainkillersActivationLine = "leki przeciwbolowe zostawily za mna najdluzszy slad.";
    private const string LegacyPainkillersInventoryItem = "Leki przeciwbolowe";
    private const string MajeranekStageLabel = "Paczka Majeranku";
    private const string MajeranekActivationLine = "paczka majeranku dla zatrzymania bolu gdzies mi wypadla.";
    private const string MajeranekInventoryItem = "Paczka Majeranku";

    [System.Serializable]
    private class QuestStage
    {
        [Header("Etap")]
        public string stageLabel = "Walizka";
        public string activationLine = "";
        public GameObject questObject;
        public GameObject questPrefab;
        public bool spawnRelativeToNpc = true;
        public Vector3 spawnOffset = Vector3.zero;
        public Vector3 spawnEulerAngles = Vector3.zero;
        public Vector3 spawnScale = Vector3.one;
        public string inventoryItemName = "Przedmiot";
        public string actionDescription = "zabierz";
    }

    [Header("Quest")]
    [SerializeField] private string npcId = DefaultNpcId;
    [SerializeField] private InkDialogController dialogController;
    [SerializeField] private bool disableQuestObjectsOnStart = true;
    [SerializeField] private float stateCheckInterval = 0.15f;
    [SerializeField] private bool verboseLogging = false;

    [Header("Etapy")]
    [SerializeField] private QuestStage[] stages =
    {
        new QuestStage
        {
            stageLabel = "Walizka",
            activationLine = "moja walizka musiala wypasc gdzies na tym pietrze.",
            spawnOffset = new Vector3(2.3f, 0f, 0.85f),
            spawnScale = new Vector3(1.2f, 1.2f, 1.2f),
            inventoryItemName = "Walizka",
            actionDescription = "podnies"
        },
        new QuestStage
        {
            stageLabel = "Klucz zardzewialy",
            activationLine = "zardzewialy klucz brzeczal mi w kieszeni, teraz juz go nie czuje.",
            spawnOffset = new Vector3(-1.85f, 0.3f, 1.55f),
            spawnEulerAngles = new Vector3(0f, 0f, 90f),
            spawnScale = new Vector3(12f, 12f, 12f),
            inventoryItemName = "Klucz zardzewialy",
            actionDescription = "podnies"
        },
        new QuestStage
        {
            stageLabel = "Maska",
            activationLine = "maska spadla mi wtedy, kiedy zaczal krzyczec.",
            spawnOffset = new Vector3(1.5f, 1.1f, 2.35f),
            spawnEulerAngles = new Vector3(90f, 0f, 0f),
            spawnScale = new Vector3(0.65f, 0.65f, 0.65f),
            inventoryItemName = "Maska",
            actionDescription = "podnies"
        },
        new QuestStage
        {
            stageLabel = "Paczka Majeranku",
            activationLine = "paczka majeranku dla zatrzymania bolu gdzies mi wypadla.",
            spawnOffset = new Vector3(-0.2f, 0f, 1.25f),
            inventoryItemName = "Paczka Majeranku",
            actionDescription = "podnies"
        }
    };

    private bool[] wasVisible;
    private bool[] stageActivated;
    private float stateCheckTimer;

    private void Awake()
    {
        if (dialogController == null)
            dialogController = FindObjectOfType<InkDialogController>(true);

        UpgradeLegacyMajeranekStage();
        CreateMissingQuestObjects();
        EnsureArrays();
        ConfigureQuestObjects();
    }

    private void OnEnable()
    {
        InkDialogController.dialogLineChanged += HandleDialogLineChanged;
    }

    private void OnDisable()
    {
        InkDialogController.dialogLineChanged -= HandleDialogLineChanged;
    }

    private void Start()
    {
        DisableAllQuestObjects();
        SyncStageActivationFromProgress();
    }

    private void Update()
    {
        stateCheckTimer += Time.deltaTime;
        if (stateCheckTimer < stateCheckInterval)
            return;

        stateCheckTimer = 0f;
        RefreshVisibilityMemory();
        CompleteCollectedStagesIfNeeded();
    }

    private void HandleDialogLineChanged(string line, string speaker)
    {
        if (dialogController == null || dialogController.dialogId != npcId)
            return;

        if (InkVariableTransfer.ReadVariableBool(npcId, QuestCompletedVariableName))
            return;

        int collectedCount = GetCollectedCount();
        if (collectedCount < 0 || collectedCount >= stages.Length)
            return;

        QuestStage currentStage = stages[collectedCount];
        if (currentStage == null || string.IsNullOrWhiteSpace(currentStage.activationLine))
            return;

        if (!IsMatchingLine(line, currentStage.activationLine))
            return;

        InkVariableTransfer.WriteVariableBool(npcId, QuestStartedVariableName, true);
        ActivateStage(collectedCount);
    }

    private void CompleteCollectedStagesIfNeeded()
    {
        int collectedCount = GetCollectedCount();
        PlayerInventory inventory = PlayerInventory.Instance ?? FindObjectOfType<PlayerInventory>();

        for (int i = 0; i < stages.Length; i++)
        {
            if (i < collectedCount)
                continue;

            QuestStage stage = stages[i];
            if (stage == null)
                continue;

            bool collectedFromVisibility = stage.questObject != null && wasVisible[i] && !IsVisible(stage.questObject);
            bool collectedFromInventory = stage.questObject == null &&
                                          inventory != null &&
                                          !string.IsNullOrWhiteSpace(stage.inventoryItemName) &&
                                          inventory.HasItem(stage.inventoryItemName);

            if (!collectedFromVisibility && !collectedFromInventory)
                continue;

            int newCollectedCount = i + 1;
            InkVariableTransfer.WriteVariableInt(npcId, ProgressVariableName, newCollectedCount);
            Log($"Zebrano etap '{stage.stageLabel}'. Progress = {newCollectedCount}.");

            if (stage.questObject != null && IsVisible(stage.questObject))
                SetQuestObjectActive(stage.questObject, false);

            if (dialogController != null && dialogController.dialogId == npcId)
                dialogController.SetInkVariable(ProgressVariableName, newCollectedCount);

            if (newCollectedCount >= stages.Length)
            {
                InkVariableTransfer.WriteVariableBool(npcId, QuestCompletedVariableName, true);
                if (dialogController != null && dialogController.dialogId == npcId)
                    dialogController.SetInkVariable(QuestCompletedVariableName, true);
            }

            break;
        }
    }

    private void ActivateStage(int stageIndex)
    {
        if (stageIndex < 0 || stageIndex >= stages.Length)
            return;

        QuestStage stage = stages[stageIndex];
        if (stage == null)
            return;

        if (stage.questObject == null)
        {
            Debug.LogWarning($"[PainKillerUltimate] Brak questObject dla etapu '{stage.stageLabel}'.");
            return;
        }

        SetQuestObjectActive(stage.questObject, true);
        stageActivated[stageIndex] = true;
        wasVisible[stageIndex] = IsVisible(stage.questObject);
        Log($"Aktywowano etap '{stage.stageLabel}'.");
    }

    private void ConfigureQuestObjects()
    {
        for (int i = 0; i < stages.Length; i++)
        {
            QuestStage stage = stages[i];
            if (stage == null || stage.questObject == null)
                continue;

            Pickable pickable = stage.questObject.GetComponent<Pickable>();
            if (pickable == null)
                pickable = stage.questObject.AddComponent<Pickable>();

            EnsureInteractableCollider(stage.questObject);
            pickable.ConfigureRuntimePickup(stage.inventoryItemName, stage.actionDescription, false, true);
            pickable.enabled = true;
        }
    }

    private void CreateMissingQuestObjects()
    {
        for (int i = 0; i < stages.Length; i++)
        {
            QuestStage stage = stages[i];
            if (stage == null || stage.questObject != null || stage.questPrefab == null)
                continue;

            Vector3 spawnPosition = stage.spawnRelativeToNpc
                ? transform.TransformPoint(stage.spawnOffset)
                : stage.spawnOffset;

            Quaternion spawnRotation = stage.spawnRelativeToNpc
                ? transform.rotation * Quaternion.Euler(stage.spawnEulerAngles)
                : Quaternion.Euler(stage.spawnEulerAngles);

            GameObject spawnedObject = Instantiate(stage.questPrefab, spawnPosition, spawnRotation);
            spawnedObject.name = string.IsNullOrWhiteSpace(stage.inventoryItemName)
                ? stage.questPrefab.name
                : $"{stage.inventoryItemName}_Quest";

            spawnedObject.transform.localScale = stage.spawnScale;
            stage.questObject = spawnedObject;
            Log($"Utworzono runtime obiekt dla etapu '{stage.stageLabel}'.");
        }
    }

    private void UpgradeLegacyMajeranekStage()
    {
        if (stages == null)
            return;

        for (int i = 0; i < stages.Length; i++)
        {
            QuestStage stage = stages[i];
            if (stage == null)
                continue;

            bool isLegacyPainkillersStage =
                string.Equals(stage.stageLabel, LegacyPainkillersStageLabel, System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(stage.inventoryItemName, LegacyPainkillersInventoryItem, System.StringComparison.OrdinalIgnoreCase) ||
                string.Equals(stage.activationLine, LegacyPainkillersActivationLine, System.StringComparison.OrdinalIgnoreCase);

            if (!isLegacyPainkillersStage)
                continue;

            stage.stageLabel = MajeranekStageLabel;
            stage.activationLine = MajeranekActivationLine;
            stage.inventoryItemName = MajeranekInventoryItem;
            Log("Zaktualizowano stary etap 'Leki przeciwbolowe' do 'Paczka Majeranku'.");
        }
    }

    private void DisableAllQuestObjects()
    {
        for (int i = 0; i < stages.Length; i++)
        {
            QuestStage stage = stages[i];
            if (stage?.questObject == null)
                continue;

            SetQuestObjectActive(stage.questObject, false);
            wasVisible[i] = false;
            stageActivated[i] = false;
        }
    }

    private void SyncStageActivationFromProgress()
    {
        int collectedCount = GetCollectedCount();
        bool questStarted = InkVariableTransfer.ReadVariableBool(npcId, QuestStartedVariableName);
        bool questCompleted = InkVariableTransfer.ReadVariableBool(npcId, QuestCompletedVariableName);

        for (int i = 0; i < stages.Length; i++)
        {
            QuestStage stage = stages[i];
            if (stage?.questObject == null)
                continue;

            bool shouldBeActive =
                !questCompleted &&
                questStarted &&
                i == collectedCount &&
                collectedCount < stages.Length;

            SetQuestObjectActive(stage.questObject, shouldBeActive);
            stageActivated[i] = shouldBeActive;
            wasVisible[i] = shouldBeActive && IsVisible(stage.questObject);
        }

        if (questStarted && !questCompleted && collectedCount < stages.Length)
            Log($"Przywrocono aktywny etap '{stages[collectedCount].stageLabel}' po starcie sceny.");
    }

    private int GetCollectedCount()
    {
        return Mathf.Clamp(InkVariableTransfer.ReadVariableInt(npcId, ProgressVariableName), 0, stages.Length);
    }

    private void RefreshVisibilityMemory()
    {
        for (int i = 0; i < stages.Length; i++)
        {
            QuestStage stage = stages[i];
            if (stage?.questObject == null)
                continue;

            if (IsVisible(stage.questObject))
                wasVisible[i] = true;
        }
    }

    private static bool IsMatchingLine(string line, string expectedLine)
    {
        if (string.IsNullOrWhiteSpace(line) || string.IsNullOrWhiteSpace(expectedLine))
            return false;

        string normalizedLine = line.Trim().ToLowerInvariant();
        string normalizedExpected = expectedLine.Trim().ToLowerInvariant();

        if (normalizedLine == normalizedExpected)
            return true;

        bool isMajeranekLine = normalizedLine.Contains("majer") && normalizedLine.Contains("bol");
        bool isExpectedMajeranek = normalizedExpected.Contains("majer") || normalizedExpected.Contains("przeciwbol");
        return isMajeranekLine && isExpectedMajeranek;
    }

    private static bool IsVisible(GameObject targetObject)
    {
        return targetObject != null && targetObject.activeSelf && targetObject.activeInHierarchy;
    }

    private static void EnsureInteractableCollider(GameObject targetObject)
    {
        if (targetObject == null || targetObject.GetComponent<Collider>() != null)
            return;

        Renderer[] renderers = targetObject.GetComponentsInChildren<Renderer>(true);
        if (renderers == null || renderers.Length == 0)
            return;

        Bounds bounds = renderers[0].bounds;
        for (int i = 1; i < renderers.Length; i++)
            bounds.Encapsulate(renderers[i].bounds);

        BoxCollider collider = targetObject.AddComponent<BoxCollider>();
        collider.center = targetObject.transform.InverseTransformPoint(bounds.center);

        Vector3 lossyScale = targetObject.transform.lossyScale;
        collider.size = new Vector3(
            SafeDivide(bounds.size.x, lossyScale.x),
            SafeDivide(bounds.size.y, lossyScale.y),
            SafeDivide(bounds.size.z, lossyScale.z));
    }

    private static void SetQuestObjectActive(GameObject targetObject, bool isActive)
    {
        if (targetObject == null)
            return;

        if (isActive)
            ActivateParentChain(targetObject.transform);

        StatefulObject stateful = targetObject.GetComponent<StatefulObject>();
        if (stateful != null && GameStateManager.Instance != null)
            GameStateManager.Instance.SetState(stateful.ID, isActive);

        targetObject.SetActive(isActive);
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

    private static float SafeDivide(float value, float divisor)
    {
        return Mathf.Approximately(divisor, 0f) ? value : value / divisor;
    }

    private void EnsureArrays()
    {
        int length = stages != null ? stages.Length : 0;
        wasVisible = new bool[length];
        stageActivated = new bool[length];
    }

    private void Log(string message)
    {
        if (verboseLogging)
            Debug.Log($"[PainKillerUltimate] {message}");
    }
}
