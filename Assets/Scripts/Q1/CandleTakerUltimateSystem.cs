using UnityEngine;

/// <summary>
/// Wlacza wskazane obiekty swiec po odpowiedniej linii dialogu Daniela.
/// </summary>
public class CandleTakerUltimateSystem : MonoBehaviour
{
    private const string DanielNpcId = "npc_6";
    private const string KarolNpcId = "npc_7";
    private const string PlacementLine = "ok, mamy swiece. rozloz je na dole.";
    private const string IgniteLine = "zapalaj czas na show!";
    private const string RitualStageVariableName = "daniel_ritual_stage";
    private const int RitualStageReadyToLight = 2;
    private const string KarolShowtimePlayedVariableName = "karol_showtime_played";
    private const string PentagramReadyVariableName = "pentagram_ready";
    private const string PentagramTalkUnlockedVariableName = "pentagram_talk_unlocked";

    [Header("Quest Candles")]
    public GameObject candleObject1;
    public GameObject candleObject2;
    public GameObject candleObject3;
    public GameObject candleObject4;
    public GameObject candleObject5;

    [Header("Placement Objects")]
    public GameObject placementObject1;
    public GameObject placementObject2;
    public GameObject placementObject3;
    public GameObject placementObject4;
    public GameObject placementObject5;

    [Header("Placed Result Objects")]
    public GameObject placedResultObject1;
    public GameObject placedResultObject2;
    public GameObject placedResultObject3;
    public GameObject placedResultObject4;
    public GameObject placedResultObject5;

    [Header("Lit Result Objects")]
    public GameObject litResultObject1;
    public GameObject litResultObject2;
    public GameObject litResultObject3;
    public GameObject litResultObject4;
    public GameObject litResultObject5;

    [Header("Pentagram")]
    [SerializeField] private GameObject pentagramObject;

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
    private bool hasActivatedPlacedResultObject4 = false;
    private bool hasActivatedPlacedResultObject5 = false;
    private bool hasActivatedLitResultObject1 = false;
    private bool hasActivatedLitResultObject2 = false;
    private bool hasActivatedLitResultObject3 = false;
    private bool hasActivatedLitResultObject4 = false;
    private bool hasActivatedLitResultObject5 = false;
    private bool hasMarkedReadyToLightStage = false;
    private bool hasUnlockedIgnition = false;
    private bool hasActivatedPentagram = false;
    private bool wasPlacementObject1Visible = false;
    private bool wasPlacementObject2Visible = false;
    private bool wasPlacementObject3Visible = false;
    private bool wasPlacementObject4Visible = false;
    private bool wasPlacementObject5Visible = false;
    private bool wasPlacedResultObject1Visible = false;
    private bool wasPlacedResultObject2Visible = false;
    private bool wasPlacedResultObject3Visible = false;
    private bool wasPlacedResultObject4Visible = false;
    private bool wasPlacedResultObject5Visible = false;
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
        if (pentagramObject == null)
            pentagramObject = GameObject.Find("pentagram");

        InkVariableTransfer.WriteGlobalVariableBool(PentagramReadyVariableName, false);
        InkVariableTransfer.WriteGlobalVariableBool(PentagramTalkUnlockedVariableName, false);
        InkVariableTransfer.WriteVariableBool(DanielNpcId, PentagramReadyVariableName, false);
        InkVariableTransfer.WriteVariableBool(KarolNpcId, PentagramReadyVariableName, false);

        if (!disableCandlesOnStart)
            return;

