FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props global.json ./
COPY src/BuildingBlocks/Kursora.Core/Kursora.Core.csproj src/BuildingBlocks/Kursora.Core/
COPY src/BuildingBlocks/Kursora.EventBus.Messages/Kursora.EventBus.Messages.csproj src/BuildingBlocks/Kursora.EventBus.Messages/
COPY src/BuildingBlocks/Kursora.Api.Common/Kursora.Api.Common.csproj src/BuildingBlocks/Kursora.Api.Common/
COPY src/Services/Identity/Kursora.Identity.Domain/Kursora.Identity.Domain.csproj src/Services/Identity/Kursora.Identity.Domain/
COPY src/Services/Identity/Kursora.Identity.Application/Kursora.Identity.Application.csproj src/Services/Identity/Kursora.Identity.Application/
COPY src/Services/Identity/Kursora.Identity.Infrastructure/Kursora.Identity.Infrastructure.csproj src/Services/Identity/Kursora.Identity.Infrastructure/
COPY src/Services/Identity/Kursora.Identity.Api/Kursora.Identity.Api.csproj src/Services/Identity/Kursora.Identity.Api/

RUN dotnet restore src/Services/Identity/Kursora.Identity.Api/Kursora.Identity.Api.csproj

COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Identity/ src/Services/Identity/

RUN dotnet publish src/Services/Identity/Kursora.Identity.Api/Kursora.Identity.Api.csproj -c Release -o /app/publish --no-restore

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
ENTRYPOINT ["dotnet", "Kursora.Identity.Api.dll"]
