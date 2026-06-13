using UnityEngine;

public class Bullet : MonoBehaviour
{
    [SerializeField] private float speed = 10f;
    [SerializeField] private float forcedScale = 1f;
    [SerializeField] private float forcedRadius = 1f;

    private void Awake()
    {
        transform.localScale = new Vector3(forcedScale, forcedScale, 1f);

        CircleCollider2D circleCollider = GetComponent<CircleCollider2D>();
        if (circleCollider != null)
            circleCollider.radius = forcedRadius;
    }

    private void Update()
    {
        transform.Translate(Vector2.right * speed * Time.deltaTime);
    }

    private void OnTriggerEnter2D(Collider2D other)
    {
        if (other == null || !other.CompareTag("Enemy"))
            return;

        Obstacle book = other.GetComponent<Obstacle>();

        if (book != null)
        {
            book.TakeDamage(1);
        }
        else
        {
            Destroy(other.gameObject);

            GameManager gameManager = FindAnyObjectByType<GameManager>();
            if (gameManager != null)
                gameManager.AddScore();
        }

        Destroy(gameObject);
    }

    private void OnBecameInvisible()
    {
        Destroy(gameObject);
    }
}
