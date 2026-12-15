using FluentResults;
using NoticeBoard.Domain.Enums;
using NoticeBoard.SharedCore.Errors;

namespace NoticeBoard.Domain.Entities;

public class Advertisement
{
    public Guid Id { get; private init; }
    public string Title { get; private set; }
    public string Description { get; private set; }

    public double Price { get; private set; }

    public AdvertisementCategory Category { get; private set; }
    public string AuthorName { get; private set; }
    public string ContactInfo { get; private set; }
    public string EditKeyHash { get; private init; }
    public DateTimeOffset CreatedAt { get; private init; }
    public DateTimeOffset? UpdatedAt { get; private set; }

    private Advertisement(
        Guid id,
        string title,
        string description,
        double price,
        AdvertisementCategory category,
        string authorName,
        string contactInfo,
        string editKeyHash,
        DateTimeOffset createdAt,
        DateTimeOffset? updatedAt)
    {
        Id = id;
        Title = title;
        Description = description;
        Price = price;
        Category = category;
        AuthorName = authorName;
        ContactInfo = contactInfo;
        EditKeyHash = editKeyHash;
        CreatedAt = createdAt;
        UpdatedAt = updatedAt;
    }

    public static Result<Advertisement> Create(
        string title,
        string description,
        double price,
        AdvertisementCategory category,
        string authorName,
        string contactInfo,
        string editKeyHash)
    {
        if (string.IsNullOrWhiteSpace(title))
            return Result.Fail<Advertisement>(AppError.UnprocessableContent("Укажите заголовок объявления."));
        if (string.IsNullOrWhiteSpace(description))
            return Result.Fail<Advertisement>(AppError.UnprocessableContent("Укажите описание объявления."));
        if (string.IsNullOrWhiteSpace(authorName))
            return Result.Fail<Advertisement>(AppError.UnprocessableContent("Укажите имя автора."));
        if (string.IsNullOrWhiteSpace(contactInfo))
            return Result.Fail<Advertisement>(AppError.UnprocessableContent("Укажите контактные данные."));
        if (string.IsNullOrWhiteSpace(editKeyHash))
            return Result.Fail<Advertisement>(AppError.UnprocessableContent("Укажите хеш ключа редактирования."));

        title = title.Trim();
        description = description.Trim();
        authorName = authorName.Trim();
        contactInfo = contactInfo.Trim();

        if (title.Length > 120)
            return Result.Fail<Advertisement>(AppError.UnprocessableContent("Заголовок не должен превышать 120 символов."));
        if (description.Length > 4000)
            return Result.Fail<Advertisement>(AppError.UnprocessableContent("Описание не должно превышать 4000 символов."));
        if (authorName.Length > 100)
            return Result.Fail<Advertisement>(AppError.UnprocessableContent("Имя автора не должно превышать 100 символов."));
        if (contactInfo.Length > 300)
            return Result.Fail<Advertisement>(AppError.UnprocessableContent("Контактные данные не должны превышать 300 символов."));
        if (!double.IsFinite(price) || price < 0)
            return Result.Fail<Advertisement>(AppError.UnprocessableContent("Цена должна быть конечным неотрицательным числом."));
        if (!Enum.IsDefined(category))
            return Result.Fail<Advertisement>(AppError.UnprocessableContent("Указана недопустимая категория."));

        return Result.Ok(new Advertisement(
            Guid.NewGuid(), title, description, price, category, authorName, contactInfo,
            editKeyHash, DateTimeOffset.UtcNow, null));
    }

    public Result Update(
        string title,
        string description,
        double price,
        AdvertisementCategory category,
        string authorName,
        string contactInfo)
    {
        if (string.IsNullOrWhiteSpace(title))
            return Result.Fail(AppError.UnprocessableContent("Укажите заголовок объявления."));
        if (string.IsNullOrWhiteSpace(description))
            return Result.Fail(AppError.UnprocessableContent("Укажите описание объявления."));
        if (string.IsNullOrWhiteSpace(authorName))
            return Result.Fail(AppError.UnprocessableContent("Укажите имя автора."));
        if (string.IsNullOrWhiteSpace(contactInfo))
            return Result.Fail(AppError.UnprocessableContent("Укажите контактные данные."));

        title = title.Trim();
        description = description.Trim();
        authorName = authorName.Trim();
        contactInfo = contactInfo.Trim();

        if (title.Length > 120)
            return Result.Fail(AppError.UnprocessableContent("Заголовок не должен превышать 120 символов."));
        if (description.Length > 4000)
            return Result.Fail(AppError.UnprocessableContent("Описание не должно превышать 4000 символов."));
        if (authorName.Length > 100)
            return Result.Fail(AppError.UnprocessableContent("Имя автора не должно превышать 100 символов."));
        if (contactInfo.Length > 300)
            return Result.Fail(AppError.UnprocessableContent("Контактные данные не должны превышать 300 символов."));
        if (!double.IsFinite(price) || price < 0)
            return Result.Fail(AppError.UnprocessableContent("Цена должна быть конечным неотрицательным числом."));
        if (!Enum.IsDefined(category))
            return Result.Fail(AppError.UnprocessableContent("Указана недопустимая категория."));

        if (Title == title && Description == description && Price == price &&
            Category == category && AuthorName == authorName && ContactInfo == contactInfo)
        {
            return Result.Ok();
        }

        Title = title;
        Description = description;
        Price = price;
        Category = category;
        AuthorName = authorName;
        ContactInfo = contactInfo;
        UpdatedAt = DateTimeOffset.UtcNow;
        return Result.Ok();
    }
}
