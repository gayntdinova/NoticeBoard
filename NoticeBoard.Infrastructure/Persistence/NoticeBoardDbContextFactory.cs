using EntityFrameworkCore.Ydb.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace NoticeBoard.Infrastructure.Persistence;

public class NoticeBoardDbContextFactory : IDesignTimeDbContextFactory<NoticeBoardDbContext>
{
    public NoticeBoardDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Ydb")
            ?? "Host=localhost;Port=2136;Database=/local";

        var options = new DbContextOptionsBuilder<NoticeBoardDbContext>()
            .UseYdb(connectionString, ydb => ydb.DisableRetryOnFailure())
            .Options;

        return new NoticeBoardDbContext(options);
    }
}
