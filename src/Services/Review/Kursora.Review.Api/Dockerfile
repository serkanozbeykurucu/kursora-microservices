FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props global.json ./
COPY src/BuildingBlocks/Kursora.Core/Kursora.Core.csproj src/BuildingBlocks/Kursora.Core/
COPY src/BuildingBlocks/Kursora.EventBus.Messages/Kursora.EventBus.Messages.csproj src/BuildingBlocks/Kursora.EventBus.Messages/
COPY src/BuildingBlocks/Kursora.Api.Common/Kursora.Api.Common.csproj src/BuildingBlocks/Kursora.Api.Common/
COPY src/Services/Review/Kursora.Review.Domain/Kursora.Review.Domain.csproj src/Services/Review/Kursora.Review.Domain/
COPY src/Services/Review/Kursora.Review.Application/Kursora.Review.Application.csproj src/Services/Review/Kursora.Review.Application/
COPY src/Services/Review/Kursora.Review.Infrastructure/Kursora.Review.Infrastructure.csproj src/Services/Review/Kursora.Review.Infrastructure/
COPY src/Services/Review/Kursora.Review.Api/Kursora.Review.Api.csproj src/Services/Review/Kursora.Review.Api/

RUN dotnet restore src/Services/Review/Kursora.Review.Api/Kursora.Review.Api.csproj

COPY src/BuildingBlocks/ src/BuildingBlocks/
COPY src/Services/Review/ src/Services/Review/

RUN dotnet publish src/Services/Review/Kursora.Review.Api/Kursora.Review.Api.csproj -c Release -o /app/publish --no-restore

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
ENTRYPOINT ["dotnet", "Kursora.Review.Api.dll"]
