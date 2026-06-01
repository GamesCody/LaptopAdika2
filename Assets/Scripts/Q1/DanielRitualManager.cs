using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

public class DanielRitualManager : MonoBehaviour
{
    private const string SceneName = "Game";
    private const string DanielNpcId = "npc_6";
    private const string DanielMoveVariableName = "daniel_should_move";
    private const string RitualStageVariableName = "daniel_ritual_stage";
    private const string RitualIntroSeenVariableName = "daniel_ritual_intro_seen";
    private const int RitualStageInactive = 0;
    private const int RitualStagePlaceCandles = 1;
    private const int RitualStageReadyToLight = 2;
    private const float TargetReachedDistance = 0.45f;

    private static bool bootstrapRegistered = false;

    [Header("Scene References")]
    [SerializeField] private Transform danielTransform;
    [SerializeField] private Transform danielMoveTarget;
    [SerializeField] private Transform ritualAnchorOverride;

    [Header("Candle Prefabs")]
    [SerializeField] private GameObject previewCandlePrefab;
    [SerializeField] private GameObject placedCandlePrefab;

    private readonly List<SpotRuntime> spots = new List<SpotRuntime>();
    private readonly Vector3[] spotOffsets =
    {
        new Vector3(0f, 0.02f, -1.45f),
        new Vector3(1.2f, 0.02f, 0.78f),
        new Vector3(-1.2f, 0.02f, 0.78f)
    };

    private GameObject danielObject;
    private CharacterActionRunner danielRunner;
    private Transform danielTarget;
    private Transform ritualAnchor;
    private bool initialized = false;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetBootstrap()
    {
        SceneManager.sceneLoaded -= HandleSceneLoaded;
        bootstrapRegistered = false;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void RegisterBootstrap()
    {
        if (bootstrapRegistered)
            return;

        SceneManager.sceneLoaded += HandleSceneLoaded;
        bootstrapRegistered = true;
        TryCreateForActiveScene();
    }

    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        TryCreateForScene(scene);
    }

    private static void TryCreateForActiveScene()
    {
        TryCreateForScene(SceneManager.GetActiveScene());
    }

    private static void TryCreateForScene(Scene scene)
    {
        if (scene.name != SceneName)
            return;

        if (FindObjectOfType<DanielRitualManager>() != null)
            return;

        GameObject managerObject = new GameObject(nameof(DanielRitualManager));
        managerObject.AddComponent<DanielRitualManager>();
    }

    private void Start()
    {
        if (SceneManager.GetActiveScene().name != SceneName)
        {
            Destroy(gameObject);
            return;
        }

        initialized = TryResolveSceneReferences();
        if (!initialized)
            Debug.LogWarning("[DanielRitualManager] Nie udalo sie znalezc Daniela, DanielSpaun lub pentagramu. Faza rytualu nie zostala uruchomiona.");
    }

    private void Update()
    {
        if (!initialized)
            return;

        if (GetRitualStage() == RitualStageInactive && ShouldAdvanceToPlacementStage())
        {
            SetRitualStage(RitualStagePlaceCandles);
            InkVariableTransfer.WriteVariableBool(DanielNpcId, DanielMoveVariableName, false);
            Debug.Log("[DanielRitualManager] Daniel dotarl do miejsca rytualu. Odblokowano nowy etap questa.");
        }

        RefreshSpotState();
    }

    public bool CanPlaceCandle(int spotIndex)
    {
        if (!initialized)
            return false;

        if (GetRitualStage() != RitualStagePlaceCandles || !HasRitualIntroBeenSeen())
            return false;

        if (spotIndex < 0 || spotIndex >= spots.Count)
            return false;

        return !IsSpotPlaced(spotIndex);
    }

    public void PlaceCandle(int spotIndex)
    {
        if (!CanPlaceCandle(spotIndex))
            return;

        SetSpotPlaced(spotIndex, true);
        RefreshSpotState();

        if (AreAllSpotsPlaced())
        {
            SetRitualStage(RitualStageReadyToLight);
            Debug.Log("[DanielRitualManager] Wszystkie swiece zostaly rozlozone. Daniel ma nowa kwestie o zapaleniu swiec.");
        }
    }

    private bool TryResolveSceneReferences()
    {
        danielTarget = danielMoveTarget != null ? danielMoveTarget : GameObject.Find("DanielSpaun")?.transform;
        ritualAnchor = ritualAnchorOverride != null ? ritualAnchorOverride : transform;

        if (ritualAnchor == null || string.IsNullOrWhiteSpace(ritualAnchor.name))
            ritualAnchor = GameObject.Find("pentagram")?.transform;

        if (danielTransform == null)
            danielTransform = GameObject.Find("Daniel")?.transform;

        danielObject = danielTransform != null ? danielTransform.gameObject : null;

        if (danielObject == null || danielTarget == null || ritualAnchor == null)
            return false;

        danielRunner = danielObject.GetComponent<CharacterActionRunner>();
        CreatePlacementSpots();
        RefreshSpotState();
        return true;
    }

    private bool ShouldAdvanceToPlacementStage()
    {
        if (!InkVariableTransfer.ReadVariableBool(DanielNpcId, DanielMoveVariableName))
            return false;

        if (danielObject == null || danielTarget == null)
            return false;

        if (danielRunner != null && danielRunner.IsMoving)
            return false;

        Vector3 currentPosition = danielObject.transform.position;
        Vector3 targetPosition = danielTarget.position;
        currentPosition.y = 0f;
        targetPosition.y = 0f;

        return Vector3.Distance(currentPosition, targetPosition) <= TargetReachedDistance;
    }

