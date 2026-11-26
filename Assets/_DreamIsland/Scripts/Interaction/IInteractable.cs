using UnityEngine;

namespace DreamIsland.Interaction
{
    /// <summary>
    /// Contract for any world object the player can interact with.
    /// </summary>
    public interface IInteractable
    {
        string InteractionId { get; }
        string PromptText { get; }
        int Priority { get; }
        Transform InteractionTransform { get; }
        bool CanInteract(InteractionContext context, out string blockedReason);
        InteractionResult Interact(InteractionContext context);
    }
}
