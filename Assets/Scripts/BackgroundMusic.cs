using UnityEngine;

public class BackgroundMusic : MonoBehaviour
{
    void Awake()
    {
        // Sprawia, że ten obiekt nie zostanie zniszczony podczas ładowania nowej sceny
        DontDestroyOnLoad(gameObject);
    }
}
