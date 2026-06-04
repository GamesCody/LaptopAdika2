using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Skrypt dla swiecy - pozwala zbierac swiece za pomoca klawisza E.
/// Liczy zebrane swiece i synchronizuje licznik z Ink.
/// </summary>
public class CandleCollector : MonoBehaviour
{
    private const string CandleCountKey = "candleCount";
    private const string DanielNpcId = "npc_6";
    private const string DanielMoveVariableName = "daniel_should_move";

    [SerializeField] private float interactionRange = 2f;
    [SerializeField] private InkDialogController dialogController;
    [SerializeField] private bool destroyOnPickup = true;
    [SerializeField] private string candleName = "Swieca";

    private static bool sessionInitialized = false;

    private bool isCollected = false;
    private Transform player;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStaticStateForPlayMode()
    {
        sessionInitialized = false;
    }

    private void Start()
    {
        if (dialogController == null)
            dialogController = FindObjectOfType<InkDialogController>();

        GameObject playerObject = GameObject.FindGameObjectWithTag("Player");
        if (playerObject != null)
            player = playerObject.transform;

        InitializeSessionState();
        SyncInkCounterFromPrefs();
    }

    private void Update()
    {
        if (isCollected || player == null || Keyboard.current == null)
            return;

        float distanceToPlayer = Vector3.Distance(transform.position, player.position);
        if (distanceToPlayer <= interactionRange && Keyboard.current.eKey.wasPressedThisFrame)
            CollectCandle();
    }

    private void InitializeSessionState()
    {
        if (sessionInitialized)
            return;

        PlayerPrefs.DeleteKey(CandleCountKey);
        PlayerPrefs.Save();
        InkVariableTransfer.WriteVariableBool(DanielNpcId, DanielMoveVariableName, false);
        sessionInitialized = true;

        Debug.Log("[CandleCollector] Rozpoczecie nowej sesji Play - wyzerowano licznik swiec.");
    }

    private void SyncInkCounterFromPrefs()
    {
        if (dialogController == null)
            return;

        int currentCandleCount = PlayerPrefs.GetInt(CandleCountKey, 0);
        dialogController.SetInkVariable("liczba_swiec", currentCandleCount);
        Debug.Log($"[CandleCollector] Zsynchronizowano liczbe swiec z Ink: {currentCandleCount}");
    }

    private void CollectCandle()
    {
        isCollected = true;
        Debug.Log($"[CandleCollector] Zebrano: {candleName}");

        int currentCandleCount = PlayerPrefs.GetInt(CandleCountKey, 0) + 1;
        Debug.Log($"[CandleCollector] Liczba swiec: {currentCandleCount}/5");

        PlayerPrefs.SetInt(CandleCountKey, currentCandleCount);
        PlayerPrefs.Save();

        if (dialogController != null)
        {
            dialogController.SetInkVariable("liczba_swiec", currentCandleCount);
            Debug.Log($"[CandleCollector] Ustawiono zmienna Ink: liczba_swiec = {currentCandleCount}");
        }

        if (destroyOnPickup)
            Destroy(gameObject);
        else
            gameObject.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        Gizmos.DrawWireSphere(transform.position, interactionRange);
    }
}

