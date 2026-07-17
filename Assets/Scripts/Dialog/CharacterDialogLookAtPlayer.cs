using UnityEngine;

public class CharacterDialogLookAtPlayer : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Talk talk;
    [SerializeField] private InkDialogController dialogController;
    [SerializeField] private CharacterActionRunner actionRunner;
    [SerializeField] private Transform lookTarget;
    [SerializeField] private Transform dialogLookTargetOverride;

    [Header("Behavior")]
    [SerializeField] private bool restoreIdleRotationWhenDialogEnds = true;
    [SerializeField] private bool useDialogEvents = true;
    [SerializeField] private bool useVariableBasedOverride = false;
    [SerializeField] private string overrideVariableName = "";
    [SerializeField] private bool overrideVariableExpectedValue = false;

    private bool wasLooking = false;
    private void Start()
    {
        if (talk == null)
            talk = GetComponent<Talk>();

        if (dialogController == null)
            dialogController = FindObjectOfType<InkDialogController>();

        if (actionRunner == null)
            actionRunner = GetComponent<CharacterActionRunner>();

        if (actionRunner == null)
            actionRunner = gameObject.AddComponent<CharacterActionRunner>();

        if (lookTarget == null)
        {
            GameObject player = GameObject.FindGameObjectWithTag("Player");
            if (player != null)
                lookTarget = player.transform;
        }
    }

    private void OnEnable()
    {
        if (!useDialogEvents)
            return;

        InkDialogController.OnDialogStarted += HandleDialogStateChanged;
        InkDialogController.OnDialogEnded += HandleDialogStateChanged;
    }

    private void OnDisable()
    {
        if (useDialogEvents)
        {
            InkDialogController.OnDialogStarted -= HandleDialogStateChanged;
            InkDialogController.OnDialogEnded -= HandleDialogStateChanged;
        }

        if (actionRunner != null)
            actionRunner.ClearLiveLookTarget(restoreIdleRotationWhenDialogEnds);

        wasLooking = false;
    }

    private void Update()
    {
        RefreshLookState();
    }

    private void HandleDialogStateChanged()
    {
        RefreshLookState();
    }

    private void RefreshLookState()
    {
        if (actionRunner == null || dialogController == null || talk == null)
            return;

        bool shouldLook = dialogController.IsDialogActive && dialogController.dialogId == $"npc_{talk.idNpc}";

        if (shouldLook)
        {
            if (ShouldUseOverrideTarget())
            {
                if (wasLooking)
                {
                    actionRunner.ClearLiveLookTarget(false);
                    wasLooking = false;
                }

                return;
            }

            Transform activeLookTarget = GetActiveLookTarget();
            if (activeLookTarget != null)
                actionRunner.SetLiveLookTarget(activeLookTarget);

            wasLooking = true;
            return;
        }

        if (wasLooking)
        {
            actionRunner.ClearLiveLookTarget(restoreIdleRotationWhenDialogEnds);
            wasLooking = false;
        }
    }

    private Transform GetActiveLookTarget()
    {
        if (ShouldUseOverrideTarget())
            return dialogLookTargetOverride;

        return lookTarget;
    }

    private bool ShouldUseOverrideTarget()
    {
        if (!useVariableBasedOverride || dialogLookTargetOverride == null || string.IsNullOrWhiteSpace(overrideVariableName))
            return false;

        return ReadOverrideVariableValue() == overrideVariableExpectedValue;
    }

    private bool ReadOverrideVariableValue()
    {
        try
        {
            if (dialogController != null)
                return dialogController.GetInkVariable<bool>(overrideVariableName);
        }
        catch
        {
        }

        if (talk == null)
            return false;

        return InkVariableTransfer.ReadVariableBool($"npc_{talk.idNpc}", overrideVariableName);
    }
}
