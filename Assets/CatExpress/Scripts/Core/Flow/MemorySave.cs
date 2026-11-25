using System;

namespace CatExpress.Core.Flow
{
    public sealed class MemorySave : ISaveService
    {
        private SaveData data = new SaveData();
        public SaveData Load() => data.Copy();
        public void Save(SaveData value)
        {
            if (value == null) throw new ArgumentNullException(nameof(value));
            data = value.Copy();
        }
    }
}
