FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY global.json ./
COPY backend/Directory.Build.props backend/
COPY backend/src/JardimBotanico.Domain/JardimBotanico.Domain.csproj backend/src/JardimBotanico.Domain/
COPY backend/src/JardimBotanico.Application/JardimBotanico.Application.csproj backend/src/JardimBotanico.Application/
COPY backend/src/JardimBotanico.Infrastructure/JardimBotanico.Infrastructure.csproj backend/src/JardimBotanico.Infrastructure/
COPY backend/src/JardimBotanico.Api/JardimBotanico.Api.csproj backend/src/JardimBotanico.Api/

RUN dotnet restore backend/src/JardimBotanico.Api/JardimBotanico.Api.csproj

COPY backend backend
WORKDIR /src/backend/src/JardimBotanico.Api
RUN dotnet publish JardimBotanico.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
RUN apt-get update \
  && apt-get install -y --no-install-recommends curl \
  && rm -rf /var/lib/apt/lists/*
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "JardimBotanico.Api.dll"]
