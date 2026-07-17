using UnityEngine;
using UnityEngine.InputSystem;
using System;

public class CrabMiniGamePlayerController : MonoBehaviour
{
    private float horizontalInput;
    private float moveSpeed = 10f;
    private Rigidbody2D rb;
    private Animator animator; 
    private bool isFacingRight = true; 

    public static event Action OnPlayerDied;

    void Start()
    {
        rb = GetComponent<Rigidbody2D>();
        animator = GetComponent<Animator>(); // Pobieramy komponent Animator z postaci
    }

    void Update()
    {
        horizontalInput = 0f;

        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
            {
                horizontalInput = -1f;
            }
            else if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
            {
                horizontalInput = 1f;
            }
        }

        FlipSprite(); // Sprawdzamy czy obrócić postać w stronę ruchu
    }

    void FixedUpdate()
    {
        rb.linearVelocity = new Vector2(horizontalInput * moveSpeed, rb.linearVelocity.y);
        
        // Przekazujemy prędkość ruchu do parametru w Animatorze
        // Używamy Mathf.Abs, żeby wartość zawsze była dodatnia (zarówno dla biegu w lewo jak i w prawo)
        animator.SetFloat("xVelocity", Mathf.Abs(rb.linearVelocity.x));
    }

    void FlipSprite()
    {
        // Logika odwracania grafiki na osi X
        if ((horizontalInput < 0f && isFacingRight) || (horizontalInput > 0f && !isFacingRight))
        {
            isFacingRight = !isFacingRight;
            Vector3 localScale = transform.localScale;
            localScale.x *= -1f;
            transform.localScale = localScale;
        }
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision.gameObject.CompareTag("Object"))
        {
            OnPlayerDied?.Invoke();
            Destroy(gameObject);
        }
    }
}
