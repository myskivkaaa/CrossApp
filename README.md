# CrossApp
Наскрізний проєкт з крос-платформного програмування.

Предметна область: Склад. 
Сутності: Product (товар), StockBatch (партія), Warehouse (склад), Movement (переміщення). 
Призначення: облік залишків товарів по партіях.

## Запуск
dotnet build
dotnet run --project src/Cli

## Середовище
.NET SDK 10.0, Windows x64

## Порівняння розмірів Self-Contained публікацій
- **win-x64:** 153 МБ
- **linux-x64:** 157 МБ

## Структура Solution
CrossApp/
│
├── CrossApp.sln
├── README.md
├── .gitignore
├── data/
│   ├── catalog.json
│   └── sample.csv
└── src/
    ├── Core/        # Бібліотека класів (доменна модель, DTO, імпорт, сховища, сервіси)
    │   ├── Core.csproj
    │   ├── Abstractions/
    │   │   └── ICatalogStore.cs
    │   ├── Domain/
    │   │   └── Product.cs
    │   ├── Dto/
    │   │   ├── ImportResult.cs
    │   │   └── ProductDto.cs
    │   ├── Import/
    │   │   └── ProductCsvImporter.cs
    │   ├── Services/
    │   │   └── CatalogService.cs
    │   ├── Storage/
    │   │   ├── CachingCatalogStore.cs
    │   │   ├── FileCatalogStore.cs
    │   │   ├── InMemoryCatalogStore.cs
    │   │   └── StoreFactory.cs
    │   ├── EnvironmentInfo.cs
    │   └── SampleData.cs
    └── Cli/         # Консольний клієнт (Composition Root, сценарії, демонстрація)
        ├── Cli.csproj
        └── Program.cs


## Порівняння режимів публікації (RID)

| RID | Режим | Розмір publish | Потрібен runtime |
| :--- | :--- | :--- | :--- |
| `win-x64` | self-contained | ~76.85 МБ | ні |
| `win-x64` | framework-dependent | ~0.19 МБ | так (.NET 10) |
| `linux-x64` | self-contained | ~157 МБ | ні |


## Інваріанти доменної моделі (Лабораторна робота 4)
Обов'язковий рядковий ключ: Поля Id та Sku не можуть бути порожніми чи складатися лише з пробілів (ArgumentException).

Коректність кількості: Початковий залишок при створенні та значення для приходу/видачі мають бути невід'ємними / більшими за нуль (ArgumentOutOfRangeException).

Контроль стану складу: Неможливо видати більшу кількість товару, ніж є на поточному залишку (InvalidOperationException).

Переходи статусів: Статус товару може змінюватися лише за допустимими бізнес-правилами через switch expression (з Draft у Active/Discontinued).

## Архітектура сервісного шару та сховищ (Лабораторна робота 5)
Інтерфейс сховища (ICatalogStore): Абстракція над способом зберігання даних (методи List, GetById, Add, Update, Remove, FindBy).

Реалізації сховищ:

