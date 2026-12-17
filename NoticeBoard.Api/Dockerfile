FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["NoticeBoard.Api/NoticeBoard.Api.csproj", "NoticeBoard.Api/"]
COPY ["NoticeBoard.Application/NoticeBoard.Application.csproj", "NoticeBoard.Application/"]
COPY ["NoticeBoard.Domain/NoticeBoard.Domain.csproj", "NoticeBoard.Domain/"]
COPY ["NoticeBoard.Infrastructure/NoticeBoard.Infrastructure.csproj", "NoticeBoard.Infrastructure/"]
COPY ["NoticeBoard.SharedCore/NoticeBoard.SharedCore.csproj", "NoticeBoard.SharedCore/"]

RUN dotnet restore NoticeBoard.Api/NoticeBoard.Api.csproj

COPY NoticeBoard.Api/ NoticeBoard.Api/
COPY NoticeBoard.Application/ NoticeBoard.Application/
COPY NoticeBoard.Domain/ NoticeBoard.Domain/
COPY NoticeBoard.Infrastructure/ NoticeBoard.Infrastructure/
COPY NoticeBoard.SharedCore/ NoticeBoard.SharedCore/

RUN dotnet publish NoticeBoard.Api/NoticeBoard.Api.csproj \
    --configuration Release \
    --no-restore \
    --output /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_HTTP_PORTS=8080

EXPOSE 8080

COPY --from=build /app/publish .

USER $APP_UID

ENTRYPOINT ["dotnet", "NoticeBoard.Api.dll"]
