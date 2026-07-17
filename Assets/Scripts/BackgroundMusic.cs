using UnityEngine;

public class BackgroundMusic : MonoBehaviour
{
    private void Awake()
    {
        if (transform.parent == null)
            DontDestroyOnLoad(gameObject);
    }
}
