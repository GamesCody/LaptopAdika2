using UnityEngine;

public class PlayerController : MonoBehaviour
{
    // --- ZMIENNE RUCHU I STRZELANIA ---
    public float moveSpeed = 5f;
    public GameObject projectilePrefab;
    
    // --- ZMIENNE ŻYCIA ---
    public int lives = 3;

    // Miejsce na Twoje 3 serduszka (podepniesz je w Inspektorze)
    public GameObject[] heartIcons; 

    public GameManager gameManager; 

    private Rigidbody2D rb;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        
        // Na start upewniamy się, że wszystkie serca są widoczne
        UpdateHeartsUI();
        
        Debug.Log("Start gry! Masz żyć: " + lives);
    }

    void Update()
    {
        // 1. LATANIE
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveY = Input.GetAxisRaw("Vertical");
        
        // Pamiętaj: na uczelni może być potrzebne samo .velocity zamiast .linearVelocity
        rb.linearVelocity = new Vector2(moveX * moveSpeed, moveY * moveSpeed);

        // 2. STRZELANIE
        if (Input.GetMouseButtonDown(0))
        {
            Instantiate(projectilePrefab, transform.position, Quaternion.identity);
        }
    }

    void OnTriggerEnter2D(Collider2D other)
    {
        if (other.CompareTag("Enemy"))
        {
            lives = lives - 1; 
            Destroy(other.gameObject);
            
            // AKTUALIZACJA SERDUSZEK PO TRAFIENIU
            UpdateHeartsUI();
            
            Debug.Log("Ała! Oberwałeś książką! Pozostałe życia: " + lives);

            if (lives <= 0)
            {
                Die();
            }
        }
    }

    // Nowa funkcja, która zarządza widocznością serc
    void UpdateHeartsUI()
    {
        for (int i = 0; i < heartIcons.Length; i++)
        {
            // Jeśli numer serca (np. 0, 1, 2) jest mniejszy niż liczba żyć, to je pokazujemy
            if (i < lives)
            {
                heartIcons[i].SetActive(true);
            }
            else
            {
                // W przeciwnym razie serce znika z ekranu
                heartIcons[i].SetActive(false);
            }
        }
    }

    void Die()
    {
        Debug.Log("GAME OVER - Student nie zdał egzaminu!");

        if (gameManager != null)
        {
            gameManager.GameOver(); // Włącza ekran Game Over
        }

        gameObject.SetActive(false);
    }
}