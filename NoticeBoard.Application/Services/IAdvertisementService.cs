using FluentResults;
using NoticeBoard.Application.Dto.Requests;
using NoticeBoard.Application.Dto.Responses;

namespace NoticeBoard.Application.Services;

public interface IAdvertisementService
{
    Task<Result<AdvertisementsResponse>> GetAllAsync(GetAdvertisementsRequest request);
    Task<Result<AdvertisementResponse>> GetByIdAsync(Guid id);
    Task<Result<CreateAdvertisementResponse>> CreateAsync(CreateAdvertisementRequest request);
    Task<Result> UpdateAsync(Guid id, string editKey, UpdateAdvertisementRequest request);
    Task<Result> DeleteAsync(Guid id, string editKey);
}
