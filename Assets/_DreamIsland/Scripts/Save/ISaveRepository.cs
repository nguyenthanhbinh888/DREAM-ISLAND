namespace DreamIsland.Save
{
    /// <summary>
    /// Storage abstraction for GameSaveData persistence.
    /// </summary>
    public interface ISaveRepository
    {
        string SavePath { get; }
        bool Exists();
        bool TrySave(GameSaveData data, out string errorMessage);
        bool TryLoad(out GameSaveData data, out string errorMessage);
        bool TryDelete(out string errorMessage);
    }
}
