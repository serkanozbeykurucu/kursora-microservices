FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props global.json ./
COPY src/BuildingBlocks/Kursora.Core/Kursora.Core.csproj src/BuildingBlocks/Kursora.Core/
COPY src/BuildingBlocks/Kursora.EventBus.Messages/Kursora.EventBus.Messages.csproj src/BuildingBlocks/Kursora.EventBus.Messages/
COPY src/BuildingBlocks/Kursora.Api.Common/Kursora.Api.Common.csproj src/BuildingBlocks/Kursora.Api.Common/
COPY src/Services/Notification/Kursora.Notification.Domain/Kursora.Notification.Domain.csproj src/Services/Notification/Kursora.Notification.Domain/
COPY src/Services/Notification/Kursora.Notification.Application/Kursora.Notification.Application.csproj src/Services/Notification/Kursora.Notification.Application/
COPY src/Services/Notification/Kursora.Notification.Infrastructure/Kursora.Notification.Infrastructure.csproj src/Services/Notification/Kursora.Notification.Infrastructure/
COPY src/Services/Notification/Kursora.Notification.Api/Kursora.Notification.Api.csproj src/Services/Notification/Kursora.Notification.Api/

RUN dotnet restore src/Services/Notification/Kursora.Notification.Api/Kursora.Notification.Api.csproj

COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Notification/ src/Services/Notification/

RUN dotnet publish src/Services/Notification/Kursora.Notification.Api/Kursora.Notification.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
USER root
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
COPY --from=build /app/publish .
USER $APP_UID
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
HEALTHCHECK --interval=30s --timeout=3s --start-period=40s --retries=5 \
  CMD curl -f http://localhost:8080/health/live || exit 1
ENTRYPOINT ["dotnet", "Kursora.Notification.Api.dll"]
