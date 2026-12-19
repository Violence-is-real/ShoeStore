using ShoeStore;

namespace ShoeStore.Data
{
    // Единая точка доступа к модели Entity Framework, созданной через ADO.NET EDM.
    internal class Core
    {
        public static ShoeStoreEntities Context = new ShoeStoreEntities();
    }
}
