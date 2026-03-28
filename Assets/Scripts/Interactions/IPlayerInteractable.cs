using UnityEngine;

public interface IPlayerInteractable
{
    float DistanceTo(Vector2 worldPosition);
    bool IsPlayerInRange(Vector2 worldPosition, float extraRange);
    void Interact(GameObject interactor);
}
