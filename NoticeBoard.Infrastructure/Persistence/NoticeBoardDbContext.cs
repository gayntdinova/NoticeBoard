using Microsoft.EntityFrameworkCore;
using NoticeBoard.Domain.Entities;

namespace NoticeBoard.Infrastructure.Persistence;

public class NoticeBoardDbContext(DbContextOptions<NoticeBoardDbContext> options) : DbContext(options)
{
    public DbSet<Advertisement> Advertisements => Set<Advertisement>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(NoticeBoardDbContext).Assembly);
    }
}
