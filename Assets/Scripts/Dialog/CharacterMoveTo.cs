using UnityEngine;

public class CharacterMoveTo : MonoBehaviour
{
    [SerializeField] private CharacterActionRunner actionRunner;

    private void Awake()
    {
        if (actionRunner == null)
            actionRunner = GetComponent<CharacterActionRunner>();

        if (actionRunner == null)
            actionRunner = gameObject.AddComponent<CharacterActionRunner>();
    }

    public void MoveToTarget(Vector3 target, float duration)
    {
        if (actionRunner == null)
            return;

        actionRunner.MoveToTarget(target, duration);
    }
}
