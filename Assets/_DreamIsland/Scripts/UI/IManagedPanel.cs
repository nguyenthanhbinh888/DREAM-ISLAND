namespace DreamIsland.UI
{
    /// <summary>
    /// Uniform contract for UI panels managed in a modal/overlay stack.
    /// </summary>
    public interface IManagedPanel
    {
        string PanelId { get; }
        bool IsOpen { get; }
        void Open();
        void Close();
    }
}
