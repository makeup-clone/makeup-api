# makeup-api

Серверна частина інтернет-магазину косметики MakeUp: ASP.NET Core Web API (.NET 10), PostgreSQL через EF Core, ASP.NET Core Identity та JWT у HttpOnly cookies. Клієнт — `makeup-web` (React + Vite), який працює з API через cookies (`credentials: 'include'`).

## Технології

| Пакет | Призначення |
|---|---|
| ASP.NET Core 10, Swashbuckle | Web API, Swagger UI (лише Development) |
| EF Core 10 + Npgsql | доступ до PostgreSQL, міграції |
| ASP.NET Core Identity | користувачі й ролі (ключі `long`) |
| JwtBearer | JWT-автентифікація з cookie `access_token` |
| Google.Apis.Auth | перевірка Google ID token |
| Riok.Mapperly | мапінг сутностей на моделі (source generator) |
| FluentValidation | валідація вхідних моделей |
| SkiaSharp | конвертація зображень у WebP |
| MailKit | надсилання листів через SMTP |

## Запуск

```bash
dotnet build MakeUp.Api/MakeUp.Api.slnx
dotnet run --project MakeUp.Api/MakeUp.Api --launch-profile http
```

API слухає `http://localhost:5234`, Swagger: `/swagger`. Під час старту автоматично застосовуються міграції (`MigrateAsync`) і виконується ідемпотентний seed. Тестуйте на локальному PostgreSQL, а не на спільній базі.

Нова міграція:

```bash
dotnet ef migrations add <Name> --project MakeUp.Api/Infrastructure --startup-project MakeUp.Api/MakeUp.Api
```

## Конфігурація

| Ключ | Призначення |
|---|---|
| `ConnectionStrings:DefaultConnection` | рядок підключення PostgreSQL |
| `Jwt:Key`, `Jwt:Issuer`, `Jwt:Audience` | підпис і перевірка JWT |
| `GoogleAuth:ClientId` | audience для Google ID token |
| `Smtp:*` | `Host`, `Port`, `UseSsl`, `StartTls`, `Username`, `Password`, `FromEmail`, `FromName` |
| `PublicBaseUrl` | база для повних URL зображень (за замовчуванням `http://localhost:5234`) |
| `WebUrl` | CORS origin фронтенду (за замовчуванням `http://localhost:5173`) |
| `DirImageName` | папка зображень (`images`), роздається як `/images` |
| `DefaultUserImage` | аватар за замовчуванням |

Секрети (рядок підключення, JWT-ключ, SMTP-пароль) не комітьте — тримайте їх у user secrets або змінних середовища.

## Архітектура

```
MakeUp.Api (хост)  ──►  Infrastructure  ──►  Application  ──►  Domain
```

- **Domain** — сутності (`BaseEntity<T>` з `Id`, `IsDeleted`, `DateCreated`; категорії, товари, бренди, варіанти, зображення, атрибути, відгуки, кошик, обране, refresh-токени, коди підтвердження, Identity), константи (`Roles`, `CookieConstants`, `CodeConfiguration`, `SmtpSettings`), enum `VerificationPurpose`.
- **Application** — `IAppDbContext`, інтерфейси й сервіси (`AuthService`, `JwtTokenService`, `CookieService`, `CategoryService`, `ProductService`, `AdminProductService`, `BrandService`, `ImageService`, `SmtpEmailService`, `EmailTemplateService`, `EmailVerificationService`, `VerificationCodeService`), моделі запитів/відповідей, мапери Mapperly, валідатори FluentValidation, ресурси локалізації (`SharedResources`: `uk`, `en`).
- **Infrastructure** — `AppDbContext` (`IdentityDbContext` з ключами `long`), конфігурація моделі, soft delete, міграції, `DbSeeder` і seed JSON (embedded resources).
- **MakeUp.Api** — контролери та `Program.cs`: DI, Identity, JWT, CORS, Swagger, локалізація, статичні файли, міграції й seed під час старту.

Правила:

- Контролери тонкі: валідація → один виклик сервісу через інтерфейс → HTTP-відповідь. Бізнес-логіка — у `Application/Services`.
- Доступ до даних лише через `IAppDbContext`. Сутності з контролерів не повертаються — лише моделі, змаплені Mapperly.
- DI: сервіси `Scoped`, мапери `Singleton`, валідатори — `AddValidatorsFromAssemblyContaining`.
- Помилки бізнес-правил (`InvalidOperationException`) → `409 Conflict`; не знайдено → `404`; помилки валідації → `ValidationProblem`.

## Soft delete

