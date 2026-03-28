using System.Collections.Generic;

public static class PlayerInteractableRegistry
{
    static readonly List<IPlayerInteractable> ActiveInteractables = new List<IPlayerInteractable>();

    public static IReadOnlyList<IPlayerInteractable> Active => ActiveInteractables;

    public static void Register(IPlayerInteractable interactable)
    {
        if (interactable != null && !ActiveInteractables.Contains(interactable))
        {
            ActiveInteractables.Add(interactable);
        }
    }

    public static void Unregister(IPlayerInteractable interactable)
    {
        ActiveInteractables.Remove(interactable);
    }
}
