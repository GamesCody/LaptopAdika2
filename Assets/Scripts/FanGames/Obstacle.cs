using UnityEngine;

public class Obstacle : MonoBehaviour
{
    // Zmienne do ustawienia prędkości (będą widoczne w Unity)
    public float minSpeed = 3f;
    public float maxSpeed = 7f;

    [Header("Ustawienia Życia")]
    public int maxHealth = 3; // Książka wytrzyma dokładnie 2 strzały
    private int currentHealth;

    // Funkcja Start uruchamia się raz, gdy książka pojawia się na ekranie
    void Start()
    {
        // Inicjalizacja punktów życia na starcie
        currentHealth = maxHealth;

        // 1. Pobieramy komponent fizyki (Rigidbody2D) z tego obiektu
        Rigidbody2D rb = GetComponent<Rigidbody2D>();

        // 2. Losujemy prędkość z przedziału min-max
        float currentSpeed = Random.Range(minSpeed, maxSpeed);

        // 3. Nadajemy prędkość w lewo (dlatego minus przy currentSpeed)
        // Vector2(X, Y) -> X to ruch poziomy, Y to pionowy (0 oznacza brak ruchu góra/dół)
        rb.linearVelocity = new Vector2(-currentSpeed, 0);

        // --- OPCJONALNE: LOSOWY ROZMIAR ---
        // Jeśli chcesz, żeby książki były różnej wielkości, odkomentuj (usuń //) poniższe linie:
        
        //float randomScale = Random.Range(0.8f, 1.2f);
        //transform.localScale = new Vector3(randomScale, randomScale, 1);
    }

    // Ta funkcja będzie wywoływana przez pocisk (Bullet.cs) po trafieniu
    public void TakeDamage(int damage)
    {
        currentHealth -= damage;

        // Jeśli punkty życia spadną do zera lub mniej, książka zostaje zniszczona
        if (currentHealth <= 0)
        {
            Die();
        }
    }

    void Die()
    {
        // Szukamy GameManagera na scenie i dodajemy punkt do wyniku
        GameManager gameManager = FindObjectOfType<GameManager>();
        if (gameManager != null)
        {
            gameManager.AddScore();
        }

        // Niszczymy obiekt książki
        Destroy(gameObject);
    }
}