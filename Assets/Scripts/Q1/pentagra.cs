using UnityEngine;
using UnityEngine.SceneManagement;
using System.Collections;

public class pentagra : MonoBehaviour
{
    private const float DefaultTriggerEnterDelay = 2f;

    [Header("Obiekt do aktywacji")]
    [SerializeField] private GameObject objectToActivate;

    [Header("Pojawienie sie drugiego obiektu")]
    [SerializeField] private GameObject spawnObjectOnActivate;

    [Header("Trigger - kamera i blokada ruchu")]
    [SerializeField] private GameObject newCamera;

    [Header("Ustawienia")]
    [SerializeField] private bool activateOnlyOnce = true;
    [SerializeField] private string nextSceneName = "BattleScene2";
    [SerializeField] private float triggerEnterDelay = DefaultTriggerEnterDelay;
    [SerializeField] private float delayBeforeSceneChange = 4f;

    private bool hasActivated = false;
    private bool playerInsideTrigger = false;
    private PlayerMovement playerMovement;
    private Camera mainCamera;
    private Coroutine triggerEnterCoroutine;

    private void Start()
    {
        if (newCamera != null)
            newCamera.SetActive(false);
    }

    private void OnTriggerEnter(Collider collision)
    {
        if (!collision.CompareTag("Player"))
            return;

        if (activateOnlyOnce && hasActivated)
            return;

        playerInsideTrigger = true;

        if (triggerEnterCoroutine != null)
            StopCoroutine(triggerEnterCoroutine);

        triggerEnterCoroutine = StartCoroutine(HandleTriggerEnterWithDelay(collision));
    }

    private IEnumerator HandleTriggerEnterWithDelay(Collider collision)
    {
        if (triggerEnterDelay > 0f)
            yield return new WaitForSeconds(triggerEnterDelay);

        triggerEnterCoroutine = null;

        if (!playerInsideTrigger)
            yield break;

        if (collision == null || !collision.CompareTag("Player"))
            yield break;

        ActivatePentagram(collision);
    }

    private void ActivatePentagram(Collider collision)
    {
        playerMovement = collision.GetComponent<PlayerMovement>();
        if (playerMovement != null)
            playerMovement.enabled = false;

        mainCamera = Camera.main;
        if (mainCamera != null)
            mainCamera.gameObject.SetActive(false);

        if (newCamera != null)
            newCamera.SetActive(true);

        if (objectToActivate != null)
        {
            objectToActivate.SetActive(true);

            StatefulObject stateful = objectToActivate.GetComponent<StatefulObject>();
            if (stateful != null && GameStateManager.Instance != null)
                GameStateManager.Instance.SetState(stateful.ID, true);
        }

        if (spawnObjectOnActivate != null)
        {
            spawnObjectOnActivate.SetActive(true);

            StatefulObject spawnStateful = spawnObjectOnActivate.GetComponent<StatefulObject>();
            if (spawnStateful != null && GameStateManager.Instance != null)
                GameStateManager.Instance.SetState(spawnStateful.ID, true);
        }

        hasActivated = true;
        StartCoroutine(LoadSceneWithDelay());
    }

    private IEnumerator LoadSceneWithDelay()
    {
        yield return new WaitForSeconds(delayBeforeSceneChange);
        RestorePlayerViewBeforeBattle();
        BattleSceneSystem.StartBattleScene(nextSceneName);
    }

    private void RestorePlayerViewBeforeBattle()
    {
        if (playerMovement != null)
            playerMovement.enabled = true;

        if (mainCamera != null)
            mainCamera.gameObject.SetActive(true);

        if (newCamera != null)
            newCamera.SetActive(false);
    }

    private void OnTriggerExit(Collider other)
    {
        if (!other.CompareTag("Player"))
            return;

        playerInsideTrigger = false;

        if (triggerEnterCoroutine != null)
        {
            StopCoroutine(triggerEnterCoroutine);
            triggerEnterCoroutine = null;
        }

        if (!hasActivated)
            return;

        if (playerMovement != null)
            playerMovement.enabled = true;

        if (mainCamera != null)
            mainCamera.gameObject.SetActive(true);

        if (newCamera != null)
            newCamera.SetActive(false);
    }
}
