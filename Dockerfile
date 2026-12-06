# syntax=docker/dockerfile:1

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY global.json Directory.Build.props ./
COPY FairHire.API/FairHire.API.csproj FairHire.API/
COPY FairHire.Application/FairHire.Application.csproj FairHire.Application/
COPY FairHire.Domain/FairHire.Domain.csproj FairHire.Domain/
COPY FairHire.Infrastructure/FairHire.Infrastructure.csproj FairHire.Infrastructure/

RUN dotnet restore FairHire.API/FairHire.API.csproj

COPY . .

RUN dotnet publish FairHire.API/FairHire.API.csproj \
    -c Release \
    -o /app/publish \
    --no-restore \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Development

EXPOSE 8080

COPY --from=build /app/publish .

USER app

ENTRYPOINT ["dotnet", "FairHire.API.dll"]
