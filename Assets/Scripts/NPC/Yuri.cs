using System.Collections;
using UnityEngine;
using UnityEngine.AI;

public class Yuri : MonoBehaviour
{
    [Header("Patrol")]
    [SerializeField] private GameObject[] patrolPoints;
    [SerializeField] private float patrolPointReachDistance = 0.4f;
    [SerializeField] private float patrolWaitSeconds = 0.3f;

    [Header("Widzenie")]
    [SerializeField] private string playerTag = "Player";
    [SerializeField] private float detectionDistance = 10f;
    [SerializeField] [Range(0f, 180f)] private float detectionAngle = 80f;
    [SerializeField] private float eyeHeight = 1.5f;
    [SerializeField] private LayerMask obstacleMask = ~0;
    [SerializeField] private bool requireLineOfSight = true;

    [Header("Quiz Yuri")]
    [SerializeField] private YuriShow yuriShow;
    [SerializeField] private float quizTouchDistance = 1.35f;
    [SerializeField] private float quizCooldownSeconds = 15f;

    [Header("Ruch")]
    [SerializeField] private float moveSpeed = 3.5f;
    [SerializeField] private float rotationSpeed = 7f;
    [SerializeField] private bool preferNavMeshAgent = true;
    [SerializeField] private bool facePlayerBeforeStunt = true;
    [SerializeField] private bool keepFacingPlayerDuringStunt = true;
    [SerializeField] private bool lockStuntFacingDirection = true;

    [Header("Animacje")]
    [SerializeField] private Animator animator;
    [SerializeField] private string runStateName = "Bieg";
    [SerializeField] private string flipStateName = "Fikol";
    [SerializeField] private string fallStateName = "Upadek";
    [SerializeField] private float stateCrossFadeDuration = 0.08f;
    [SerializeField] private bool forceDirectAnimatorPlay = true;
    [SerializeField] private bool disableRootMotionDuringStunt = true;

    [Header("Fikol i Upadek")]
    [SerializeField] [Range(0f, 1f)] private float stuntChancePerCheck = 0.07f;
    [SerializeField] private float stuntCheckInterval = 3.5f;
    [SerializeField] private float stuntRecoverySeconds = 7f;
    [SerializeField] [Range(0f, 1f)] private float flipChance = 0.5f;
    [SerializeField] private float flipDuration = 0.7f;
    [SerializeField] private float fallDuration = 0.8f;
    [SerializeField] private float stuntMoveSpeed = 2.4f;
    [SerializeField] [Range(0.1f, 1.2f)] private float flipVisibleProgress = 0.95f;
    [SerializeField] [Range(0.1f, 1.2f)] private float fallVisibleProgress = 0.95f;

    private NavMeshAgent navMeshAgent;
    private Transform playerTarget;
    private int currentPatrolIndex;
    private float patrolResumeTime;
    private float nextStuntCheckTime;
    private float quizDisabledUntilTime;
    private bool isChasingPlayer;
    private bool isPerformingStunt;
    private bool isQuizActive;
    private int runStateHash;
    private int flipStateHash;
    private int fallStateHash;
    private Vector3 lockedStuntDirection;
    private bool previousApplyRootMotion;
    private bool isInFlipPhase;

    private void Awake()
    {
        if (animator == null)
            animator = GetComponentInChildren<Animator>();

        navMeshAgent = GetComponent<NavMeshAgent>();
        if (yuriShow == null)
            yuriShow = GetComponent<YuriShow>();

        ConfigureNavMeshAgent();
        CacheAnimatorStateHashes();
    }

    private void Start()
    {
        FindPlayerTarget();
        PlayState(runStateName);
        MoveToCurrentPatrolPoint();
    }

