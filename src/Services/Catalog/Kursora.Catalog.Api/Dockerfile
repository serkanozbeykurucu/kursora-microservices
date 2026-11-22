FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props global.json ./
COPY src/BuildingBlocks/Kursora.Core/Kursora.Core.csproj src/BuildingBlocks/Kursora.Core/
COPY src/BuildingBlocks/Kursora.EventBus.Messages/Kursora.EventBus.Messages.csproj src/BuildingBlocks/Kursora.EventBus.Messages/
COPY src/BuildingBlocks/Kursora.Api.Common/Kursora.Api.Common.csproj src/BuildingBlocks/Kursora.Api.Common/
COPY src/Services/Catalog/Kursora.Catalog.Domain/Kursora.Catalog.Domain.csproj src/Services/Catalog/Kursora.Catalog.Domain/
COPY src/Services/Catalog/Kursora.Catalog.Application/Kursora.Catalog.Application.csproj src/Services/Catalog/Kursora.Catalog.Application/
COPY src/Services/Catalog/Kursora.Catalog.Infrastructure/Kursora.Catalog.Infrastructure.csproj src/Services/Catalog/Kursora.Catalog.Infrastructure/
COPY src/Services/Catalog/Kursora.Catalog.Api/Kursora.Catalog.Api.csproj src/Services/Catalog/Kursora.Catalog.Api/

RUN dotnet restore src/Services/Catalog/Kursora.Catalog.Api/Kursora.Catalog.Api.csproj

COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Catalog/ src/Services/Catalog/

RUN dotnet publish src/Services/Catalog/Kursora.Catalog.Api/Kursora.Catalog.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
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
ENTRYPOINT ["dotnet", "Kursora.Catalog.Api.dll"]
