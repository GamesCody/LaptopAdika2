using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class CharacterActionSequence : MonoBehaviour
{
    public enum ActionType
    {
        LookAt,
        MoveTo,
        Wait,
        SetIdleFacingTarget,
        SaveCurrentRotationAsIdle,
        ToggleObject,
        SetGameObjectActive,
        EnableComponent,
        DisableComponent
    }

    [System.Serializable]
    public class ActionStep
    {
        public ActionType actionType;
        public GameObject actorOverride;
        public Transform targetTransform;
        public GameObject targetObject;
        public string componentName;
        public bool activeState = true;
        public float duration = 1f;
    }

    [Header("Sequence")]
    [SerializeField] private GameObject defaultActor;
    [SerializeField] private bool playOnStart = false;
    [SerializeField] private bool runOnlyOnce = false;
    [SerializeField] private bool verboseLogging = true;
    [SerializeField] private List<ActionStep> steps = new List<ActionStep>();

    private Coroutine sequenceCoroutine;
    private bool hasRun = false;

    private void Start()
    {
        if (playOnStart)
            Play();
    }

    public void Play()
    {
        if (runOnlyOnce && hasRun)
            return;

        if (verboseLogging)
            Debug.Log($"[CharacterActionSequence] Start sekwencji '{name}' dla '{defaultActor?.name}'.");

        if (sequenceCoroutine != null)
            StopCoroutine(sequenceCoroutine);

        sequenceCoroutine = StartCoroutine(PlayRoutine());
    }

    public void Stop()
    {
        if (sequenceCoroutine != null)
        {
            StopCoroutine(sequenceCoroutine);
            sequenceCoroutine = null;
        }
    }

    private IEnumerator PlayRoutine()
    {
        hasRun = true;

        foreach (ActionStep step in steps)
        {
            if (step == null)
                continue;

            GameObject actor = step.actorOverride != null ? step.actorOverride : defaultActor;
            Transform resolvedTargetTransform = ResolveTargetTransform(step);

            if (verboseLogging)
                Debug.Log($"[CharacterActionSequence] Step {step.actionType} actor='{actor?.name}' targetTransform='{resolvedTargetTransform?.name}' targetObject='{step.targetObject?.name}' duration={step.duration}");

            switch (step.actionType)
            {
                case ActionType.LookAt:
                    if (actor != null && resolvedTargetTransform != null)
                    {
                        CharacterActionRunner runner = GetOrCreateRunner(actor);
                        runner.LookAtTarget(resolvedTargetTransform, step.duration);
                        yield return WaitWhileRunnerIsBusy(runner);
                    }
                    break;

                case ActionType.MoveTo:
                    if (actor != null && resolvedTargetTransform != null)
                    {
                        CharacterActionRunner runner = GetOrCreateRunner(actor);
                        runner.MoveToTarget(resolvedTargetTransform.position, step.duration);
                        yield return WaitWhileRunnerIsBusy(runner);
                    }
                    break;

                case ActionType.Wait:
                    if (step.duration > 0f)
                        yield return new WaitForSeconds(step.duration);
                    break;

                case ActionType.SetIdleFacingTarget:
                    if (actor != null && resolvedTargetTransform != null)
                    {
                        CharacterActionRunner runner = GetOrCreateRunner(actor);
                        runner.SetIdleFacingTarget(resolvedTargetTransform);
                    }
                    break;

                case ActionType.SaveCurrentRotationAsIdle:
                    if (actor != null)
                    {
                        CharacterActionRunner runner = GetOrCreateRunner(actor);
                        runner.SaveCurrentRotationAsIdle();
                    }
                    break;

                case ActionType.ToggleObject:
                    if (step.targetObject != null && step.targetObject.TryGetComponent<IToggleable>(out var toggleable))
                        toggleable.Toggle();
                    break;

                case ActionType.SetGameObjectActive:
                    if (step.targetObject != null)
                        step.targetObject.SetActive(step.activeState);
                    break;

                case ActionType.EnableComponent:
                    SetComponentEnabled(step.targetObject, step.componentName, true);
                    break;

                case ActionType.DisableComponent:
                    SetComponentEnabled(step.targetObject, step.componentName, false);
                    break;
            }
        }

        sequenceCoroutine = null;
    }

    private Transform ResolveTargetTransform(ActionStep step)
    {
        if (step.targetTransform != null)
            return step.targetTransform;

        if (step.targetObject != null)
            return step.targetObject.transform;

        return null;
    }

    private IEnumerator WaitWhileRunnerIsBusy(CharacterActionRunner runner)
    {
        if (runner == null)
            yield break;

        while (runner.IsBusy)
            yield return null;
    }

    private CharacterActionRunner GetOrCreateRunner(GameObject actor)
    {
        CharacterActionRunner runner = actor.GetComponent<CharacterActionRunner>();
        if (runner == null)
            runner = actor.AddComponent<CharacterActionRunner>();

        return runner;
    }

    private void SetComponentEnabled(GameObject targetObject, string componentName, bool enabledState)
    {
        if (targetObject == null || string.IsNullOrWhiteSpace(componentName))
            return;

        Component component = targetObject.GetComponent(componentName);
        if (component is Behaviour behaviour)
            behaviour.enabled = enabledState;
    }
}
