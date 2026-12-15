using FluentResults;
using NoticeBoard.Application.Dto.Requests;
using NoticeBoard.Application.Dto.Responses;

namespace NoticeBoard.Application.Services;

public class AdvertisementService : IAdvertisementService
{
    public Task<Result<AdvertisementsResponse>> GetAllAsync(GetAdvertisementsRequest request)
    {
        throw new NotImplementedException("Получение списка объявлений пока не реализовано.");
    }

    public Task<Result<AdvertisementResponse>> GetByIdAsync(Guid id)
    {
        throw new NotImplementedException("Получение объявления пока не реализовано.");
    }

    public Task<Result<CreateAdvertisementResponse>> CreateAsync(CreateAdvertisementRequest request)
    {
        throw new NotImplementedException("Создание объявления пока не реализовано.");
    }

    public Task<Result> UpdateAsync(Guid id, string editKey, UpdateAdvertisementRequest request)
    {
        throw new NotImplementedException("Изменение объявления пока не реализовано.");
    }

    public Task<Result> DeleteAsync(Guid id, string editKey)
    {
        throw new NotImplementedException("Удаление объявления пока не реализовано.");
    }
}
