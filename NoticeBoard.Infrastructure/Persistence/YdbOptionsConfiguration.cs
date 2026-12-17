using EntityFrameworkCore.Ydb.Extensions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Ydb.Sdk.Ado;
using Ydb.Sdk.Yc;

namespace NoticeBoard.Infrastructure.Persistence;

public static class YdbOptionsConfiguration
{
    public static void Configure(DbContextOptionsBuilder options, string connectionString, bool disableRetries = false)
    {
        var connection = new YdbConnectionStringBuilder(connectionString);
        var keyFilePath = connection.ServiceAccountKeyFilePath;
        var useMetadata = connection.EnableMetadataCredentials;

        if (!string.IsNullOrWhiteSpace(keyFilePath) && useMetadata)
            throw new ArgumentException("Укажите один способ авторизации YDB: файл ключа или сервис метаданных.");

        connection.Remove(nameof(YdbConnectionStringBuilder.ServiceAccountKeyFilePath));
        connection.Remove(nameof(YdbConnectionStringBuilder.EnableMetadataCredentials));

        options.UseYdb(connection.ConnectionString, ydb =>
        {
            if (!string.IsNullOrWhiteSpace(keyFilePath))
                ydb.UseCredentialsProvider(new ServiceAccountProvider(keyFilePath, NullLoggerFactory.Instance));
            else if (useMetadata)
                ydb.UseCredentialsProvider(new MetadataProvider(NullLoggerFactory.Instance));

            if (disableRetries)
                ydb.DisableRetryOnFailure();
        });
    }
}
