using UnityEngine;

/// <summary>
/// Wlacza wskazane obiekty swiec po odpowiedniej linii dialogu Daniela.
/// </summary>
public class CandleTakerUltimateSystem : MonoBehaviour
{
    private const string DanielNpcId = "npc_6";
    private const string PlacementLine = "ok, mamy swiece. rozloz je na dole.";
    private const string RitualStageVariableName = "daniel_ritual_stage";
    private const int RitualStageReadyToLight = 2;

    [Header("Quest Candles")]
    public GameObject candleObject1;
    public GameObject candleObject2;
    public GameObject candleObject3;

    [Header("Placement Objects")]
    public GameObject placementObject1;
    public GameObject placementObject2;
    public GameObject placementObject3;

    [Header("Placed Result Objects")]
    public GameObject placedResultObject1;
    public GameObject placedResultObject2;
    public GameObject placedResultObject3;

    [Header("Dialog Trigger")]
    [SerializeField] private InkDialogController dialogController;
    [SerializeField] private bool activateOnlyOnce = true;
    [SerializeField] private bool disableCandlesOnStart = true;
    [SerializeField] private float placementCheckInterval = 0.2f;
    [SerializeField] private bool verboseLogging = false;

    private bool hasActivated = false;
    private bool hasActivatedPlacementObjects = false;
    private bool hasActivatedPlacedResultObject1 = false;
    private bool hasActivatedPlacedResultObject2 = false;
    private bool hasActivatedPlacedResultObject3 = false;
    private bool hasMarkedReadyToLightStage = false;
    private bool wasPlacementObject1Visible = false;
    private bool wasPlacementObject2Visible = false;
    private bool wasPlacementObject3Visible = false;
    private float placementCheckTimer = 0f;

    private void Awake()
    {
        if (dialogController == null)
            dialogController = FindObjectOfType<InkDialogController>(true);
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
        if (!disableCandlesOnStart)
            return;

        SetCandleActive(candleObject1, false);
        SetCandleActive(candleObject2, false);
        SetCandleActive(candleObject3, false);
        SetCandleActive(placementObject1, false);
        SetCandleActive(placementObject2, false);
        SetCandleActive(placementObject3, false);
        SetCandleActive(placedResultObject1, false);
        SetCandleActive(placedResultObject2, false);
        SetCandleActive(placedResultObject3, false);
    }

    private void Update()
    {
        placementCheckTimer += Time.deltaTime;
        if (placementCheckTimer < placementCheckInterval)
            return;

        placementCheckTimer = 0f;
        RefreshPlacementVisibilityState();
        RefreshPlacedResultObjects();
        CompletePlacementStageIfNeeded();
    }

    public void ActivateCandles()
    {
        if (activateOnlyOnce && hasActivated)
            return;

        SetCandleActive(candleObject1, true);
        SetCandleActive(candleObject2, true);
        SetCandleActive(candleObject3, true);
        hasActivated = true;

        Log("Wlaczono obiekty swiec.");
    }

    public void ActivatePlacementObjects()
    {
        if (activateOnlyOnce && hasActivatedPlacementObjects)
            return;

        SetCandleActive(placementObject1, true);
        SetCandleActive(placementObject2, true);
        SetCandleActive(placementObject3, true);
        hasActivatedPlacementObjects = true;
        wasPlacementObject1Visible = IsVisible(placementObject1);
        wasPlacementObject2Visible = IsVisible(placementObject2);
        wasPlacementObject3Visible = IsVisible(placementObject3);

        Log("Wlaczono obiekty do rozkladania swiec.");
    }

    private void HandleDialogLineChanged(string line, string speaker)
    {
        if (dialogController == null)
            dialogController = FindObjectOfType<InkDialogController>(true);

        if (dialogController == null || dialogController.dialogId != DanielNpcId)
            return;

        if ((!activateOnlyOnce || !hasActivated) && IsQuestLine(line))
        {
            Log($"Wykryto linie questa Daniela od mowcy '{speaker}'.");
            ActivateCandles();
        }

        if ((!activateOnlyOnce || !hasActivatedPlacementObjects) && IsPlacementLine(line))
        {
            Log($"Wykryto linie rozkladania swiec od mowcy '{speaker}'.");
            ActivatePlacementObjects();
        }
    }