Записи з бази фізично не видаляються. Усі сутності, що успадковують `BaseEntity<long>` (тобто мають `public bool IsDeleted { get; set; }`), видаляються логічно:

1. **Видалення.** Сервіси викликають звичайний `Remove()` / `RemoveRange()`. `AppDbContext` перевизначає `SaveChanges`/`SaveChangesAsync`: кожен запис у стані `Deleted` переводиться в `Unchanged`, і в базу йде лише `UPDATE ... SET "IsDeleted" = true`. Інші колонки (зокрема зовнішні ключі) не змінюються.
2. **Каскад.** Каскад EF спрацьовує для завантажених (tracked) залежних записів, і вони теж позначаються `IsDeleted`. Тому сервіс має завантажити залежні дані перед видаленням. `AdminProductService.DeleteProductAsync` завантажує зображення, варіанти, відгуки, кошики й обране товару.
3. **Читання.** На кожну таку сутність накладено глобальний фільтр `!IsDeleted` (`HasQueryFilter`), тому видалені записи не повертаються жодним запитом, не враховуються в перевірках (унікальність slug, «є підкатегорії / товари») і не підвантажуються через `Include`. Таблиця зв'язків `ProductAttributeValues` не має `IsDeleted`; її фільтр приховує зв'язки видаленого товару або значення атрибута.
4. **Перегляд видалених.** Використовуйте `IgnoreQueryFilters()`. Так зроблено в `DbSeeder`: seed не створює повторно записи, які адміністратор видалив.
5. **Унікальні індекси** `(ProductId, Sku)` варіантів, `(UserId, ProductId)` кошика й обраного — фільтровані (`WHERE "IsDeleted" = false`, міграція `SoftDeleteFilteredIndexes`), тому SKU видаленого варіанта можна використати знову.
6. **Файли зображень** при видаленні товару чи зображення лишаються на диску, щоб запис можна було відновити. Файли видаляються лише тоді, коли збереження нового товару не вдалося.
7. **Відновлення** — встановити `IsDeleted = false` (наприклад, SQL-запитом). Окремого ендпоінта поки немає.

Користувачі (`UserEntity`, Identity) не успадковують `BaseEntity`. Для них `IsDeleted` перевіряється вручну: під час входу, refresh і валідації JWT (`OnTokenValidated`). Refresh-токени й коди підтвердження теж позначаються `IsDeleted` (ротація, вихід, прострочення).

## Функціонал

### Категорії

Дерево через `ParentId` (`Name`, `UrlSlug`, `Priority`). `CategoryService` завантажує всі категорії, сортує за `Priority`, а `CategoryMapper.MapChildren` будує дерево. Адмін-CRUD перевіряє унікальний `UrlSlug`, існування батька й відсутність циклів. Він не дає видалити категорію, у якої є активні підкатегорії чи товари. Видалення логічне.

### Товари

`ProductEntity` має бренд, категорію, описи (короткий, повний, спосіб застосування), рейтинг і кількість відгуків, а також варіанти (`Sku`, `Volume`, `Price`, `OldPrice`, `Quantity`), зображення з пріоритетом, атрибути (`ProductAttribute` → `AttributeValue` → `ProductAttributeValue`) і відгуки з відповідями.

- Публічно: список усіх товарів і товари категорії (`ProductItemDto`: головне зображення, дані першого варіанта).
- Адмін: список з пошуком, фільтрами за категорією й брендом і пагінацією (`pageSize` ≤ 100), картка, створення й оновлення через `multipart/form-data`. Варіанти з `id` оновлюються, без `id` створюються, а відсутні в запиті видаляються (soft delete). Зображення: `existingImageIds` задає порядок, `newImages` — нові файли (≤ 10 загалом, ≤ 10 МБ), прибрані позначаються `IsDeleted`. Зображення конвертуються у WebP до 1200×1200 з якістю 85. Ціни з форм парсяться з крапкою (інваріантна культура).

### Бренди

Публічний список брендів (`api/brands`).

### Автентифікація

- Реєстрація (`multipart/form-data` з аватаром), вхід email+пароль з «запам'ятати мене», вхід через Google (потрібен підтверджений email; зовнішній логін прив'язується до існуючого користувача або створюється новий).
- Access-токен JWT (15 хв) у HttpOnly cookie `access_token`. API читає його з cookie, а не із заголовка `Authorization`.
- Refresh-токен у cookie `refresh_token`. У базі зберігається SHA-256 хеш, токен ротується при кожному `auth/refresh` (старий позначається `IsDeleted`). Термін: 30 днів із «запам'ятати мене», інакше 1 день і сесійна cookie.
- Ролі: `Admin`, `User`. Адмін-ендпоінти захищені `[Authorize(Roles = Roles.Admin)]`.

