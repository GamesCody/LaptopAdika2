using UnityEngine;

public class ObjectSpawner : MonoBehaviour
{
    public GameObject fallingObjectPrefab;
    private float spawnRate = 0.1f;

    void Start()
    {
        InvokeRepeating("SpawnObject", spawnRate, spawnRate);
    }

    void SpawnObject()
    {
        float randomX = Random.Range(-10f, 10f); // Dopasuj te wartości do szerokości swojej kamery
        Vector3 spawnPosition = new Vector3(randomX, 10f, 0f);
        Instantiate(fallingObjectPrefab, spawnPosition, Quaternion.identity);
    }
}