        SetCandleActive(candleObject1, false);
        SetCandleActive(candleObject2, false);
        SetCandleActive(candleObject3, false);
        SetCandleActive(candleObject4, false);
        SetCandleActive(candleObject5, false);
        SetCandleActive(placementObject1, false);
        SetCandleActive(placementObject2, false);
        SetCandleActive(placementObject3, false);
        SetCandleActive(placementObject4, false);
        SetCandleActive(placementObject5, false);
        SetCandleActive(placedResultObject1, false);
        SetCandleActive(placedResultObject2, false);
        SetCandleActive(placedResultObject3, false);
        SetCandleActive(placedResultObject4, false);
        SetCandleActive(placedResultObject5, false);
        SetCandleActive(litResultObject1, false);
        SetCandleActive(litResultObject2, false);
        SetCandleActive(litResultObject3, false);
        SetCandleActive(litResultObject4, false);
        SetCandleActive(litResultObject5, false);
        SetCandleActive(pentagramObject, false);
    }

    private void Update()
    {
        if (!hasUnlockedIgnition && InkVariableTransfer.ReadVariableBool(KarolNpcId, KarolShowtimePlayedVariableName))
            UnlockIgnition();

        placementCheckTimer += Time.deltaTime;
        if (placementCheckTimer < placementCheckInterval)
            return;

        placementCheckTimer = 0f;
        RefreshPlacementVisibilityState();
        RefreshPlacedResultObjects();
        RefreshLitResultObjects();
        CompletePlacementStageIfNeeded();
        ActivatePentagramIfNeeded();
    }

    public void ActivateCandles()
    {
        if (activateOnlyOnce && hasActivated)
            return;

        SetCandleActive(candleObject1, true);
        SetCandleActive(candleObject2, true);
        SetCandleActive(candleObject3, true);
        SetCandleActive(candleObject4, true);
        SetCandleActive(candleObject5, true);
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
        SetCandleActive(placementObject4, true);
        SetCandleActive(placementObject5, true);
        hasActivatedPlacementObjects = true;
        wasPlacementObject1Visible = IsVisible(placementObject1);
        wasPlacementObject2Visible = IsVisible(placementObject2);
        wasPlacementObject3Visible = IsVisible(placementObject3);
        wasPlacementObject4Visible = IsVisible(placementObject4);
        wasPlacementObject5Visible = IsVisible(placementObject5);

        Log("Wlaczono obiekty do rozkladania swiec.");
    }

    public void UnlockIgnition()
    {
        if (hasUnlockedIgnition)
            return;

        PrepareIgnitePickable(placedResultObject1);
        PrepareIgnitePickable(placedResultObject2);
        PrepareIgnitePickable(placedResultObject3);
        PrepareIgnitePickable(placedResultObject4);
        PrepareIgnitePickable(placedResultObject5);

        wasPlacedResultObject1Visible = IsVisible(placedResultObject1);
        wasPlacedResultObject2Visible = IsVisible(placedResultObject2);
        wasPlacedResultObject3Visible = IsVisible(placedResultObject3);
        wasPlacedResultObject4Visible = IsVisible(placedResultObject4);
        wasPlacedResultObject5Visible = IsVisible(placedResultObject5);
        hasUnlockedIgnition = true;

        Log("Odblokowano zapalanie rozlozonych swiec.");
    }

    private void HandleDialogLineChanged(string line, string speaker)
    {
        if (dialogController == null)
            dialogController = FindObjectOfType<InkDialogController>(true);

        if (dialogController == null)
            return;

        if (dialogController.dialogId == DanielNpcId && (!activateOnlyOnce || !hasActivated) && IsQuestLine(line))
        {
            Log($"Wykryto linie questa Daniela od mowcy '{speaker}'.");
            ActivateCandles();
        }

        if (dialogController.dialogId == DanielNpcId && (!activateOnlyOnce || !hasActivatedPlacementObjects) && IsPlacementLine(line))
        {
            Log($"Wykryto linie rozkladania swiec od mowcy '{speaker}'.");
            ActivatePlacementObjects();
        }

        if (dialogController.dialogId == KarolNpcId && IsIgniteLine(line))
        {
            Log($"Wykryto linie zapalania swiec od mowcy '{speaker}'.");
            UnlockIgnition();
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

    private bool IsIgniteLine(string line)
    {
        if (string.IsNullOrWhiteSpace(line))
            return false;

        string normalizedLine = line.ToLowerInvariant();
        return normalizedLine == IgniteLine;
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

        TryActivatePlacedResultObject(
            ref hasActivatedPlacedResultObject4,
            placedResultObject4,
            placementObject4,
            ref wasPlacementObject4Visible);

        TryActivatePlacedResultObject(
            ref hasActivatedPlacedResultObject5,
            placedResultObject5,
            placementObject5,
            ref wasPlacementObject5Visible);
    }

    private void RefreshLitResultObjects()
    {
        if (!hasUnlockedIgnition)
            return;

        TryActivateLitResultObject(
            ref hasActivatedLitResultObject1,
            litResultObject1,
            placedResultObject1,
            ref wasPlacedResultObject1Visible);

        TryActivateLitResultObject(
            ref hasActivatedLitResultObject2,
            litResultObject2,
            placedResultObject2,
            ref wasPlacedResultObject2Visible);

        TryActivateLitResultObject(
            ref hasActivatedLitResultObject3,
            litResultObject3,
            placedResultObject3,
            ref wasPlacedResultObject3Visible);

        TryActivateLitResultObject(
            ref hasActivatedLitResultObject4,
            litResultObject4,
            placedResultObject4,
            ref wasPlacedResultObject4Visible);

        TryActivateLitResultObject(
            ref hasActivatedLitResultObject5,
            litResultObject5,
            placedResultObject5,
            ref wasPlacedResultObject5Visible);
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

    private void TryActivateLitResultObject(
        ref bool hasActivatedObject,
        GameObject litObject,
        GameObject unlitObject,
        ref bool wasUnlitVisible)
    {
        if (hasActivatedObject || litObject == null)
            return;

        bool isUnlitVisible = IsVisible(unlitObject);
        if (!wasUnlitVisible || isUnlitVisible)
            return;

        SetCandleActive(litObject, true);
        hasActivatedObject = true;
        string unlitObjectLabel = unlitObject != null ? unlitObject.name : "zniszczona swieca";
        Log($"Wlaczono zapalona swiece '{litObject.name}' po zniknieciu '{unlitObjectLabel}'.");
    }

    private void RefreshPlacementVisibilityState()
    {
        UpdatePlacementVisibility(placementObject1, ref wasPlacementObject1Visible, hasActivatedPlacedResultObject1);
        UpdatePlacementVisibility(placementObject2, ref wasPlacementObject2Visible, hasActivatedPlacedResultObject2);
        UpdatePlacementVisibility(placementObject3, ref wasPlacementObject3Visible, hasActivatedPlacedResultObject3);
        UpdatePlacementVisibility(placementObject4, ref wasPlacementObject4Visible, hasActivatedPlacedResultObject4);
        UpdatePlacementVisibility(placementObject5, ref wasPlacementObject5Visible, hasActivatedPlacedResultObject5);

        UpdatePlacementVisibility(placedResultObject1, ref wasPlacedResultObject1Visible, hasActivatedLitResultObject1);
        UpdatePlacementVisibility(placedResultObject2, ref wasPlacedResultObject2Visible, hasActivatedLitResultObject2);
        UpdatePlacementVisibility(placedResultObject3, ref wasPlacedResultObject3Visible, hasActivatedLitResultObject3);
        UpdatePlacementVisibility(placedResultObject4, ref wasPlacedResultObject4Visible, hasActivatedLitResultObject4);
        UpdatePlacementVisibility(placedResultObject5, ref wasPlacedResultObject5Visible, hasActivatedLitResultObject5);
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

        if (!hasActivatedPlacedResultObject1 || !hasActivatedPlacedResultObject2 || !hasActivatedPlacedResultObject3 || !hasActivatedPlacedResultObject4 || !hasActivatedPlacedResultObject5)
            return;

        InkVariableTransfer.WriteVariableInt(DanielNpcId, RitualStageVariableName, RitualStageReadyToLight);

        if (dialogController != null && dialogController.dialogId == DanielNpcId)
            dialogController.SetInkVariable(RitualStageVariableName, RitualStageReadyToLight);

        hasMarkedReadyToLightStage = true;
        Log("Ustawiono daniel_ritual_stage = 2 po rozlozeniu wszystkich swiec.");
    }

    private void ActivatePentagramIfNeeded()
    {
        if (hasActivatedPentagram)
            return;

        if (!hasActivatedLitResultObject1 || !hasActivatedLitResultObject2 || !hasActivatedLitResultObject3 || !hasActivatedLitResultObject4 || !hasActivatedLitResultObject5)
            return;

        if (pentagramObject == null)
            pentagramObject = GameObject.Find("pentagram");

        if (pentagramObject == null)
            return;

        SetCandleActive(pentagramObject, true);
        pentagra pentagramScript = pentagramObject.GetComponent<pentagra>();
        if (pentagramScript != null)
            pentagramScript.enabled = false;

        InkVariableTransfer.WriteGlobalVariableBool(PentagramReadyVariableName, true);
        InkVariableTransfer.WriteGlobalVariableBool(PentagramTalkUnlockedVariableName, false);
        InkVariableTransfer.WriteVariableBool(DanielNpcId, PentagramReadyVariableName, true);
        InkVariableTransfer.WriteVariableBool(KarolNpcId, PentagramReadyVariableName, true);
        hasActivatedPentagram = true;
        Log("Wlaczono obiekt pentagram po zapaleniu wszystkich swiec.");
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

    private void PrepareIgnitePickable(GameObject placedObject)
    {
        if (placedObject == null)
            return;

        Pickable pickable = placedObject.GetComponent<Pickable>();
        if (pickable == null)
            pickable = placedObject.AddComponent<Pickable>();

        pickable.ConfigureRuntimePickup("Swiece", "by zapalic", true, false);
        pickable.enabled = true;
    }

    private void Log(string message)
    {
        if (verboseLogging)
            Debug.Log($"[CandleTakerUltimateSystem] {message}");
    }
}