### Підтвердження email і відновлення пароля

6-значний код на пошту (`VerificationCode`): зберігається хеш, діє 15 хв, максимум 5 спроб, діє лише останній виданий код. Після скидання пароля користувач входить автоматично. HTML листа будує `EmailTemplateService`, надсилає `SmtpEmailService`.

### Зображення

`ImageService` (SkiaSharp) декодує будь-який формат, зменшує зображення до заданих меж (без збільшення), кодує у WebP і зберігає в `DirImageName`. Повертає повний URL через `PublicBaseUrl`. `DeleteImage` бере лише ім'я файлу (`Path.GetFileName`) — захист від path traversal.

### Локалізація

Повідомлення API локалізовані (`SharedResources.uk/en.resx`), культура за замовчуванням — `uk`.

## Ендпоінти

| Метод | Маршрут | Доступ | Опис |
|---|---|---|---|
| GET | `/api/categories` | всі | дерево категорій |
| GET | `/api/admin/categories/{id}` | Admin | категорія (без дітей) |
| POST | `/api/admin/categories` | Admin | створення (`multipart/form-data`) |
| PUT | `/api/admin/categories/{id}` | Admin | оновлення |
| DELETE | `/api/admin/categories/{id}` | Admin | soft delete; 409, якщо є підкатегорії чи товари |
| GET | `/api/admin/products?search=&categoryId=&brandId=&page=&pageSize=` | Admin | `PagedResult<AdminProductListItemModel>` |
| GET | `/api/admin/products/{id}` | Admin | товар з варіантами й зображеннями |
| POST | `/api/admin/products` | Admin | створення (`multipart/form-data`) |
| PUT | `/api/admin/products/{id}` | Admin | оновлення |
| DELETE | `/api/admin/products/{id}` | Admin | soft delete товару, зображень, варіантів, відгуків, кошиків, обраного |
| GET | `/api/brands` | всі | список брендів |
| GET | `/api/products` | всі | список товарів |
| GET | `/api/products/get-by-categoryId?categoryId=` | всі | товари категорії |
| POST | `/api/auth/register` | всі | реєстрація |
| POST | `/api/auth/login` | всі | вхід |
| POST | `/api/auth/google-login` | всі | вхід через Google |
| POST | `/api/auth/logout` | всі | вихід |
| POST | `/api/auth/refresh` | всі | ротація токенів |
| GET | `/api/auth/profile` | авторизовані | профіль |
| GET | `/api/auth/auth-test` | авторизовані | тестовий |
| POST | `/api/auth/request-code`, `/api/auth/confirm-code` | всі | підтвердження email |
| POST | `/api/auth/reset-password/request-code`, `/api/auth/reset-password/reset` | всі | відновлення пароля |
| POST | `/api/SmtpTest` | всі | тестовий лист |
| POST / DELETE | `/api/TestImage/Upload`, `/api/TestImage/Delete` | всі | демо завантаження зображень |

## Схема даних

- `tblCategories` — дерево через `ParentId`, 1:N з товарами.
- `tblProducts`, `tblBrands`, `tblProductVariants` (`Sku` унікальний серед активних варіантів товару), `tblProductImages`, `tblProductAttributes` → `tblAttributeValues` → `tblProductAttributeValues` (складений ключ), `tblReviews` (відповіді через `ParentId`).
- `tblCarts`, `tblFavorites` — унікальна пара `UserId` + `ProductId` серед активних записів; бізнес-логіки ще немає.
- `tbl_RefreshToken`, `tbl_VerificationCodes`, таблиці Identity.
- Усі таблиці сутностей `BaseEntity` мають `IsDeleted` і `DateCreated`.

## Seed

`DbSeeder.SeedAllAsync` під час кожного старту додає ролі, користувачів, категорії, бренди, товари, відгуки, атрибути, їхні значення, зв'язки й варіанти з `Infrastructure/Seed/Data/*.json`. Seed ідемпотентний: існування перевіряється з `IgnoreQueryFilters()`, тож видалені (soft delete) записи не відновлюються. Помилки seed логуються і не зупиняють запуск.

## Продакшен

API працює на порту 8254 за nginx (домен `salo.itstep.click`, ліміт завантаження 200 МБ).

## Обмеження

- Немає тестових проєктів і CI.
- Немає ендпоінтів для перегляду й відновлення видалених записів.
- Кошик, обране й замовлення ще не реалізовані; бренди й атрибути не мають адмін-CRUD.
