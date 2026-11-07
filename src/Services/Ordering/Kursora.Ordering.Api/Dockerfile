FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props global.json ./
COPY src/BuildingBlocks/Kursora.Core/Kursora.Core.csproj src/BuildingBlocks/Kursora.Core/
COPY src/BuildingBlocks/Kursora.EventBus.Messages/Kursora.EventBus.Messages.csproj src/BuildingBlocks/Kursora.EventBus.Messages/
COPY src/BuildingBlocks/Kursora.Api.Common/Kursora.Api.Common.csproj src/BuildingBlocks/Kursora.Api.Common/
COPY src/Services/Ordering/Kursora.Ordering.Domain/Kursora.Ordering.Domain.csproj src/Services/Ordering/Kursora.Ordering.Domain/
COPY src/Services/Ordering/Kursora.Ordering.Application/Kursora.Ordering.Application.csproj src/Services/Ordering/Kursora.Ordering.Application/
COPY src/Services/Ordering/Kursora.Ordering.Infrastructure/Kursora.Ordering.Infrastructure.csproj src/Services/Ordering/Kursora.Ordering.Infrastructure/
COPY src/Services/Ordering/Kursora.Ordering.Api/Kursora.Ordering.Api.csproj src/Services/Ordering/Kursora.Ordering.Api/

RUN dotnet restore src/Services/Ordering/Kursora.Ordering.Api/Kursora.Ordering.Api.csproj

COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Ordering/ src/Services/Ordering/

RUN dotnet publish src/Services/Ordering/Kursora.Ordering.Api/Kursora.Ordering.Api.csproj -c Release -o /app/publish --no-restore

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
ENTRYPOINT ["dotnet", "Kursora.Ordering.Api.dll"]