    private bool IsQuestLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return false;

        string normalizedLine = line.ToLowerInvariant();
        return normalizedLine.Contains("swiec")
            && (normalizedLine.Contains("porozrzucane po mapie") || normalizedLine.Contains("mamy ich obecnie"));
    }

    private bool IsPlacementLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return false;

        string normalizedLine = line.ToLowerInvariant();
        return normalizedLine == PlacementLine;
    }

    private void RefreshPlacedResultObjects()
    {
        TryActivatePlacedResultObject(
            ref hasActivatedPlacedResultObject1,
            placedResultObject1,
            placementObject1,
            ref wasPlacementObject1Visible);

        TryActivatePlacedResultObject(
            ref hasActivatedPlacedResultObject2,
            placedResultObject2,
            placementObject2,
            ref wasPlacementObject2Visible);

        TryActivatePlacedResultObject(
            ref hasActivatedPlacedResultObject3,
            placedResultObject3,
            placementObject3,
            ref wasPlacementObject3Visible);
    }

    private void TryActivatePlacedResultObject(
        ref bool hasActivatedObject,
        GameObject targetObject,
        GameObject placementObject,
        ref bool wasPlacementVisible)
    {
        if (hasActivatedObject || targetObject == null)
            return;

        bool isPlacementVisible = IsVisible(placementObject);
        if (!wasPlacementVisible || isPlacementVisible)
            return;

        SetCandleActive(targetObject, true);
        hasActivatedObject = true;
        string placementObjectLabel = placementObject != null ? placementObject.name : "zniszczony placement object";
        Log($"Wlaczono obiekt '{targetObject.name}' po zniknieciu '{placementObjectLabel}'.");
    }

    private void RefreshPlacementVisibilityState()
    {
        UpdatePlacementVisibility(placementObject1, ref wasPlacementObject1Visible, hasActivatedPlacedResultObject1);
        UpdatePlacementVisibility(placementObject2, ref wasPlacementObject2Visible, hasActivatedPlacedResultObject2);
        UpdatePlacementVisibility(placementObject3, ref wasPlacementObject3Visible, hasActivatedPlacedResultObject3);
    }

    private void UpdatePlacementVisibility(GameObject placementObject, ref bool wasVisible, bool resultAlreadyActivated)
    {
        if (resultAlreadyActivated)
            return;

        if (IsVisible(placementObject))
            wasVisible = true;
    }

    private bool IsVisible(GameObject targetObject)
    {
        return targetObject != null && targetObject.activeSelf && targetObject.activeInHierarchy;
    }

    private void CompletePlacementStageIfNeeded()
    {
        if (hasMarkedReadyToLightStage)
            return;

        if (!hasActivatedPlacedResultObject1 || !hasActivatedPlacedResultObject2 || !hasActivatedPlacedResultObject3)
            return;

        InkVariableTransfer.WriteVariableInt(DanielNpcId, RitualStageVariableName, RitualStageReadyToLight);

        if (dialogController != null && dialogController.dialogId == DanielNpcId)
            dialogController.SetInkVariable(RitualStageVariableName, RitualStageReadyToLight);

        hasMarkedReadyToLightStage = true;
        Log("Ustawiono daniel_ritual_stage = 2 po rozlozeniu wszystkich swiec.");
    }

    private void SetCandleActive(GameObject candleObject, bool isActive)
    {
        if (candleObject == null)
            return;

        if (isActive)
            ActivateParentChain(candleObject.transform);

        candleObject.SetActive(isActive);

        Log($"{candleObject.name}: activeSelf={candleObject.activeSelf}, activeInHierarchy={candleObject.activeInHierarchy}");
    }

    private void ActivateParentChain(Transform target)
    {
        Transform current = target;
        while (current != null)
        {
            if (!current.gameObject.activeSelf)
                current.gameObject.SetActive(true);

            current = current.parent;
        }
    }

    private void Log(string message)
    {
        if (verboseLogging)
            Debug.Log($"[CandleTakerUltimateSystem] {message}");
    }
}
