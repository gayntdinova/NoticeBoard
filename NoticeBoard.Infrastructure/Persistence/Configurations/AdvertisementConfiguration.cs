using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;
using NoticeBoard.Domain.Entities;

namespace NoticeBoard.Infrastructure.Persistence.Configurations;

public class AdvertisementConfiguration : IEntityTypeConfiguration<Advertisement>
{
    public void Configure(EntityTypeBuilder<Advertisement> builder)
    {
        builder.ToTable("Advertisements");
        builder.HasKey(advertisement => advertisement.Id);

        builder.Property(advertisement => advertisement.Id)
            .HasConversion<string>()
            .ValueGeneratedNever();

        builder.Property(advertisement => advertisement.Title).HasMaxLength(120).IsRequired();
        builder.Property(advertisement => advertisement.Description).HasMaxLength(4000).IsRequired();
        builder.Property(advertisement => advertisement.Price).IsRequired();
        builder.Property(advertisement => advertisement.Category).HasConversion<int>().IsRequired();
        builder.Property(advertisement => advertisement.AuthorName).HasMaxLength(100).IsRequired();
        builder.Property(advertisement => advertisement.ContactInfo).HasMaxLength(300).IsRequired();
        builder.Property(advertisement => advertisement.EditKeyHash).HasMaxLength(64).IsRequired();

        var utcConverter = new ValueConverter<DateTimeOffset, DateTime>(
            value => value.UtcDateTime,
            value => new DateTimeOffset(DateTime.SpecifyKind(value, DateTimeKind.Utc)));

        builder.Property(advertisement => advertisement.CreatedAt).HasConversion(utcConverter).IsRequired();
        builder.Property(advertisement => advertisement.UpdatedAt).HasConversion(utcConverter);

        builder.HasIndex(advertisement => new { advertisement.CreatedAt, advertisement.Id });
        builder.HasIndex(advertisement => new { advertisement.Category, advertisement.CreatedAt, advertisement.Id });
    }
}
