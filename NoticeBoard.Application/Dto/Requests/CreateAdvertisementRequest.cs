using System.ComponentModel.DataAnnotations;
using NoticeBoard.Domain.Enums;

namespace NoticeBoard.Application.Dto.Requests;

public record CreateAdvertisementRequest
{
    [Required]
    [StringLength(120)]
    public required string Title { get; init; }

    [Required]
    [StringLength(4000)]
    public required string Description { get; init; }

    [Required]
    [Range(0d, double.MaxValue)]
    public double? Price { get; init; }

    [Required]
    [EnumDataType(typeof(AdvertisementCategory))]
    public AdvertisementCategory? Category { get; init; }

    [Required]
    [StringLength(100)]
    public required string AuthorName { get; init; }

    [Required]
    [StringLength(300)]
    public required string ContactInfo { get; init; }
}
