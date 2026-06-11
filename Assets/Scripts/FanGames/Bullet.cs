using UnityEngine;

public class Bullet : MonoBehaviour
{
    public float speed = 10f;

    void Update()
    {
        // 1. Ruch pocisku w prawą stronę
        transform.Translate(Vector2.right * speed * Time.deltaTime);
    }

    // 2. Co się dzieje, gdy w coś uderzy (działa, bo zaznaczyliśmy Is Trigger)
    void OnTriggerEnter2D(Collider2D other)
    {
        // Sprawdzamy, czy trafiliśmy w obiekt z tagiem "Enemy" (Twoja książka)
        if (other.CompareTag("Enemy"))
        {
            // Szukamy skryptu Obstacle na trafionej książce
            Obstacle book = other.GetComponent<Obstacle>();

            if (book != null)
            {
                // Jeśli książka ma skrypt, zadajemy jej 1 punkt obrażeń
                // Funkcja TakeDamage w skrypcie książki sama doda punkt i ją zniszczy, gdy HP wyniesie 0!
                book.TakeDamage(1);
            }
            else
            {
                // Awaryjne niszczenie i dodanie punktu, gdyby jakaś książka na scenie NIE miała skryptu Obstacle
                Destroy(other.gameObject);
                GameManager gameManager = FindAnyObjectByType<GameManager>();
                if (gameManager != null)
                {
                    gameManager.AddScore();
                }
            }

            // Zniszcz pocisk (siebie) – pocisk zawsze znika po trafieniu w przeszkodę
            Destroy(gameObject);
        }
    }

    // 3. Sprzątanie: Zniszcz pocisk, jeśli wyleci poza ekran (żeby nie zapychać pamięci)
    void OnBecameInvisible()
    {
        Destroy(gameObject);
    }
}