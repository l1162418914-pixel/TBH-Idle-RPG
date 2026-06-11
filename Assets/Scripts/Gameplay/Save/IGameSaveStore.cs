namespace TBH.CQ.Gameplay.Save
{
    public interface IGameSaveStore
    {
        bool HasSave { get; }
        GameSaveDocument LoadOrCreate();
        void Write(GameSaveDocument document);
        void Flush();
    }
}
