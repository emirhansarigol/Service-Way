# 1. AŞAMA: Build (Derleme)
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Önce csproj dosyalarını kopyalayıp paketleri (NuGet) indiriyoruz (Cache optimizasyonu için)
COPY ["RepairSystem/RepairSystem.csproj", "RepairSystem/"]
COPY ["Application/Application.csproj", "Application/"]
COPY ["Infrastructure/Infrastructure.csproj", "Infrastructure/"]
COPY ["Domain/Domain.csproj", "Domain/"]
RUN dotnet restore "RepairSystem/RepairSystem.csproj"

# Tüm proje dosyalarını kopyalayıp Release modunda publish alıyoruz
COPY . .
WORKDIR "/src/RepairSystem"
RUN dotnet publish "RepairSystem.csproj" -c Release -o /app/publish /p:UseAppHost=false

# 2. AŞAMA: Runtime (Çalıştırma)
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "RepairSystem.dll"]