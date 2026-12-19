# Создание модели ADO.NET Entity Data Model

Эта процедура нужна один раз после выполнения SQL-файла `ShoeStore/Database/ShoeStore_CreateDatabase.sql`.

1. В Visual Studio откройте решение `ShoeStore.sln`.
2. Установите/восстановите NuGet-пакет `EntityFramework 6.4.4`.
3. В проекте `ShoeStore` выберите **Добавить → Создать элемент → Данные → Модель ADO.NET Entity Data Model**.
4. Имя файла: `ShoeStoreModel.edmx`.
5. Выберите **EF Designer из базы данных**.
6. Подключитесь к SQL Server `(localdb)\MSSQLLocalDB`, база — `ShoeStore`.
7. Имя строки подключения сохраните как `ShoeStoreEntities`.
8. Выберите все таблицы `dbo`, оставьте включённым pluralization, пространство имён модели — `ShoeStore`.
9. Если появится выбор T4-шаблона, примените **EF 6.x DbContext Generator**.
10. Убедитесь, что создан класс `ShoeStoreEntities`. Он вызывается из `Data/Core.cs`.

Контекст должен иметь конструктор, читающий строку подключения с именем `ShoeStoreEntities`. В этом проекте `Core.cs` намеренно использует короткий статический вариант из задания:

```csharp
using ShoeStore;

namespace ShoeStore.Data
{
    internal class Core
    {
        public static ShoeStoreEntities Context = new ShoeStoreEntities();
    }
}
```

Если мастер создал контекст в другом namespace, измените только директиву `using` в `Core.cs` или пространство имён модели в свойствах EDMX.
