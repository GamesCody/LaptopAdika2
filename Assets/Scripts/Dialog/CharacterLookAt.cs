using UnityEngine;

public class CharacterLookAt : MonoBehaviour
{
    [SerializeField] private CharacterActionRunner actionRunner;

    private void Awake()
    {
        if (actionRunner == null)
            actionRunner = GetComponent<CharacterActionRunner>();

        if (actionRunner == null)
            actionRunner = gameObject.AddComponent<CharacterActionRunner>();
    }

    public void LookAtTarget(Transform target, float duration)
    {
        if (actionRunner == null || target == null)
            return;

        actionRunner.LookAtTarget(target, duration);
    }
}