    private void Update()
    {
        if (playerTarget == null)
            FindPlayerTarget();

        bool quizOnCooldown = Time.time < quizDisabledUntilTime;

        if (!quizOnCooldown && !isPerformingStunt && !isQuizActive && CanTouchPlayerForQuiz())
        {
            StartQuiz();
            return;
        }

        if (isQuizActive)
        {
            StopMoving();
            PlayState(runStateName);
            return;
        }

        bool canSeePlayer = !quizOnCooldown && CanSeePlayer();
        isChasingPlayer = canSeePlayer;

        if (isPerformingStunt)
            return;

        if (isChasingPlayer)
        {
            ChasePlayer();
            TryStartStunt();
            return;
        }

        Patrol();
    }

    private void Patrol()
    {
        PlayState(runStateName);

        if (patrolPoints == null || patrolPoints.Length == 0)
        {
            StopMoving();
            return;
        }

        if (Time.time < patrolResumeTime)
        {
            StopMoving();
            return;
        }

        Transform targetPoint = GetCurrentPatrolPoint();
        if (targetPoint == null)
        {
            AdvancePatrolPoint();
            return;
        }

        MoveTowards(targetPoint.position);

        if (Vector3.Distance(GetFlatPosition(transform.position), GetFlatPosition(targetPoint.position)) <= patrolPointReachDistance)
        {
            AdvancePatrolPoint();
            patrolResumeTime = Time.time + Mathf.Max(0f, patrolWaitSeconds);
        }
    }

    private void ChasePlayer()
    {
        if (playerTarget == null)
            return;

        PlayState(runStateName);
        MoveTowards(playerTarget.position);
    }

    private void TryStartStunt()
    {
        if (isQuizActive || Time.time < quizDisabledUntilTime)
            return;

        if (Time.time < nextStuntCheckTime)
            return;

        nextStuntCheckTime = Time.time + Mathf.Max(0.1f, stuntCheckInterval);
        if (Random.value > stuntChancePerCheck)
            return;

        bool doFlip = Random.value <= flipChance;
        StartCoroutine(StuntSequenceCoroutine(doFlip));
    }

    private IEnumerator StuntSequenceCoroutine(bool doFlip)
    {
        isPerformingStunt = true;
        isInFlipPhase = false;
        StopMoving();

        if (animator != null)
        {
            previousApplyRootMotion = animator.applyRootMotion;
            if (disableRootMotionDuringStunt)
                animator.applyRootMotion = false;
        }

        if (facePlayerBeforeStunt)
            FaceCurrentTargetImmediately();

        if (lockStuntFacingDirection)
            lockedStuntDirection = GetDirectionToCurrentTarget();
        else
            lockedStuntDirection = Vector3.zero;

        if (doFlip)
        {
            isInFlipPhase = true;
            PlayState(flipStateName, true);
            yield return WaitForStateProgress(flipStateName, flipDuration, flipVisibleProgress, keepFacingPlayerDuringStunt);
        }
        else
        {
            isInFlipPhase = false;
            PlayState(fallStateName, true);
            yield return WaitForStateProgress(fallStateName, fallDuration, fallVisibleProgress, keepFacingPlayerDuringStunt);
        }

        PlayState(runStateName, true);
        lockedStuntDirection = Vector3.zero;

        if (animator != null)
            animator.applyRootMotion = previousApplyRootMotion;

        isPerformingStunt = false;
        isInFlipPhase = false;
        nextStuntCheckTime = Time.time + Mathf.Max(stuntCheckInterval, stuntRecoverySeconds);
    }

    private bool CanSeePlayer()
    {
        if (playerTarget == null)
            return false;

        Vector3 eyePosition = transform.position + Vector3.up * eyeHeight;
        Vector3 playerCenter = playerTarget.position + Vector3.up * eyeHeight * 0.5f;
        Vector3 toPlayer = playerCenter - eyePosition;
        float distance = toPlayer.magnitude;

        if (distance > detectionDistance)
            return false;

        Vector3 flatForward = Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized;
        Vector3 flatDirectionToPlayer = Vector3.ProjectOnPlane(toPlayer, Vector3.up).normalized;

        if (flatForward.sqrMagnitude > 0.001f && flatDirectionToPlayer.sqrMagnitude > 0.001f)
        {
            float angle = Vector3.Angle(flatForward, flatDirectionToPlayer);
            if (angle > detectionAngle * 0.5f)
                return false;
        }

        if (!requireLineOfSight)
            return true;

        if (Physics.Raycast(eyePosition, toPlayer.normalized, out RaycastHit hit, distance, obstacleMask, QueryTriggerInteraction.Ignore))
            return hit.transform == playerTarget || hit.transform.IsChildOf(playerTarget);

        return true;
    }

