using UnityEngine;

[DisallowMultipleComponent]
public class PlayerForgeInteractor : MonoBehaviour
{
    public float interactPadding = 0.1f;

    void Update()
    {
        if (!WasInteractPressedThisFrame())
        {
            return;
        }

        var nearestInteractable = FindNearestInteractable();
        if (nearestInteractable != null)
        {
            nearestInteractable.Interact(gameObject);
        }
    }

    IPlayerInteractable FindNearestInteractable()
    {
        IPlayerInteractable nearest = null;
        float nearestDistance = float.PositiveInfinity;
        int nearestPriority = int.MinValue;
        Vector2 playerPosition = transform.position;

        foreach (var interactable in PlayerInteractableRegistry.Active)
        {
            if (interactable == null)
            {
                continue;
            }

            if (!interactable.IsPlayerInRange(playerPosition, interactPadding))
            {
                continue;
            }

            float distance = interactable.DistanceTo(playerPosition);
            int priority = GetInteractionPriority(interactable);
            bool isHigherPriority = priority > nearestPriority;
            bool isSamePriorityButCloser = priority == nearestPriority && distance <= nearestDistance;
            if (isHigherPriority || isSamePriorityButCloser)
            {
                nearest = interactable;
                nearestDistance = distance;
                nearestPriority = priority;
            }
        }

        return nearest;
    }

    int GetInteractionPriority(IPlayerInteractable interactable)
    {
        if (interactable is DroppedWeaponInteractable)
        {
            return 100;
        }

        return 0;
    }

    bool WasInteractPressedThisFrame()
    {
        if (TryGetNewInputSystemInteractPressed())
        {
            return true;
        }

        try
        {
            return Input.GetKeyDown(KeyCode.E);
        }
        catch (System.InvalidOperationException)
        {
            return false;
        }
    }

    bool TryGetNewInputSystemInteractPressed()
    {
        var assemblies = System.AppDomain.CurrentDomain.GetAssemblies();
        foreach (var asm in assemblies)
        {
            var keyboardType = asm.GetType("UnityEngine.InputSystem.Keyboard");
            if (keyboardType == null)
            {
                continue;
            }

            var currentProp = keyboardType.GetProperty("current");
            if (currentProp == null)
            {
                continue;
            }

            var current = currentProp.GetValue(null);
            if (current == null)
            {
                return false;
            }

            return WasKeyPressedThisFrame(keyboardType, current, "eKey");
        }

        return false;
    }

    bool WasKeyPressedThisFrame(System.Type keyboardType, object keyboard, string propertyName)
    {
        var keyProp = keyboardType.GetProperty(propertyName);
        if (keyProp == null)
        {
            return false;
        }

        var keyControl = keyProp.GetValue(keyboard);
        if (keyControl == null)
        {
            return false;
        }

        var wasPressedThisFrameProp = keyControl.GetType().GetProperty("wasPressedThisFrame");
        if (wasPressedThisFrameProp == null)
        {
            return false;
        }

        var pressed = wasPressedThisFrameProp.GetValue(keyControl);
        return pressed is bool wasPressedThisFrame && wasPressedThisFrame;
    }
}
