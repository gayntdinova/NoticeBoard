namespace NoticeBoard.Application.Dto.Responses;

public record AdvertisementsResponse(
    IReadOnlyList<AdvertisementResponse> Items,
    long TotalCount,
    int Page,
    int PageSize);
