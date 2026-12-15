using System.Security.Cryptography;
using System.Text;
using FluentResults;
using NoticeBoard.Application.Dto.Requests;
using NoticeBoard.Application.Dto.Responses;
using NoticeBoard.Application.Repositories;
using NoticeBoard.Domain.Entities;
using NoticeBoard.SharedCore.Errors;

namespace NoticeBoard.Application.Services;

public class AdvertisementService(IAdvertisementRepository advertisementRepository) : IAdvertisementService
{
    public async Task<Result<AdvertisementsResponse>> GetAllAsync(GetAdvertisementsRequest request)
    {
        if (request.MinPrice.HasValue && request.MaxPrice.HasValue && request.MinPrice.Value > request.MaxPrice.Value)
            return Result.Fail<AdvertisementsResponse>(AppError.UnprocessableContent("Минимальная цена не должна превышать максимальную."));

        var (items, totalCount) = await advertisementRepository.GetAllAsync(request);
        return Result.Ok(new AdvertisementsResponse(
            items.Select(ToResponse).ToArray(), totalCount, request.Page, request.PageSize));
    }

    public async Task<Result<AdvertisementResponse>> GetByIdAsync(Guid id)
    {
        var advertisement = await advertisementRepository.GetByIdAsync(id);
        if (advertisement is null)
            return Result.Fail<AdvertisementResponse>(AppError.NotFound("Объявление не найдено."));

        return Result.Ok(ToResponse(advertisement));
    }

    public async Task<Result<CreateAdvertisementResponse>> CreateAsync(CreateAdvertisementRequest request)
    {
        var editKey = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var result = Advertisement.Create(
            request.Title, request.Description, request.Price, request.Category,
            request.AuthorName, request.ContactInfo, HashEditKey(editKey));
        if (result.IsFailed)
            return Result.Fail<CreateAdvertisementResponse>(result.Errors);

        await advertisementRepository.AddAsync(result.Value);

        return Result.Ok(new CreateAdvertisementResponse(ToResponse(result.Value), editKey));
    }

    public async Task<Result> UpdateAsync(Guid id, string editKey, UpdateAdvertisementRequest request)
    {
        var advertisement = await advertisementRepository.GetByIdAsync(id);
        if (advertisement is null)
            return Result.Fail(AppError.NotFound("Объявление не найдено."));

        if (string.IsNullOrWhiteSpace(editKey) || editKey.Length != 64)
            return Result.Fail(AppError.Forbidden("Неверный ключ редактирования."));
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(HashEditKey(editKey)),
                Encoding.UTF8.GetBytes(advertisement.EditKeyHash)))
            return Result.Fail(AppError.Forbidden("Неверный ключ редактирования."));

        var updateResult = advertisement.Update(
            request.Title, request.Description, request.Price, request.Category,
            request.AuthorName, request.ContactInfo);
        if (updateResult.IsFailed)
            return updateResult;

        await advertisementRepository.UpdateAsync(advertisement);
        return Result.Ok();
    }

    public async Task<Result> DeleteAsync(Guid id, string editKey)
    {
        var advertisement = await advertisementRepository.GetByIdAsync(id);
        if (advertisement is null)
            return Result.Fail(AppError.NotFound("Объявление не найдено."));

        if (string.IsNullOrWhiteSpace(editKey) || editKey.Length != 64)
            return Result.Fail(AppError.Forbidden("Неверный ключ редактирования."));
        if (!CryptographicOperations.FixedTimeEquals(
                Encoding.UTF8.GetBytes(HashEditKey(editKey)),
                Encoding.UTF8.GetBytes(advertisement.EditKeyHash)))
            return Result.Fail(AppError.Forbidden("Неверный ключ редактирования."));

        await advertisementRepository.DeleteAsync(advertisement);
        return Result.Ok();
    }

    private static string HashEditKey(string editKey) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(editKey)));

    private static AdvertisementResponse ToResponse(Advertisement advertisement) => new(
        advertisement.Id,
        advertisement.Title,
        advertisement.Description,
        advertisement.Price,
        advertisement.Category,
        advertisement.AuthorName,
        advertisement.ContactInfo,
        advertisement.CreatedAt,
        advertisement.UpdatedAt);
}
