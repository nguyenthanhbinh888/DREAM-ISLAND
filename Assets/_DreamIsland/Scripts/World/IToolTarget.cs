using DreamIsland.Inventory;
using UnityEngine;

namespace DreamIsland.World
{
    /// <summary>
    /// Outcome returned when PlayerToolController applies a tool to a world target.
    /// </summary>
    public readonly struct ToolInteractionResult
    {
        public bool Handled { get; }
        public bool Succeeded { get; }
        public string Message { get; }

        private ToolInteractionResult(bool handled, bool succeeded, string message)
        {
            Handled = handled;
            Succeeded = succeeded;
            Message = message ?? string.Empty;
        }

        public static ToolInteractionResult Success(string message = "") =>
            new ToolInteractionResult(true, true, message);

        public static ToolInteractionResult Fail(string message, bool handled = true) =>
            new ToolInteractionResult(handled, false, message);
    }

    /// <summary>
    /// World object that responds to Player tools (ResourceNode, FarmPlot, etc.).
    /// </summary>
    public interface IToolTarget
    {
        string DisplayName { get; }
        ToolType RequiredTool { get; }
        int Priority { get; }
        Transform TargetTransform { get; }
        ToolInteractionResult ApplyTool(ToolType tool, GameObject user);
    }
}
