# Stage 1 — Build & Publish (.NET 10 LTS SDK)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY SentinelaRj.sln ./
COPY src/SentinelaRj.Domain/SentinelaRj.Domain.csproj src/SentinelaRj.Domain/
COPY src/SentinelaRj.Application/SentinelaRj.Application.csproj src/SentinelaRj.Application/
COPY src/SentinelaRj.Infrastructure/SentinelaRj.Infrastructure.csproj src/SentinelaRj.Infrastructure/
COPY src/SentinelaRj.Api/SentinelaRj.Api.csproj src/SentinelaRj.Api/

RUN dotnet restore src/SentinelaRj.Api/SentinelaRj.Api.csproj

COPY src/ src/
RUN dotnet publish src/SentinelaRj.Api/SentinelaRj.Api.csproj \
    -c Release \
    -o /app/publish \
    --no-restore

# Stage 2 — Runtime (.NET 10 LTS ASP.NET Core)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production
ENV SENTINELA_DB_PATH=/app/data/sentinela.db
ENV SENTINELA_CSV_PATH=/app/data/BaseMunicipioMensal.csv

COPY --from=build /app/publish ./
COPY data/BaseMunicipioMensal.csv ./data/BaseMunicipioMensal.csv

EXPOSE 8080

ENTRYPOINT ["dotnet", "SentinelaRj.Api.dll"]
