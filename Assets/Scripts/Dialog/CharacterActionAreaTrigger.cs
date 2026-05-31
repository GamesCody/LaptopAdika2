using UnityEngine;

[RequireComponent(typeof(Collider))]
public class CharacterActionAreaTrigger : MonoBehaviour
{
    [SerializeField] private CharacterActionSequence actionSequence;
    [SerializeField] private bool triggerOnce = true;
    [SerializeField] private bool triggerOnEnter = true;
    [SerializeField] private bool triggerOnExit = false;

    private bool hasTriggered = false;

    private void Reset()
    {
        Collider col = GetComponent<Collider>();
        if (col != null)
            col.isTrigger = true;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (!triggerOnEnter || !other.CompareTag("Player"))
            return;

        TryTrigger();
    }

    private void OnTriggerExit(Collider other)
    {
        if (!triggerOnExit || !other.CompareTag("Player"))
            return;

        TryTrigger();
    }

    private void TryTrigger()
    {
        if (triggerOnce && hasTriggered)
            return;

        hasTriggered = true;

        if (actionSequence != null)
            actionSequence.Play();
    }
}
