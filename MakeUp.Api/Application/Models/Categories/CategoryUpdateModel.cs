namespace Application.Models.Categories;

public class CategoryUpdateModel : CategoryCreateModel
{
    /// <summary>
    /// Видалити поточне зображення (ігнорується, якщо передано нове).
    /// </summary>
    public bool RemoveImage { get; set; }
}
