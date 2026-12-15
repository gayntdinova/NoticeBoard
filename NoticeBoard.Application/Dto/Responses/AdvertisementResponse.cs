using NoticeBoard.Domain.Enums;

namespace NoticeBoard.Application.Dto.Responses;

public record AdvertisementResponse(
    Guid Id,
    string Title,
    string Description,
    double Price,
    AdvertisementCategory Category,
    string AuthorName,
    string ContactInfo,
    DateTimeOffset CreatedAt,
    DateTimeOffset? UpdatedAt);
