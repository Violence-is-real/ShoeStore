# ООО «Обувь» — WPF-приложение на C#

Приложение переведено на **C# + WPF (.NET Framework 4.8)**. Для работы с данными используется **Entity Framework 6** и модель **ADO.NET Entity Data Model (Database First)**. Вызовы к модели выполняются через `Data/Core.cs`:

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

Имя базы данных — `ShoeStore`, имя контекста EDM — `ShoeStoreEntities`.

## Что находится в проекте

- `ShoeStore.sln` — решение Visual Studio.
- `ShoeStore/ShoeStore.csproj` — WPF-проект под .NET Framework 4.8.
- `ShoeStore/Data/Core.cs` — единая точка доступа к EF-контексту.
- `ShoeStore/LoginWindow.xaml` — вход и гостевой режим.
- `ShoeStore/MainWindow.xaml` — каталог, поиск, фильтрация и сортировка.
- `ShoeStore/ProductEditWindow.xaml` — добавление и редактирование товаров.
- `ShoeStore/OrdersWindow.xaml` — список заказов.
- `ShoeStore/OrderEditWindow.xaml` — добавление и редактирование заказов.
- `ShoeStore/Database/ShoeStore_CreateDatabase.sql` — создание SQL Server базы, таблиц, связей, индексов и загрузка исходных данных.
- `ShoeStore/Images/` — логотип, иконки и фотографии товаров.

## Подключение SQL Server и ADO.NET EDM

В текущем окружении нет Visual Studio и SQL Server, поэтому EDMX-файл должен быть создан в Visual Studio после импорта SQL-скрипта. Это соответствует Database First: структура базы добавляется в проект через ADO.NET Entity Data Model.

1. Установите SQL Server Express LocalDB (или используйте установленный SQL Server).
2. Откройте `ShoeStore/Database/ShoeStore_CreateDatabase.sql` в SQL Server Management Studio или окне запроса SQL Server Object Explorer и выполните весь скрипт. Он создаст БД `ShoeStore`, 11 таблиц, внешние ключи, индексы и исходные записи.
3. Откройте `ShoeStore.sln` в Visual Studio 2019/2022. Восстановите NuGet-пакеты проекта (EntityFramework 6.4.4).
4. В обозревателе решений нажмите правой кнопкой на проект `ShoeStore` → **Добавить** → **Создать элемент** → **Данные** → **Модель ADO.NET Entity Data Model**.
5. Назовите файл **`ShoeStoreModel.edmx`** и выберите **EF Designer из базы данных**.
6. Создайте подключение к `(localdb)\MSSQLLocalDB`, выберите базу **`ShoeStore`** и сохраните строку подключения под именем **`ShoeStoreEntities`**.
7. Отметьте все таблицы схемы `dbo`. Оставьте включённым «Pluralize or singularize generated object names». В качестве пространства имён модели укажите **`ShoeStore`**. Если Visual Studio предложит выбрать генератор, выберите **EF 6.x DbContext Generator**.
8. Завершите мастер. Он создаст EDMX и классы контекста/сущностей. Класс контекста должен называться `ShoeStoreEntities`; именно его использует `Core.cs`.
9. Проверьте, что строка подключения `ShoeStoreEntities` в `App.config` указывает на ваш экземпляр SQL Server и базу `ShoeStore`.
10. Соберите решение и запустите его.

Если используется не LocalDB, поменяйте только `data source` в строке подключения `ShoeStoreEntities` на имя своего SQL Server. Состав таблиц менять не требуется.

## Учётные записи

Пароли для демонстрации соответствуют импортированным исходным данным. В таблице `Users` хранится SHA-256-хеш пароля.

| Роль | Логин | Пароль |
|---|---|---|
| Администратор | `94d5ous@gmail.com` | `uzWC67` |
| Менеджер | `1diph5e@tutanota.com` | `8ntwUp` |
| Авторизированный клиент | `5d4zbu@tutanota.com` | `rwVDh9` |

## Возможности

- Гость и авторизированный клиент: просмотр каталога.
- Менеджер: поиск по атрибутам товара, фильтр по поставщику, сортировка по остатку, просмотр заказов.
- Администратор: возможности менеджера, добавление, редактирование и удаление товаров и заказов.
- Удаление товара запрещено, если он входит хотя бы в один заказ.
- При скидке свыше 15% строка каталога выделяется зелёным цветом; при нулевом остатке — голубым.
- Размеры и остатки вводятся в формате `37:2, 38:4`.
- В форме редактирования товара одновременно открывается только одно окно.

## Примечание по исходным данным

В исходном файле заказов присутствует невозможная дата `30.02.2025`. Для этой записи дата заказа перенесена в SQL Server как `NULL`; корректную дату следует уточнить по первичному документу.
