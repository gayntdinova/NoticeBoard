using System.Data;
using Microsoft.EntityFrameworkCore;
using NoticeBoard.Application.Dto.Requests;
using NoticeBoard.Application.Repositories;
using NoticeBoard.Domain.Entities;
using NoticeBoard.Infrastructure.Persistence;

namespace NoticeBoard.Infrastructure.Repositories;

public class AdvertisementRepository(NoticeBoardDbContext dbContext) : IAdvertisementRepository
{
    public async Task<(IReadOnlyList<Advertisement> Items, long TotalCount)> GetAllAsync(
        GetAdvertisementsRequest request)
    {
        var query = dbContext.Advertisements.AsNoTracking();

        if (!string.IsNullOrWhiteSpace(request.Search))
        {
            var search = request.Search.Trim();
            query = query.Where(advertisement =>
                advertisement.Title.Contains(search) || advertisement.Description.Contains(search));
        }

        if (request.Category.HasValue)
            query = query.Where(advertisement => advertisement.Category == request.Category.Value);
        if (request.MinPrice.HasValue)
            query = query.Where(advertisement => advertisement.Price >= request.MinPrice.Value);
        if (request.MaxPrice.HasValue)
            query = query.Where(advertisement => advertisement.Price <= request.MaxPrice.Value);

        return await dbContext.Database.CreateExecutionStrategy().ExecuteAsync(async () =>
        {
            await using var transaction = await dbContext.Database.BeginTransactionAsync(IsolationLevel.Serializable);

            var totalCount = await query.SumAsync(advertisement => 1L);
            var items = await query
                .OrderByDescending(advertisement => advertisement.CreatedAt)
                .ThenByDescending(advertisement => advertisement.Id)
                .Skip(checked((request.Page - 1) * request.PageSize))
                .Take(request.PageSize)
                .ToListAsync();

            await transaction.CommitAsync();
            return ((IReadOnlyList<Advertisement>)items, totalCount);
        });
    }

    public Task<Advertisement?> GetByIdAsync(Guid id) =>
        dbContext.Advertisements.SingleOrDefaultAsync(advertisement => advertisement.Id == id);

    public async Task AddAsync(Advertisement advertisement)
    {
        dbContext.Advertisements.Add(advertisement);
        await dbContext.SaveChangesAsync();
    }

    public async Task UpdateAsync(Advertisement advertisement)
    {
        dbContext.Advertisements.Update(advertisement);
        await dbContext.SaveChangesAsync();
    }

    public async Task DeleteAsync(Advertisement advertisement)
    {
        dbContext.Advertisements.Remove(advertisement);
        await dbContext.SaveChangesAsync();
    }
}
