using UnityEngine;

public class PlayerController : MonoBehaviour
{
    [Header("Ruch i strzelanie")]
    public float moveSpeed = 5f;
    public GameObject projectilePrefab;

    [Header("Widocznosc gracza")]
    [SerializeField] private Vector2 startPosition = new Vector2(-3.5f, -2f);
    [SerializeField] private Vector2 minimumVisibleScale = new Vector2(0.09f, 0.09f);
    [SerializeField] private int sortingOrder = 10;

    [Header("Zycie")]
    public int lives = 3;
    public GameObject[] heartIcons;
    public GameManager gameManager;

    private Rigidbody2D rb;
    private SpriteRenderer spriteRenderer;

    private void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        spriteRenderer = GetComponent<SpriteRenderer>();

        EnsureVisibleSetup();
        UpdateHeartsUI();

        Debug.Log("Start gry! Masz zyc: " + lives);
    }

    private void Update()
    {
        float moveX = Input.GetAxisRaw("Horizontal");
        float moveY = Input.GetAxisRaw("Vertical");

        if (rb != null)
            rb.linearVelocity = new Vector2(moveX * moveSpeed, moveY * moveSpeed);

        if (Input.GetMouseButtonDown(0) && projectilePrefab != null)
            Instantiate(projectilePrefab, transform.position, Quaternion.identity);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || !other.CompareTag("Enemy"))
            return;

        lives -= 1;
        Destroy(other.gameObject);
        UpdateHeartsUI();

        Debug.Log("Ala! Oberwales ksiazka! Pozostale zycia: " + lives);

        if (lives <= 0)
            Die();
    }

    private void EnsureVisibleSetup()
    {
        Vector3 localScale = transform.localScale;
        localScale.x = Mathf.Max(localScale.x, minimumVisibleScale.x);
        localScale.y = Mathf.Max(localScale.y, minimumVisibleScale.y);
        localScale.z = 1f;
        transform.localScale = localScale;

        transform.position = new Vector3(startPosition.x, startPosition.y, 0f);

        if (spriteRenderer == null)
            return;

        spriteRenderer.enabled = true;
        spriteRenderer.sortingOrder = sortingOrder;

        Color color = spriteRenderer.color;
        color.a = 1f;
        spriteRenderer.color = color;
    }

    private void UpdateHeartsUI()
    {
        if (heartIcons == null)
            return;

        for (int i = 0; i < heartIcons.Length; i++)
        {
            if (heartIcons[i] == null)
                continue;

            heartIcons[i].SetActive(i < lives);
        }
    }

    private void Die()
    {
        Debug.Log("GAME OVER - Student nie zdal egzaminu!");

        if (gameManager != null)
            gameManager.GameOver();

        gameObject.SetActive(false);
    }
}