    private bool CanTouchPlayerForQuiz()
    {
        if (playerTarget == null)
            return false;

        Vector3 playerFlat = GetFlatPosition(playerTarget.position);
        Vector3 yuriFlat = GetFlatPosition(transform.position);
        return Vector3.Distance(playerFlat, yuriFlat) <= Mathf.Max(0.2f, quizTouchDistance);
    }

    private void StartQuiz()
    {
        if (yuriShow == null)
        {
            Debug.LogWarning("[Yuri] Brak przypisanego YuriShow.");
            quizDisabledUntilTime = Time.time + quizCooldownSeconds;
            return;
        }

        isQuizActive = true;
        isChasingPlayer = false;
        StopMoving();
        yuriShow.ShowQuiz(HandleQuizFinished);
    }

    private void HandleQuizFinished(bool answeredCorrectly)
    {
        isQuizActive = false;
        isChasingPlayer = false;
        quizDisabledUntilTime = Time.time + Mathf.Max(0.1f, quizCooldownSeconds);
        nextStuntCheckTime = quizDisabledUntilTime;
    }

    private void MoveToCurrentPatrolPoint()
    {
        Transform targetPoint = GetCurrentPatrolPoint();
        if (targetPoint != null)
            MoveTowards(targetPoint.position);
    }

    private void MoveTowards(Vector3 targetPosition)
    {
        Vector3 flatTarget = GetFlatPosition(targetPosition);
        Vector3 flatCurrent = GetFlatPosition(transform.position);
        Vector3 direction = flatTarget - flatCurrent;

        if (direction.sqrMagnitude <= 0.0001f)
        {
            StopMoving();
            return;
        }

        RotateTowards(direction.normalized);

        if (CanUseNavMeshAgent())
        {
            navMeshAgent.SetDestination(targetPosition);
            if (navMeshAgent.isStopped)
                navMeshAgent.isStopped = false;
            return;
        }

        Vector3 nextPosition = Vector3.MoveTowards(transform.position, targetPosition, moveSpeed * Time.deltaTime);
        transform.position = nextPosition;
    }

    private void StopMoving()
    {
        if (!CanUseNavMeshAgent())
            return;

        navMeshAgent.isStopped = true;
        navMeshAgent.ResetPath();
    }