InMemoryCatalogStore (робота в оперативній пам'яті на основі Dictionary).

FileCatalogStore (зберігання на диск у форматі JSON з кешуванням та дозавантаженням).

Декоратор (CachingCatalogStore): Огортає інше сховище для оптимізації доступу через локальний кеш у пам'яті.

Сервісний шар (CatalogService): Інкапсулює бізнес-операції та залежить виключно від абстракції (ICatalogStore) через ін'єкцію в конструкторі.

Composition Root: Точка входу в Program.cs, де за допомогою аргументів командного рядка (--file, --cache) або фабрики StoreFactory створюються та зв'язуються конкретні об'єкти.

## Лабораторна робота №6: Доменні події, делегати Action/Func, лямбди

### Реалізований функціонал:
1. **Доменні події у `Core`**: 
   - Створено `enum CatalogChangeKind` (`Added`, `Received`, `Issued`, `Removed`)
   - Створено клас даних події `CatalogChangedEventArgs` (успадкований від `EventArgs`)
   - Додано подію `event EventHandler<CatalogChangedEventArgs>? Changed` у `CatalogService` та приватний метод підняття `OnChanged` після успішних операцій
2. **Підписки в `Cli`**:
   - Підписано локальний метод `OnCatalogChanged`, який виводить події в консоль та записує їх у файл `logs/app.log`
   - Додано другого підписника у вигляді лямбда-виразу із замиканням над лічильником `changes`
   - Продемонстровано відписку (`-=`) та сценарій відмови (коли виняток зупиняє підняття події)
3. **Використання `Func`**:
   - Реалізовано метод `FindAll` (і `FindBy`) із сигнатурою `Func<Product, bool>` для гнучкої фільтрації даних
4. **Додаткові завдання**:
   - Реалізовано інтерфейс `INotificationSink` з альтернативними реалізаціями `ConsoleSink` та `FileSink`.
   - Додано метод імпорту `ImportProducts` із параметром `Action<string> reportSkipped` для обробки помилок імпорту..

## Коли виконується запит і чому Count() дає різні результати:
У нашому коді оператори LINQ (такі як Where чи Select) побудовані на базі відкладеного виконання (Deferred Execution), тому вони не обробляють дані в момент їх оголошення. Запит реально запускається лише тоді, коли відбувається перебирання елементів або викликається завершальний оператор на кшталт Count() чи ToList(). Саме тому два виклики query.Count() до і після додавання нового елемента до джерела дали різні числа: під час другого виклику запит перерахував уже оновлену колекцію.

### Лаб7
Відкладене виконання (Deferred Execution): Оператори LINQ (Where, Select) не виконуються в момент їх оголошення, а запускаються під час ітерації чи виклику завершальних методів на кшталт Count(). Саме тому виклики Count() до і після зміни джерела дають різні результати.   
   Порівняння синтаксису запитів: Методний синтаксис (Method Syntax) використовує ланцюжки лямбда-виразів і є зручнішим для динамічних запитів, тоді як синтаксис запитів (Query Syntax) нагадує SQL і є більш читабельним при складному групуванні чи об'єднанні даних.

### 9 лабораторна робота: Шляхи, JSON, конфігурація та Secrets

# Мета роботи
Забезпечення кросплатформності застосунку: усунення абсолютних Windows-шляхів з програмного коду, запобігання збереженню паролів й конфіденційних даних у Git-репозиторії за допомогою `user-secrets`, реалізація завантаження налаштувань із файлу `appsettings.json` з можливістю їх перевизначення змінними середовища, а також імпорт та експорт колекції у форматі JSON.

# Профілі конфігурації
* **Development** (за замовчуванням): використовує `appsettings.json` та `appsettings.Development.json` з детальним рівнем логування (`MinimumLevel: Debug`).
* **Production**: призначений для розгорнутого застосунку, де налаштування та секрети передаються через змінні середовища ОС або спеціалізовані сховища.

# Таблиця ключів конфігурації
| Ключ конфігурації | Джерело за замовчуванням | Опис параметра |
| :--- | :--- | :--- |
| `EnvironmentName` | `appsettings.json` | Поточний профіль середовища (Development / Production). |
| `Logging:MinimumLevel` | `appsettings.json` / `appsettings.Development.json` | Мінімальний рівень логування. |
| `Storage:DataPath` | `appsettings.json` | Каталог для збереження файлу даних (`data`). |
| `Storage:FileName` | `appsettings.json` | Назва файлу даних (`items.json`). |
| `Integration:ApiKey` | `user-secrets` / зм. середовища | Навчальний конфіденційний ключ інтеграції. |

# Приклади запуску та перевизначення налаштувань

1. **Базовий запуск (експорт даних):**
   ```powershell
   dotnet run --project src/Cli -- export


# 10 Лабораторна робота: Minimal API, CRUD, валідація, OpenAPI (Scalar)

## Опис проєкту
Цей проєкт реалізує веб-шар (`src/Api`) на базі **ASP.NET Core Minimal API** для доменного каталогу (`src/Core`), що використовувався в попередніх лабораторних роботах. Інтерфейс документований за допомогою **OpenAPI** та інтерактивного середовища **Scalar UI**.

## Порт та запуск
Застосунок зафіксовано на порту **5080**.

Команда для запуску API:
dotnet run --project src/Api --urls http://localhost:5080


Доступ до інтерактивної документації Scalar UI у браузері:
http://localhost:5080/scalar/v1

## Лабораторна робота 11 (EF Core + SQLite)

Рядок підключення задається у `src/Api/appsettings.json` через `ConnectionStrings:AppDb` (шлях будується від `ContentRootPath` до `data/app.db`)

# Міграції
```bash
dotnet ef migrations add <НазваМіграції> --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api
   Як скинути БДВидалити файл src/Api/data/app.db (та *.db-shm, *.db-wal, якщо є) і виконати dotnet ef database update --project src/Infrastructure --startup-project src/Api

## Лабораторна робота 12 — Blazor-клієнт (`src/Web`)

- **Режим і де виконується код:** обрано **Interactive Server** (`--interactivity Server --all-interactive`). C#-код компонентів і `ProductsApiClient` виконуються на сервері `Web`, а браузер отримує оновлення UI через SignalR[cite: 2]. Запити до API через `HttpClient` ідуть між серверами (`server-to-server`), тому CORS тут не спрацьовує, але політику **CORS** у `src/Api` налаштовано для можливих браузерних клієнтів (наприклад, Blazor WebAssembly або іншого origin).
- **Архітектура:** `src/Web` не посилається на `src/Infrastructure`, не містить рядка підключення до БД та не дублює доменну бізнес-логіку.

### Конфігурація
- `src/Web/appsettings.json` -> `"Api": { "BaseUrl": "http://localhost:5080" }`
- `src/Api/appsettings.json` -> `"Cors": { "WebOrigin": "http://localhost:5090" }`

### Запуск (два термінали)
1. API (порт `5080`): dotnet run --project src/Api --urls http://localhost:5080
2. Web (порт 5090): dotnet run --project src/Web --urls http://localhost:5090

### Маршрути та виклики API

| Сторінка / маршрут | Дія / виклик API | Статуси відповіді |
| --- | --- | --- |
| `/products` | `GET /api/products` | `200 OK` (або помилка підключення при недоступному API) |
| `/products/new` | `POST /api/products` | `201 Created`, `400 Bad Request` (помилки валідації) |
| `/products/{Id}` | `GET /api/products/{id}`, `PUT /api/products/{id}` | `200 OK`, `400 Bad Request`, `404 Not Found` |

## Лабораторна робота 13
## Архітектура

Проєкт побудовано за принципом спрямування залежностей всередину — до доменної моделі:

- `Core` — доменні сутності, інваріанти, інтерфейси сховищ та доменні винятки (не залежить від жодного іншого проєкту, EF Core чи ASP.NET).
- `Infrastructure` -> `Core` — робота з базою даних SQLite через EF Core (`AppDbContext`, міграції, реалізації сховищ).
- `Api` -> `Core`, `Infrastructure` — Minimal API, DTO, мапінг, обробка помилок (ProblemDetails) та конфігурація DI.
- `Cli` -> `Core`, `Infrastructure` — консольний клієнт.
- `Web` -> HTTP-контракт `Api` — клієнтський застосунок на Blazor (працює з API через DTO).
- `Core.Tests` -> `Core` — модульні тести доменної логіки.

## Міграції бази даних (EF Core)

Оскільки `AppDbContext` та міграції винесені в `src/Infrastructure`, команди `dotnet ef` виконуються із зазначенням проєкту міграцій та стартового проєкту:


dotnet ef migrations add <MigrationName> --project src/Infrastructure --startup-project src/Api
dotnet ef database update --project src/Infrastructure --startup-project src/Api

## Версіонування API та еволюція контракту (додаткове 13)

* Актуальна версія REST API доступна за префіксом `/api/v1/...` (наприклад, `/api/v1/products`).
* При зворотно-сумісних змінах (нові необов'язкові поля у відповідях або запитах) маршрут залишається в межах `v1`.
* Якщо контракт змінюється незворотно (видалення/перейменування полів, зміна типів або правил валідації), вводиться нова версія `/api/v2/...`, а `v1` позначається як застаріла (`deprecated`) на перехідний період перед виведенням з експлуатації, щоб клієнти (`Web`, зовнішні інтеграції) встигли оновитися без різкого падіння.

### Лабораторна 14-----------

## Запуск у Docker

### Основні команди
- `docker compose up --build -d` — збірка образу та запуск контейнера у фоні
- `docker compose logs -f api` — перегляд логів сервісу `api` в реальному часі
- `docker compose ps` — перевірка стану контейнерів
- `docker compose down` — зупинка та видалення контейнера й мережі (дані в `./data` зберігаються)
- `docker compose down -v` — зупинка з видаленням named volumes

### Адреса API та налаштування
- Перевірка стану з хоста: `http://localhost:8080/health`
- Endpoints API: `http://localhost:8080/api/v1/products` (Scalar/OpenAPI увімкнені в середовищі `Development`)
- Якщо порт `8080` зайнятий: змініть `API_PORT` у локальному `.env` (наприклад, `API_PORT=8081`) або ліву частину в `ports` у `docker-compose.yml` (`"8081:8080"`)

### Міграції та робота з Web
- Міграції бази даних застосовуються автоматично при старті застосунку в `Program.cs` через `Database.Migrate()`
- `Web`-клієнт звертається до контейнера за базовою адресою з конфігурації (`http://localhost:8080` з хоста або `http://api:8080` у спільній мережі Docker), а дозволений origin задається через `Cors:WebOrigin`

### Багатоплатформна збірка (`buildx`)
- `docker buildx build --platform linux/amd64,linux/arm64 -t crossapp-api:latest .` — збірка образу одночасно під архітектури `x86_64` (`linux/amd64`, більшість ПК/серверів) та `ARM64` (`linux/arm64`, наприклад Apple Silicon або ARM-сервери)