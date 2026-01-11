# Etapa 1: Build
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copiar archivos csproj
COPY Inventario.csproj ./
RUN dotnet restore

# Copiar el resto del proyecto
COPY . .

# Compilar
RUN dotnet build -c Release -o /app/build

# Etapa 2: Publish
FROM build AS publish
RUN dotnet publish -c Release -o /app/publish /p:UseAppHost=false

# Etapa 3: Runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

COPY --from=publish /app/publish .

EXPOSE 80
ENTRYPOINT ["dotnet", "Inventario.dll"]
