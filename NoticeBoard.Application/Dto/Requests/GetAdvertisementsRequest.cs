using System.ComponentModel.DataAnnotations;
using NoticeBoard.Domain.Enums;

namespace NoticeBoard.Application.Dto.Requests;

public record GetAdvertisementsRequest
{
    [StringLength(120)]
    public string? Search { get; init; }

    [EnumDataType(typeof(AdvertisementCategory))]
    public AdvertisementCategory? Category { get; init; }

    [Range(0d, double.MaxValue)]
    public double? MinPrice { get; init; }

    [Range(0d, double.MaxValue)]
    public double? MaxPrice { get; init; }

    [Range(1, int.MaxValue)]
    public int Page { get; init; } = 1;

    [Range(1, 100)]
    public int PageSize { get; init; } = 20;

}
