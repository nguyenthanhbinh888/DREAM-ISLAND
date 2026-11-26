namespace DreamIsland.Interaction
{
    /// <summary>
    /// Outcome returned after attempting an interaction.
    /// </summary>
    public readonly struct InteractionResult
    {
        public bool Succeeded { get; }
        public string Message { get; }

        public InteractionResult(bool succeeded, string message)
        {
            Succeeded = succeeded;
            Message = message ?? string.Empty;
        }

        public static InteractionResult Success(string message = "") => new InteractionResult(true, message);
        public static InteractionResult Failure(string message) => new InteractionResult(false, message);
    }
}