    private void CreatePlacementSpots()
    {
        if (spots.Count > 0 || ritualAnchor == null)
            return;

        for (int i = 0; i < spotOffsets.Length; i++)
        {
            GameObject spotRoot = new GameObject($"DanielRitualSpot_{i + 1}");
            spotRoot.transform.position = ritualAnchor.TransformPoint(spotOffsets[i]);
            spotRoot.transform.rotation = Quaternion.identity;

            SphereCollider collider = spotRoot.AddComponent<SphereCollider>();
            collider.radius = 0.6f;

            GameObject previewVisual = CreateSpotVisual(
                spotRoot.transform,
                previewCandlePrefab,
                "PreviewCandle",
                new Color(0.2f, 0.9f, 0.35f),
                new Color(0.7f, 1f, 0.7f),
                0.72f);

            GameObject placedVisual = CreateSpotVisual(
                spotRoot.transform,
                placedCandlePrefab,
                "PlacedCandle",
                new Color(0.95f, 0.88f, 0.68f),
                new Color(1f, 0.55f, 0.1f),
                1f);

            DanielRitualPlacementSpot spotComponent = spotRoot.AddComponent<DanielRitualPlacementSpot>();
            spotComponent.Initialize(this, i, previewVisual, placedVisual);

            spots.Add(new SpotRuntime
            {
                rootObject = spotRoot,
                previewVisual = previewVisual,
                placedVisual = placedVisual,
                spotComponent = spotComponent
            });
        }
    }

    private GameObject CreateSpotVisual(
        Transform parent,
        GameObject prefab,
        string fallbackName,
        Color bodyColor,
        Color flameColor,
        float bodyScaleMultiplier)
    {
        GameObject visual = prefab != null
            ? Instantiate(prefab, parent)
            : CreateCandleVisual(fallbackName, bodyColor, flameColor, bodyScaleMultiplier);

        if (visual.transform.parent != parent)
            visual.transform.SetParent(parent, false);

        visual.transform.localPosition = Vector3.zero;
        visual.transform.localRotation = Quaternion.identity;

        return visual;
    }

    private GameObject CreateCandleVisual(string visualName, Color bodyColor, Color flameColor, float bodyScaleMultiplier)
    {
        GameObject visualRoot = new GameObject(visualName);

        GameObject body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        body.name = "Body";
        body.transform.SetParent(visualRoot.transform, false);
        body.transform.localScale = new Vector3(0.18f * bodyScaleMultiplier, 0.28f, 0.18f * bodyScaleMultiplier);
        body.transform.localPosition = new Vector3(0f, 0.28f, 0f);
        Destroy(body.GetComponent<Collider>());
        ApplyColor(body, bodyColor);

        GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        flame.name = "Flame";
        flame.transform.SetParent(visualRoot.transform, false);
        flame.transform.localScale = new Vector3(0.12f, 0.18f, 0.12f);
        flame.transform.localPosition = new Vector3(0f, 0.62f, 0f);
        Destroy(flame.GetComponent<Collider>());
        ApplyColor(flame, flameColor);

        return visualRoot;
    }

    private void ApplyColor(GameObject target, Color color)
    {
        Renderer renderer = target.GetComponent<Renderer>();
        if (renderer == null)
            return;

        Material materialInstance = new Material(renderer.sharedMaterial);
        materialInstance.color = color;
        renderer.material = materialInstance;
    }

    private void RefreshSpotState()
    {
        bool shouldShowMarkers = GetRitualStage() == RitualStagePlaceCandles && HasRitualIntroBeenSeen();

        for (int i = 0; i < spots.Count; i++)
        {
            bool isPlaced = IsSpotPlaced(i);
            spots[i].previewVisual.SetActive(shouldShowMarkers && !isPlaced);
            spots[i].placedVisual.SetActive(isPlaced);

            Collider collider = spots[i].rootObject.GetComponent<Collider>();
            if (collider != null)
                collider.enabled = shouldShowMarkers && !isPlaced;
        }
    }

    private int GetRitualStage()
    {
        return InkVariableTransfer.ReadVariableInt(DanielNpcId, RitualStageVariableName);
    }

    private void SetRitualStage(int stage)
    {
        InkVariableTransfer.WriteVariableInt(DanielNpcId, RitualStageVariableName, stage);
    }

    private bool HasRitualIntroBeenSeen()
    {
        return InkVariableTransfer.ReadVariableBool(DanielNpcId, RitualIntroSeenVariableName);
    }

    private bool IsSpotPlaced(int spotIndex)
    {
        return InkVariableTransfer.ReadVariableBool(DanielNpcId, GetSpotVariableName(spotIndex));
    }

    private void SetSpotPlaced(int spotIndex, bool isPlaced)
    {
        InkVariableTransfer.WriteVariableBool(DanielNpcId, GetSpotVariableName(spotIndex), isPlaced);
    }

    private bool AreAllSpotsPlaced()
    {
        for (int i = 0; i < spotOffsets.Length; i++)
        {
            if (!IsSpotPlaced(i))
                return false;
        }

        return true;
    }

    private string GetSpotVariableName(int spotIndex)
    {
        return $"daniel_candle_slot_{spotIndex + 1}";
    }

    private sealed class SpotRuntime
    {
        public GameObject rootObject;
        public GameObject previewVisual;
        public GameObject placedVisual;
        public DanielRitualPlacementSpot spotComponent;
    }
}
