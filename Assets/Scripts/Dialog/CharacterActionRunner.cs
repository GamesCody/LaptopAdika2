using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class CharacterActionRunner : MonoBehaviour
{
    [Header("Movement")]
    [SerializeField] private float moveSpeed = 2.5f;
    [SerializeField] private float rotationSpeed = 6f;
    [SerializeField] private float stoppingDistance = 0.1f;
    [SerializeField] private bool preferNavMeshAgent = true;
    [SerializeField] private bool allowPartialNavMeshPath = true;
    [SerializeField] private float navMeshTargetSnapRadius = 2f;
    [SerializeField] private float navMeshStartupSnapRadius = 4f;
    [SerializeField] private bool allowDirectMovementFallback = true;
    [SerializeField] private bool verboseLogging = true;

    [Header("Animation")]
    [SerializeField] private Animator animator;
    [SerializeField] private string walkingBoolName = "isWalking";

    private NavMeshAgent navMeshAgent;
    private CharacterController characterController;
    private NPCPatrol npcPatrol;
    private Coroutine moveCoroutine;
    private Coroutine lookCoroutine;
    private Transform liveLookTarget;
    private Quaternion idleRotation;
    private bool navMeshWarningShown = false;
    private bool isMoveRoutineActive = false;
    private bool isLookRoutineActive = false;

    public bool IsMoving => isMoveRoutineActive;
    public bool IsLooking => isLookRoutineActive;
    public bool IsBusy => IsMoving || IsLooking;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        navMeshAgent = GetComponent<NavMeshAgent>();
        characterController = GetComponent<CharacterController>();
        npcPatrol = GetComponent<NPCPatrol>();
        idleRotation = transform.rotation;

        if (navMeshAgent != null)
        {
            navMeshAgent.updatePosition = false;
            navMeshAgent.updateRotation = false;

            if (navMeshAgent.enabled && navMeshAgent.isOnNavMesh)
                navMeshAgent.isStopped = true;
        }
    }

    private void Start()
    {
        TrySnapAgentToNavMeshOnStartup();
    }

    public void MoveToTarget(Vector3 targetPosition, float maxDuration = 0f)
    {
        if (verboseLogging)
            Debug.Log($"[CharacterActionRunner] {name} MoveToTarget -> {targetPosition}");

        if (moveCoroutine != null)
            StopCoroutine(moveCoroutine);

        isMoveRoutineActive = true;
        moveCoroutine = StartCoroutine(MoveRoutine(targetPosition, maxDuration));
    }

    public void LookAtTarget(Transform target, float duration)
    {
        if (target == null)
            return;

        if (lookCoroutine != null)
            StopCoroutine(lookCoroutine);

        isLookRoutineActive = true;
        lookCoroutine = StartCoroutine(LookRoutine(target, duration));
    }

    public void SetLiveLookTarget(Transform target)
    {
        if (liveLookTarget == null)
            SaveCurrentRotationAsIdle();

        SetPatrolEnabled(false);
        liveLookTarget = target;
    }

    public void ClearLiveLookTarget(bool restoreIdleRotation = true)
    {
        liveLookTarget = null;

        if (restoreIdleRotation)
            RestoreIdleRotation();

        if (!IsMoving)
            SetPatrolEnabled(true);
    }

    public void SaveCurrentRotationAsIdle()
    {
        idleRotation = transform.rotation;
    }

    public void SetIdleFacingTarget(Transform target)
    {
        if (target == null)
            return;

        Vector3 direction = target.position - transform.position;
        direction.y = 0f;

        if (direction.sqrMagnitude <= 0.0001f)
            return;

        idleRotation = Quaternion.LookRotation(direction.normalized);
        transform.rotation = idleRotation;
    }

    public void RestoreIdleRotation()
    {
        if (liveLookTarget == null)
            transform.rotation = idleRotation;
    }

    public void StopActions()
    {
        if (moveCoroutine != null)
        {
            StopCoroutine(moveCoroutine);
            moveCoroutine = null;
        }
        isMoveRoutineActive = false;

        if (lookCoroutine != null)
        {
            StopCoroutine(lookCoroutine);
            lookCoroutine = null;
        }
        isLookRoutineActive = false;

        liveLookTarget = null;
        SetWalking(false);
        StopNavMeshAgent();
        SetPatrolEnabled(true);
    }

    private IEnumerator MoveRoutine(Vector3 targetPosition, float maxDuration)
    {
        if (verboseLogging)
            Debug.Log($"[CharacterActionRunner] {name} MoveRoutine start. currentPos={transform.position}, targetPos={targetPosition}, preferNavMesh={preferNavMeshAgent}");

        SetPatrolEnabled(false);
        SetWalking(true);
        float elapsed = 0f;
        bool reachedTarget = false;

        if (TryPrepareNavMeshMove(targetPosition, out Vector3 resolvedTargetPosition))
        {
            if (verboseLogging)
                Debug.Log($"[CharacterActionRunner] {name} using NavMeshAgent to {resolvedTargetPosition}");

            navMeshAgent.isStopped = false;
            navMeshAgent.updateRotation = false;
            navMeshAgent.updatePosition = false;
            navMeshAgent.stoppingDistance = stoppingDistance;

            if (!TrySetDestination(resolvedTargetPosition))
            {
                CleanupAfterMove();
                yield break;
            }

            while (navMeshAgent.pathPending)
                yield return null;

            if (navMeshAgent.pathStatus == NavMeshPathStatus.PathInvalid)
            {
                Debug.LogWarning($"[CharacterActionRunner] {name} ma nieprawidlowa sciezke NavMesh do celu {resolvedTargetPosition}. Przelaczam na ruch bezposredni.");
                CleanupAfterMove();

                if (allowDirectMovementFallback)
                    StartDirectFallback(targetPosition, maxDuration);

                yield break;
            }

            if (navMeshAgent.pathStatus == NavMeshPathStatus.PathPartial && allowPartialNavMeshPath)
            {
                Vector3 partialTarget = GetLastPathCorner(navMeshAgent.path, transform.position);
                Debug.LogWarning($"[CharacterActionRunner] {name} ma tylko czesciowa sciezke. Idzie do najblizszego osiagalnego punktu {partialTarget}.");

                if (!TrySetDestination(partialTarget))
                {
                    CleanupAfterMove();
                    yield break;
                }
            }
            else if (navMeshAgent.pathStatus == NavMeshPathStatus.PathPartial)
            {
                Debug.LogWarning($"[CharacterActionRunner] {name} ma tylko czesciowa sciezke do celu {resolvedTargetPosition}. Przelaczam na ruch bezposredni.");
                CleanupAfterMove();

                if (allowDirectMovementFallback)
                    StartDirectFallback(targetPosition, maxDuration);

                yield break;
            }

            while (navMeshAgent.pathPending || navMeshAgent.remainingDistance > stoppingDistance)
            {
                ApplyNavMeshStep();

                Vector3 direction = navMeshAgent.desiredVelocity;
                direction.y = 0f;
                RotateTowards(direction);

                elapsed += Time.deltaTime;
                if (maxDuration > 0f && elapsed >= maxDuration)
                    break;

                yield return null;
            }

            reachedTarget = !navMeshAgent.pathPending && navMeshAgent.remainingDistance <= stoppingDistance;
        }
        else if (allowDirectMovementFallback)
        {
            if (verboseLogging)
                Debug.Log($"[CharacterActionRunner] {name} using direct MoveTowards fallback");

            while (Vector3.Distance(transform.position, targetPosition) > stoppingDistance)
            {
                Vector3 nextPosition = Vector3.MoveTowards(
                    transform.position,
                    targetPosition,
                    moveSpeed * Time.deltaTime);

                Vector3 direction = targetPosition - transform.position;
                direction.y = 0f;
                RotateTowards(direction);

                ApplyDirectPositionStep(nextPosition - transform.position);

                elapsed += Time.deltaTime;
                if (maxDuration > 0f && elapsed >= maxDuration)
                    break;

                yield return null;
            }
        }
        else
        {
            Debug.LogWarning($"[CharacterActionRunner] {name} nie moze ruszyc przez NavMesh. Wymuszam ruch bezposredni jako awaryjny fallback.");
            CleanupAfterMove();

            if (allowDirectMovementFallback)
                StartDirectFallback(targetPosition, maxDuration);

            yield break;
        }

        if (Vector3.Distance(transform.position, targetPosition) <= stoppingDistance)
        {
            reachedTarget = true;
            if (!CanUseNavMeshAgent())
                transform.position = new Vector3(targetPosition.x, transform.position.y, targetPosition.z);
        }

        if (!reachedTarget)
        {
            Vector3 direction = targetPosition - transform.position;
            direction.y = 0f;
            RotateTowards(direction);
        }

        if (verboseLogging)
            Debug.Log($"[CharacterActionRunner] {name} move finished. reachedTarget={reachedTarget}, currentPos={transform.position}");

        CleanupAfterMove();
    }

    private IEnumerator MoveRoutineDirect(Vector3 targetPosition, float maxDuration)
    {
        if (verboseLogging)
            Debug.Log($"[CharacterActionRunner] {name} MoveRoutineDirect start. currentPos={transform.position}, targetPos={targetPosition}");

        SetPatrolEnabled(false);
        SetWalking(true);
        float elapsed = 0f;

        while (Vector3.Distance(transform.position, targetPosition) > stoppingDistance)
        {
            Vector3 movement = Vector3.MoveTowards(
                transform.position,
                targetPosition,
                moveSpeed * Time.deltaTime) - transform.position;

            Vector3 direction = targetPosition - transform.position;
            direction.y = 0f;
            RotateTowards(direction);

            ApplyDirectPositionStep(movement);

            elapsed += Time.deltaTime;
            if (maxDuration > 0f && elapsed >= maxDuration)
                break;

            yield return null;
        }

        if (verboseLogging)
            Debug.Log($"[CharacterActionRunner] {name} direct move finished. currentPos={transform.position}");

        CleanupAfterMove();
    }

    private IEnumerator LookRoutine(Transform target, float duration)
    {
        float elapsed = 0f;
        float effectiveDuration = duration <= 0f ? 0.1f : duration;
        SetLiveLookTarget(target);

        while (target != null && elapsed < effectiveDuration)
        {   
            elapsed += Time.deltaTime;
            yield return null;
        }

        ClearLiveLookTarget(true);
        isLookRoutineActive = false;
        lookCoroutine = null;
    }

    private void LateUpdate()
    {
        if (liveLookTarget == null || IsMoving)
            return;

        Vector3 direction = liveLookTarget.position - transform.position;
        direction.y = 0f;
        RotateTowards(direction, Time.unscaledDeltaTime);
    }

    private void RotateTowards(Vector3 direction)
    {
        RotateTowards(direction, Time.deltaTime);
    }

    private void RotateTowards(Vector3 direction, float deltaTime)
    {
        if (direction.sqrMagnitude <= 0.0001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction.normalized);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * deltaTime);
    }

    private void SetWalking(bool isWalking)
    {
        if (animator != null && !string.IsNullOrWhiteSpace(walkingBoolName))
            animator.SetBool(walkingBoolName, isWalking);
    }

    private void OnDisable()
    {
        StopActions();
    }

    private bool CanUseNavMeshAgent()
    {
        bool canUse =
            preferNavMeshAgent &&
            navMeshAgent != null &&
            navMeshAgent.enabled &&
            navMeshAgent.isOnNavMesh;

        if (preferNavMeshAgent && !canUse && !navMeshWarningShown)
        {
            Debug.LogWarning($"[CharacterActionRunner] {name} nie moze uzyc NavMeshAgent. Sprawdz, czy scena ma wypieczony NavMesh i czy NPC stoi na NavMesh.");
            navMeshWarningShown = true;
        }

        return canUse;
    }

    private void TrySnapAgentToNavMeshOnStartup()
    {
        if (!preferNavMeshAgent || navMeshAgent == null)
            return;

        if (navMeshAgent.enabled && navMeshAgent.isOnNavMesh)
        {
            navMeshAgent.nextPosition = transform.position;
            return;
        }

        if (!NavMesh.SamplePosition(transform.position, out NavMeshHit hit, navMeshStartupSnapRadius, NavMesh.AllAreas))
        {
            Debug.LogWarning($"[CharacterActionRunner] {name} nie zostal dosnapowany do NavMesh przy starcie. Pozycja={transform.position}, promien={navMeshStartupSnapRadius}.");
            return;
        }

        transform.position = hit.position;

        bool wasEnabled = navMeshAgent.enabled;
        if (wasEnabled)
            navMeshAgent.enabled = false;

        navMeshAgent.enabled = true;
        navMeshAgent.updatePosition = false;
        navMeshAgent.updateRotation = false;

        if (navMeshAgent.isOnNavMesh)
        {
            navMeshAgent.Warp(hit.position);
            navMeshAgent.isStopped = true;
            navMeshAgent.nextPosition = transform.position;

            if (verboseLogging)
                Debug.Log($"[CharacterActionRunner] {name} dosnapowany do NavMesh przy starcie: {hit.position}");
        }
        else
        {
            Debug.LogWarning($"[CharacterActionRunner] {name} znaleziono punkt NavMesh {hit.position}, ale agent nadal nie jest na NavMesh po ponownej inicjalizacji.");
        }
    }

    private bool PrepareNavMeshAgentForMove(Vector3 targetPosition, out Vector3 resolvedTargetPosition)
    {
        resolvedTargetPosition = targetPosition;

        if (!preferNavMeshAgent || navMeshAgent == null)
        {
            if (verboseLogging)
                Debug.LogWarning($"[CharacterActionRunner] {name} PrepareNavMeshAgentForMove failed: preferNavMeshAgent={preferNavMeshAgent}, navMeshAgent={(navMeshAgent != null ? "ok" : "null")}");
            return false;
        }

        if (!navMeshAgent.enabled)
        {
            if (verboseLogging)
                Debug.LogWarning($"[CharacterActionRunner] {name} PrepareNavMeshAgentForMove failed: NavMeshAgent is disabled.");
            return false;
        }

        if (!navMeshAgent.isOnNavMesh)
        {
            if (NavMesh.SamplePosition(transform.position, out NavMeshHit currentHit, 2f, NavMesh.AllAreas))
            {
                navMeshAgent.Warp(currentHit.position);
                transform.position = currentHit.position;
            }
            else if (NavMesh.SamplePosition(targetPosition, out NavMeshHit targetHit, 2f, NavMesh.AllAreas))
            {
                navMeshAgent.Warp(targetHit.position);
                transform.position = targetHit.position;
            }
        }
        else
        {
            navMeshAgent.Warp(transform.position);
        }

        if (NavMesh.SamplePosition(targetPosition, out NavMeshHit snappedTargetHit, navMeshTargetSnapRadius, NavMesh.AllAreas))
        {
            resolvedTargetPosition = snappedTargetHit.position;
        }
        else if (verboseLogging)
        {
            Debug.LogWarning($"[CharacterActionRunner] {name} nie znalazl punktu NavMesh blisko celu {targetPosition} w promieniu {navMeshTargetSnapRadius}.");
        }

        navMeshAgent.nextPosition = transform.position;

        bool canUse = CanUseNavMeshAgent();
        if (!canUse && verboseLogging)
        {
            Debug.LogWarning($"[CharacterActionRunner] {name} PrepareNavMeshAgentForMove failed after sampling: enabled={navMeshAgent.enabled}, isOnNavMesh={navMeshAgent.isOnNavMesh}, position={transform.position}, target={resolvedTargetPosition}");
        }

        return canUse;
    }

    private bool TryPrepareNavMeshMove(Vector3 targetPosition, out Vector3 resolvedTargetPosition)
    {
        try
        {
            return PrepareNavMeshAgentForMove(targetPosition, out resolvedTargetPosition);
        }
        catch (System.Exception exception)
        {
            resolvedTargetPosition = targetPosition;
            Debug.LogError($"[CharacterActionRunner] Wyjatek podczas przygotowania NavMesh dla '{name}' do {targetPosition}: {exception}");
            return false;
        }
    }

    private bool TrySetDestination(Vector3 destination)
    {
        try
        {
            navMeshAgent.SetDestination(destination);
            return true;
        }
        catch (System.Exception exception)
        {
            Debug.LogError($"[CharacterActionRunner] Wyjatek przy SetDestination dla '{name}' do {destination}: {exception}");
            return false;
        }
    }

    private Vector3 GetLastPathCorner(NavMeshPath path, Vector3 fallbackPosition)
    {
        if (path == null || path.corners == null || path.corners.Length == 0)
            return fallbackPosition;

        return path.corners[path.corners.Length - 1];
    }

    private void StopNavMeshAgent()
    {
        if (navMeshAgent == null || !navMeshAgent.enabled)
            return;

        if (navMeshAgent.isOnNavMesh)
        {
            navMeshAgent.isStopped = true;
            navMeshAgent.ResetPath();
            navMeshAgent.nextPosition = transform.position;
        }

        navMeshAgent.updatePosition = false;
        navMeshAgent.updateRotation = false;
    }

    private void CleanupAfterMove()
    {
        StopNavMeshAgent();
        SetWalking(false);
        isMoveRoutineActive = false;
        moveCoroutine = null;
        SetPatrolEnabled(true);
    }

    private void SetPatrolEnabled(bool enabledState)
    {
        if (npcPatrol != null)
            npcPatrol.enabled = enabledState;
    }

    private void SetCharacterControllerEnabled(bool enabledState)
    {
        if (characterController != null)
            characterController.enabled = enabledState;
    }

    private void ApplyDirectPositionStep(Vector3 movement)
    {
        if (movement.sqrMagnitude <= 0.0000001f)
            return;

        if (characterController != null && characterController.enabled)
        {
            characterController.Move(movement);
            return;
        }

        transform.position += movement;
    }

    private void ApplyNavMeshStep()
    {
        if (navMeshAgent == null || !navMeshAgent.enabled)
            return;

        Vector3 nextPositionDelta = navMeshAgent.nextPosition - transform.position;
        nextPositionDelta.y = 0f;

        if (nextPositionDelta.sqrMagnitude <= 0.0000001f)
            return;

        if (characterController != null && characterController.enabled)
            characterController.Move(nextPositionDelta);
        else
            transform.position += nextPositionDelta;

        navMeshAgent.nextPosition = transform.position;
    }

    private void StartDirectFallback(Vector3 targetPosition, float maxDuration)
    {
        isMoveRoutineActive = true;
        moveCoroutine = StartCoroutine(MoveRoutineDirect(targetPosition, maxDuration));
    }
}
