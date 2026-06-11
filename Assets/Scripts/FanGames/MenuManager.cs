using UnityEngine;
using UnityEngine.SceneManagement; // Ważne do zmiany scen

public class MenuManager : MonoBehaviour
{
    // Ta funkcja uruchomi grę
    public void StartGame()
    {
        // Upewnij się, że nazwa "Game" pasuje do nazwy Twojej sceny z grą!
        SceneManager.LoadScene("Game");
    }

    // Ta funkcja zamknie aplikację
    public void QuitGame()
    {
        Debug.Log("Zamykanie gry...");
        Application.Quit();
    }
}