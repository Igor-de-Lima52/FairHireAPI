# ---------- build ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Restaura só com os .csproj primeiro, para aproveitar o cache de camadas
COPY Directory.Build.props ./
COPY FairHire.Domain/FairHire.Domain.csproj FairHire.Domain/
COPY FairHire.Application/FairHire.Application.csproj FairHire.Application/
COPY FairHire.Infrastructure/FairHire.Infrastructure.csproj FairHire.Infrastructure/
COPY FairHire.API/FairHire.API.csproj FairHire.API/
RUN dotnet restore FairHire.API/FairHire.API.csproj

COPY FairHire.Domain/ FairHire.Domain/
COPY FairHire.Application/ FairHire.Application/
COPY FairHire.Infrastructure/ FairHire.Infrastructure/
COPY FairHire.API/ FairHire.API/
RUN dotnet publish FairHire.API/FairHire.API.csproj -c Release --no-restore -o /app/publish /p:UseAppHost=false

# ---------- runtime ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build /app/publish .

# Usuário sem privilégios de root (já existe na imagem oficial do .NET 8)
USER app
EXPOSE 8080

ENTRYPOINT ["dotnet", "FairHire.API.dll"]
