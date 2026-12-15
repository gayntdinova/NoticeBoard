namespace NoticeBoard.Application.Dto.Responses;

public record CreateAdvertisementResponse(
    AdvertisementResponse Advertisement,
    string EditKey);
