namespace CatExpress.Core.Flow
{
    public interface ISaveService
    {
        SaveData Load();
        void Save(SaveData data);
    }
}
