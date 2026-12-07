# --- 1. aşama: derleme (SDK imajı, büyük) ---
FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Önce sadece proje dosyalarını kopyala: paketler değişmedikçe restore katmanı önbellekten gelir.
COPY src/SmartFeeder.Domain/SmartFeeder.Domain.csproj src/SmartFeeder.Domain/
COPY src/SmartFeeder.Infrastructure/SmartFeeder.Infrastructure.csproj src/SmartFeeder.Infrastructure/
COPY src/SmartFeeder.Api/SmartFeeder.Api.csproj src/SmartFeeder.Api/
RUN dotnet restore src/SmartFeeder.Api/SmartFeeder.Api.csproj

COPY src/ src/
RUN dotnet publish src/SmartFeeder.Api/SmartFeeder.Api.csproj -c Release -o /app --no-restore

# --- 2. aşama: çalıştırma (sadece runtime, küçük ve güvenli) ---
FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
USER $APP_UID
ENTRYPOINT ["dotnet", "SmartFeeder.Api.dll"]