    private void RotateTowards(Vector3 direction)
    {
        if (direction.sqrMagnitude <= 0.0001f)
            return;

        Quaternion targetRotation = Quaternion.LookRotation(direction, Vector3.up);
        transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, rotationSpeed * Time.deltaTime);
    }

    private void AdvancePatrolPoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
            return;

        currentPatrolIndex = (currentPatrolIndex + 1) % patrolPoints.Length;
    }

    private Transform GetCurrentPatrolPoint()
    {
        if (patrolPoints == null || patrolPoints.Length == 0)
            return null;

        if (currentPatrolIndex < 0 || currentPatrolIndex >= patrolPoints.Length)
            currentPatrolIndex = 0;

        return patrolPoints[currentPatrolIndex] != null ? patrolPoints[currentPatrolIndex].transform : null;
    }

    private void FindPlayerTarget()
    {
        GameObject player = GameObject.FindWithTag(playerTag);
        if (player != null)
            playerTarget = player.transform;
    }

    private void ConfigureNavMeshAgent()
    {
        if (navMeshAgent == null)
            return;

        navMeshAgent.speed = moveSpeed;
        navMeshAgent.angularSpeed = rotationSpeed * 120f;
        navMeshAgent.stoppingDistance = patrolPointReachDistance;
        navMeshAgent.updateRotation = false;
    }

    private bool CanUseNavMeshAgent()
    {
        return preferNavMeshAgent &&
               navMeshAgent != null &&
               navMeshAgent.enabled &&
               navMeshAgent.isOnNavMesh;
    }

    private void CacheAnimatorStateHashes()
    {
        runStateHash = Animator.StringToHash(runStateName);
        flipStateHash = Animator.StringToHash(flipStateName);
        fallStateHash = Animator.StringToHash(fallStateName);
    }

    private void PlayState(string stateName, bool forceRestart = false)
    {
        if (animator == null || string.IsNullOrWhiteSpace(stateName))
            return;

        AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
        if (!forceRestart && stateInfo.IsName(stateName) && !animator.IsInTransition(0))
            return;

        int targetHash = GetStateHash(stateName);
        if (targetHash == 0)
            return;

        if (forceDirectAnimatorPlay)
        {
            animator.Play(targetHash, 0, 0f);
            animator.Update(0f);
            return;
        }

        animator.CrossFade(targetHash, stateCrossFadeDuration, 0, 0f);
    }

    private IEnumerator WaitForStateProgress(string stateName, float fallbackDuration, float targetProgress, bool facePlayerDuringWait)
    {
        float timeout = Mathf.Max(0.05f, fallbackDuration * 2f);
        float elapsed = 0f;
        bool stateBecameActive = false;

        while (elapsed < timeout)
        {
            if (facePlayerDuringWait)
                FaceCurrentTargetSmooth();

            MoveDuringStunt();

            if (animator != null)
            {
                AnimatorStateInfo stateInfo = animator.GetCurrentAnimatorStateInfo(0);
                if (stateInfo.IsName(stateName))
                {
                    stateBecameActive = true;
                    if (stateInfo.normalizedTime >= targetProgress)
                        yield break;
                }
                else if (stateBecameActive)
                {
                    yield break;
                }
            }

            elapsed += Time.deltaTime;
            yield return null;
        }

        yield return new WaitForSeconds(Mathf.Max(0.05f, fallbackDuration));
    }

    private void MoveDuringStunt()
    {
        if (!isInFlipPhase)
            return;

        Vector3 direction = GetFacingDirectionForStunt();
        if (direction.sqrMagnitude <= 0.0001f || stuntMoveSpeed <= 0f)
            return;

        Vector3 nextPosition = transform.position + direction.normalized * (stuntMoveSpeed * Time.deltaTime);

        if (CanUseNavMeshAgent())
        {
            navMeshAgent.Warp(nextPosition);
            return;
        }

        transform.position = nextPosition;
    }

    private void FaceCurrentTargetImmediately()
    {
        Vector3 direction = GetDirectionToCurrentTarget();
        if (direction.sqrMagnitude <= 0.0001f)
            return;

        transform.rotation = Quaternion.LookRotation(direction, Vector3.up);
    }

    private void FaceCurrentTargetSmooth()
    {
        Vector3 direction = GetFacingDirectionForStunt();
        if (direction.sqrMagnitude <= 0.0001f)
            return;

        RotateTowards(direction.normalized);
    }

    private Vector3 GetFacingDirectionForStunt()
    {
        if (lockStuntFacingDirection && lockedStuntDirection.sqrMagnitude > 0.0001f)
            return lockedStuntDirection;

        return GetDirectionToCurrentTarget();
    }

    private Vector3 GetDirectionToCurrentTarget()
    {
        if (playerTarget == null)
            return Vector3.zero;

        Vector3 targetPosition = GetFlatPosition(playerTarget.position);
        Vector3 currentPosition = GetFlatPosition(transform.position);
        return (targetPosition - currentPosition).normalized;
    }

    private int GetStateHash(string stateName)
    {
        if (stateName == runStateName)
            return runStateHash;

        if (stateName == flipStateName)
            return flipStateHash;

        if (stateName == fallStateName)
            return fallStateHash;

        return Animator.StringToHash(stateName);
    }

    private static Vector3 GetFlatPosition(Vector3 value)
    {
        value.y = 0f;
        return value;
    }

    private void OnDisable()
    {
        StopMoving();
    }
}
