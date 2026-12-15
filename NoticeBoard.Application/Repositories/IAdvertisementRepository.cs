using NoticeBoard.Application.Dto.Requests;
using NoticeBoard.Domain.Entities;

namespace NoticeBoard.Application.Repositories;

public interface IAdvertisementRepository
{
    Task<(IReadOnlyList<Advertisement> Items, long TotalCount)> GetAllAsync(GetAdvertisementsRequest request);
    Task<Advertisement?> GetByIdAsync(Guid id);
    Task AddAsync(Advertisement advertisement);
    Task UpdateAsync(Advertisement advertisement);
    Task DeleteAsync(Advertisement advertisement);
}
