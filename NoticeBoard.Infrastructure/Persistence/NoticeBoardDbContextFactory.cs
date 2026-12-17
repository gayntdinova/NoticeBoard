using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace NoticeBoard.Infrastructure.Persistence;

public class NoticeBoardDbContextFactory : IDesignTimeDbContextFactory<NoticeBoardDbContext>
{
    public NoticeBoardDbContext CreateDbContext(string[] args)
    {
        var connectionString = Environment.GetEnvironmentVariable("ConnectionStrings__Ydb")
            ?? "Host=localhost;Port=2136;Database=/local";

        var options = new DbContextOptionsBuilder<NoticeBoardDbContext>();
        YdbOptionsConfiguration.Configure(options, connectionString, disableRetries: true);

        return new NoticeBoardDbContext(options.Options);
    }
}
