using System.Collections.Generic;
using UnityEngine;

public class DialogActionTrigger : MonoBehaviour
{
    [System.Serializable]
    public class DialogAction
    {
        public string triggerLine;
        public GameObject targetCharacter;
        public CharacterAction[] actions;
    }

    [System.Serializable]
    public class CharacterAction
    {
        public enum ActionType
        {
            LookAt,
            MoveTo,
            Idle,
            ChangeCamera,
            Toggle,
            EnablePickable,
            DisableComponent,
            EnableComponent,
            DestroyObject
        }

        public ActionType actionType;
        public Transform target;
        public Camera cameraToActivate;
        public GameObject toggleObject;
        public GameObject pickableObject;
        public GameObject targetGameObject;
        public string componentName;
        public float duration = 1f;
    }

    [SerializeField] private List<DialogAction> dialogActions = new List<DialogAction>();

    void OnEnable()
    {
        InkDialogController.dialogLineChanged += OnDialogLineChanged;
    }

    void OnDisable()
    {
        InkDialogController.dialogLineChanged -= OnDialogLineChanged;
    }

    void OnDialogLineChanged(string line, string speaker)
    {
        foreach (var action in dialogActions)
        {
            if (action == null || string.IsNullOrWhiteSpace(action.triggerLine) || string.IsNullOrWhiteSpace(line))
                continue;

            if (line.Trim().Contains(action.triggerLine.Trim()))
                ExecuteAction(action);
        }
    }

    void ExecuteAction(DialogAction action)
    {
        if (action.targetCharacter == null)
        {
            Debug.LogWarning("[DialogActionTrigger] Target character is null!");
            return;
        }

        if (action.actions == null)
            return;

        foreach (var charAction in action.actions)
        {
            switch (charAction.actionType)
            {
                case CharacterAction.ActionType.LookAt:
                    ExecuteLookAt(action.targetCharacter, charAction.target, charAction.duration);
                    break;

                case CharacterAction.ActionType.MoveTo:
                    ExecuteMoveTo(action.targetCharacter, charAction.target, charAction.duration);
                    break;

                case CharacterAction.ActionType.Idle:
                    Debug.Log($"[DialogActionTrigger] {action.targetCharacter.name} idle action");
                    break;

                case CharacterAction.ActionType.ChangeCamera:
                    ExecuteChangeCamera(charAction.cameraToActivate);
                    break;

                case CharacterAction.ActionType.Toggle:
                    ExecuteToggle(charAction.toggleObject);
                    break;

                case CharacterAction.ActionType.EnablePickable:
                    ExecuteEnablePickable(charAction.pickableObject);
                    break;

                case CharacterAction.ActionType.DisableComponent:
                    ExecuteDisableComponent(charAction.targetGameObject, charAction.componentName);
                    break;

                case CharacterAction.ActionType.EnableComponent:
                    ExecuteEnableComponent(charAction.targetGameObject, charAction.componentName);
                    break;

                case CharacterAction.ActionType.DestroyObject:
                    ExecuteDestroyObject(charAction.targetGameObject);
                    break;
            }
        }
    }

    void ExecuteLookAt(GameObject character, Transform target, float duration)
    {
        var lookAt = character.GetComponent<CharacterLookAt>();
        if (lookAt == null)
            lookAt = character.AddComponent<CharacterLookAt>();

        lookAt.LookAtTarget(target, duration);
        Debug.Log($"[DialogActionTrigger] {character.name} looking at {target.name}");
    }

    void ExecuteMoveTo(GameObject character, Transform target, float duration)
    {
        var moveTo = character.GetComponent<CharacterMoveTo>();
        if (moveTo == null)
            moveTo = character.AddComponent<CharacterMoveTo>();

        moveTo.MoveToTarget(target.position, duration);
        Debug.Log($"[DialogActionTrigger] {character.name} moving to {target.name}");
    }

    void ExecuteChangeCamera(Camera newCamera)
    {
        if (newCamera == null)
        {
            Debug.LogWarning("[DialogActionTrigger] Camera to activate is null!");
            return;
        }

        Camera mainCamera = Camera.main;
        if (mainCamera != null)
        {
            mainCamera.gameObject.SetActive(false);
            Debug.Log($"[DialogActionTrigger] Main camera disabled: {mainCamera.name}");
        }

        newCamera.gameObject.SetActive(true);
        Debug.Log($"[DialogActionTrigger] Camera changed to: {newCamera.name}");
    }

    void ExecuteToggle(GameObject toggleObject)
    {
        if (toggleObject == null)
        {
            Debug.LogWarning("[DialogActionTrigger] Toggle object is null!");
            return;
        }

        IToggleable toggleable = toggleObject.GetComponent<IToggleable>();
        if (toggleable != null)
        {
            toggleable.Toggle();
            Debug.Log($"[DialogActionTrigger] Toggled {toggleObject.name} - IsActive: {toggleable.IsActive()}");
        }
        else
        {
            Debug.LogWarning($"[DialogActionTrigger] {toggleObject.name} nie ma IToggleable component!");
        }
    }

    void ExecuteEnablePickable(GameObject pickableObject)
    {
        if (pickableObject == null)
        {
            Debug.LogWarning("[DialogActionTrigger] Pickable object is null!");
            return;
        }

        Pickable pickable = pickableObject.GetComponent<Pickable>();
        if (pickable != null)
        {
            pickable.enabled = true;
            pickableObject.SetActive(true);
            Debug.Log($"[DialogActionTrigger] Enabled Pickable component: {pickableObject.name}");
        }
        else
        {
            Debug.LogWarning($"[DialogActionTrigger] {pickableObject.name} nie ma Pickable component!");
        }
    }

    void ExecuteDisableComponent(GameObject target, string componentName)
    {
        if (target == null)
        {
            Debug.LogWarning("[DialogActionTrigger] Target GameObject is null!");
            return;
        }

        if (string.IsNullOrEmpty(componentName))
        {
            Debug.LogWarning("[DialogActionTrigger] Component name is empty!");
            return;
        }

        var component = target.GetComponent(componentName);
        if (component != null && component is Behaviour behaviour)
        {
            behaviour.enabled = false;
            Debug.Log($"[DialogActionTrigger] Disabled component '{componentName}' on {target.name}");
        }
        else
        {
            Debug.LogWarning($"[DialogActionTrigger] Component '{componentName}' nie znaleziony na {target.name}");
        }
    }

    void ExecuteEnableComponent(GameObject target, string componentName)
    {
        if (target == null)
        {
            Debug.LogWarning("[DialogActionTrigger] Target GameObject is null!");
            return;
        }

        if (string.IsNullOrEmpty(componentName))
        {
            Debug.LogWarning("[DialogActionTrigger] Component name is empty!");
            return;
        }

        var component = target.GetComponent(componentName);
        if (component != null && component is Behaviour behaviour)
        {
            behaviour.enabled = true;
            Debug.Log($"[DialogActionTrigger] Enabled component '{componentName}' on {target.name}");
        }
        else
        {
            Debug.LogWarning($"[DialogActionTrigger] Component '{componentName}' nie znaleziony na {target.name}");
        }
    }

    void ExecuteDestroyObject(GameObject target)
    {
        if (target == null)
        {
            Debug.LogWarning("[DialogActionTrigger] DestroyObject: target is null!");
            return;
        }

        Debug.Log($"[DialogActionTrigger] Destroying object: {target.name}");
        Destroy(target);
    }
}
