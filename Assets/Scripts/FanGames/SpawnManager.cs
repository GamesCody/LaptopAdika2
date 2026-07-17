using System.Collections;
using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    public GameObject enemyPrefab;

    [Header("Ustawienia Spawnu")]
    public float spawnPosX = 12f;
    public float spawnRangeY = 4.5f;

    [Header("Czas")]
    public float startDelay = 1f;
    public float spawnInterval = 0.7f;

    [Header("Narastanie trudnosci")]
    [SerializeField] private bool increaseSpawnOverTime = true;
    [SerializeField] private float spawnIntervalDecreasePerSecond = 0.015f;
    [SerializeField] private float minimumSpawnInterval = 0.18f;

    private float elapsedTime;

    private void Start()
    {
        StartCoroutine(SpawnLoop());
    }

    private IEnumerator SpawnLoop()
    {
        if (startDelay > 0f)
            yield return new WaitForSeconds(startDelay);

        while (true)
        {
            SpawnRandomEnemy();

            float currentInterval = GetCurrentSpawnInterval();
            yield return new WaitForSeconds(currentInterval);
            elapsedTime += currentInterval;
        }
    }

    private float GetCurrentSpawnInterval()
    {
        if (!increaseSpawnOverTime)
            return Mathf.Max(0.01f, spawnInterval);

        float acceleratedInterval = spawnInterval - (elapsedTime * spawnIntervalDecreasePerSecond);
        return Mathf.Max(minimumSpawnInterval, acceleratedInterval);
    }

    private void SpawnRandomEnemy()
    {
        if (enemyPrefab == null)
            return;

        float randomY = Random.Range(-spawnRangeY, spawnRangeY);
        Vector3 spawnPos = new Vector3(spawnPosX, randomY, 0f);

        Instantiate(enemyPrefab, spawnPos, enemyPrefab.transform.rotation);
    }
}
