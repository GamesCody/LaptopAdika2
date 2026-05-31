using UnityEngine;

/// <summary>
/// Przywraca bezpieczny stan wejścia po zmianie sceny bez kasowania postępu dialogów.
/// </summary>
public class GameSceneResetter : MonoBehaviour
{
    private void Awake()
    {
        InkDialogController.IsAnyDialogActive = false;
        Debug.Log("[GameSceneResetter] Zresetowano tylko stan runtime dialogu dla nowej sceny.");

        GameObject player = GameObject.FindWithTag("Player");
        if (player != null)
        {
            if (player.TryGetComponent<PlayerMovement>(out var movement))
                movement.enabled = true;

            if (player.TryGetComponent<CharacterController>(out var controller))
                controller.enabled = true;

            if (player.TryGetComponent<PlayerInteraction>(out var interaction))
                interaction.enabled = true;
        }
        else
        {
            Debug.LogWarning("[GameSceneResetter] Gracz nie znaleziony w scenie.");
        }

        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;
    }
}
