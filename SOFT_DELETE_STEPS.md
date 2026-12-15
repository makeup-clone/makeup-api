# Soft delete: покрокова інструкція змін

Гілка `soft-delete` у `makeup-api`. Мета: записи не видаляються з бази, а позначаються `IsDeleted = true`.

## 0. Аналіз

1. Прочитано `spec.md` і `CLAUDE.md`.
2. Перевірено сутності в `Domain/Entities`. Усі вони, крім Identity і `ProductAttributeValueEntity`, успадковують `BaseEntity<long>` з полем `public bool IsDeleted { get; set; }`. Тому нова колонка не потрібна.
3. Знайдено всі місця видалення (`grep -rn "Remove"`):
   - `CategoryService.DeleteCategoryAsync`;
   - `AdminProductService` — видалення товару, а також прибраних варіантів і зображень під час оновлення.
4. Знайдено ризики:
   - унікальні індекси (`ProductId+Sku`, `UserId+ProductId` у кошику й обраному) конфліктуватимуть з видаленими рядками;
   - seed перевіряє існування записів і заново створював би видалені.

## 1. `Infrastructure/AppDbContext.cs` — механізм soft delete

1. Додано `using System.Linq.Expressions;`.
2. Додано метод `ApplySoftDeleteFilters(modelBuilder)` і виклик у кінці `OnModelCreating`. Для кожного типу, що реалізує `IEntity<long>`, він будує вираз `e => !e.IsDeleted` і реєструє його через `HasQueryFilter`. Після цього видалені записи не потрапляють у жоден запит.
3. Таблиця `ProductAttributeValueEntity` не має `IsDeleted`. Для неї додано окремий фільтр:
   ```csharp
   av.HasQueryFilter(pav => !pav.Product.IsDeleted && !pav.AttributeValue.IsDeleted);
   ```
   Він прибирає попередження EF про фільтр на обов'язковому зв'язку.
4. Перевизначено `SaveChanges(bool)` і `SaveChangesAsync(bool, CancellationToken)`. Обидва спершу викликають `MarkDeletedAsSoftDeleted()`.
5. `MarkDeletedAsSoftDeleted()`:
   - викликає `ChangeTracker.DetectChanges()`;
   - кожен запис `IEntity<long>` у стані `Deleted` переводить у `Unchanged`, ставить `IsDeleted = true` і позначає змінною лише цю властивість.

   У базу йде `UPDATE ... SET "IsDeleted" = true`, а зовнішні ключі не змінюються. Каскад EF для завантажених залежних записів теж переводить їх у `Deleted`, тож вони так само позначаються видаленими.
6. Додано константу `ActiveRowsFilter = "\"IsDeleted\" = false"` і `.HasFilter(ActiveRowsFilter)` до унікальних індексів:
   - `CartEntity (UserId, ProductId)`;
   - `FavoriteEntity (UserId, ProductId)`;
   - `ProductVariantEntity (ProductId, Sku)`.

## 2. `Application/Interfaces/IAppDbContext.cs`

Додано `DbSet<CartEntity> Carts` і `DbSet<FavoriteEntity> Favorites`. Вони потрібні, щоб при видаленні товару позначати видаленими його кошики й обране. В `AppDbContext` ці набори вже були.

## 3. `Application/Services/AdminProductService.cs`

1. Переписано `DeleteProductAsync`:
   - `Include` зображень, варіантів і відгуків, щоб каскад EF позначив їх видаленими;
   - кошики й обране товару завантажуються і передаються в `RemoveRange`;
   - прибрано `RemoveRange(entity.AttributeValues)`: зв'язки з атрибутами лишаються, їх приховує фільтр;
   - прибрано видалення файлів зображень з диска.
2. У `UpdateProductAsync` прибрано `DeleteFiles(removedImages...)`. Прибрані зображення й варіанти так само проходять через `Remove()`, тобто видаляються логічно, а файли лишаються.
3. Оновлено коментарі. `DeleteFiles` тепер використовується лише для відкату щойно завантажених файлів, якщо збереження не вдалося.

`CategoryService` не змінювався: його `Remove()` тепер автоматично працює як soft delete. Перевірки «є підкатегорії / товари» враховують лише активні записи.

## 4. `Infrastructure/Seed/DbSeeder.cs`

До всіх запитів, які збирають наявні ключі, додано `.IgnoreQueryFilters()`. Це запити до `Categories`, `Brands`, `Products`, `Reviews`, `ProductAttributes`, `AttributeValues`, `ProductAttributeValues` і `ProductVariants`. Тепер seed бачить і видалені записи та не створює їх заново.

## 5. Збірка

1. `dotnet build MakeUp.Api.slnx` не скопіював DLL, бо їх блокував запущений API. Компіляція при цьому пройшла.
2. Перевірка збіркою в окрему папку:
   ```bash
   dotnet build MakeUp.Api/MakeUp.Api.csproj -o <scratchpad>/build
   ```
   Результат: `Build succeeded`.

## 6. Міграція `SoftDeleteFilteredIndexes`

1. Перша спроба з `--no-build` взяла застарілу заблоковану DLL і згенерувала порожню міграцію. Її видалено, а снапшот повернуто через `git checkout`.
2. Міграцію згенеровано з окремою конфігурацією збірки, щоб обійти блокування:
   ```bash
   dotnet ef migrations add SoftDeleteFilteredIndexes --project Infrastructure --startup-project MakeUp.Api --configuration EfTemp
   ```
3. Вміст міграції: три унікальні індекси видаляються і створюються знову з `filter: "\"IsDeleted\" = false"`. Оновлено `AppDbContextModelSnapshot.cs`.
4. Тимчасові папки `bin/EfTemp` і `obj/EfTemp` видалено.
5. Міграцію не застосовано. Вона застосується автоматично (`MigrateAsync`) при наступному старті API.

## 7. Документація

1. `makeup-api/README.md` — повний опис архітектури, конфігурації, soft delete, функціоналу, ендпоінтів, схеми даних і seed.
2. `spec.md` — оновлено розділ «Soft delete», список міграцій і пункти 8 та 12 у «Ризиках».

## 8. Що перевірено, а що ні

- Перевірено: компіляція (збірка в окрему папку), вміст згенерованої міграції.
- Не перевірено: застосування міграції й поведінку на живій базі. Тестів у проєкті немає.

## Змінені файли

```
MakeUp.Api/Infrastructure/AppDbContext.cs
MakeUp.Api/Application/Interfaces/IAppDbContext.cs
MakeUp.Api/Application/Services/AdminProductService.cs
MakeUp.Api/Infrastructure/Seed/DbSeeder.cs
MakeUp.Api/Infrastructure/Migrations/20261215174843_SoftDeleteFilteredIndexes.cs (+ .Designer.cs)
MakeUp.Api/Infrastructure/Migrations/AppDbContextModelSnapshot.cs
README.md
../spec.md (поза git-репозиторієм)
```
