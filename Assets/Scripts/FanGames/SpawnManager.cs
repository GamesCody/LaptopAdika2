using UnityEngine;

public class SpawnManager : MonoBehaviour
{
    public GameObject enemyPrefab;

    [Header("Ustawienia Spawnu")]
    public float spawnPosX = 12f;      // Zmieniamy z 10 na 12, żeby mieć pewność, że to poza ekranem
    public float spawnRangeY = 4.5f;   // Zakres góra-dół
    
    [Header("Czas")]
    public float startDelay = 1f;
    public float spawnInterval = 0.7f; // Twoje 30 sekund będzie teraz intensywne!

    void Start()
    {
        InvokeRepeating("SpawnRandomEnemy", startDelay, spawnInterval);
    }

    void SpawnRandomEnemy()
    {
        // Losujemy wysokość
        float randomY = Random.Range(-spawnRangeY, spawnRangeY);

        // Używamy zmiennej spawnPosX zamiast wpisanej na sztywno liczby
        Vector3 spawnPos = new Vector3(spawnPosX, randomY, 0);

        Instantiate(enemyPrefab, spawnPos, enemyPrefab.transform.rotation);
    }
}