using UnityEngine;

namespace DreamIsland.Interaction
{
    /// <summary>
    /// Context passed from the interactor to an interactable target.
    /// </summary>
    public readonly struct InteractionContext
    {
        public GameObject Instigator { get; }
        public Vector2 Origin { get; }
        public Vector2 FacingDirection { get; }

        public InteractionContext(GameObject instigator, Vector2 origin, Vector2 facingDirection)
        {
            Instigator = instigator;
            Origin = origin;
            FacingDirection = facingDirection.sqrMagnitude > 0.001f ? facingDirection.normalized : Vector2.down;
        }
    }
}
