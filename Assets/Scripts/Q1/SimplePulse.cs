using UnityEngine;

public class SimplePulse : MonoBehaviour
{
    [SerializeField] private float pulseAmount = 0.1f;
    [SerializeField] private float pulseSpeed = 2f;

    private Vector3 startScale;

    private void Start()
    {
        startScale = transform.localScale;
    }

    private void Update()
    {
        float scaleOffset = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
        transform.localScale = startScale * scaleOffset;
    }
}
