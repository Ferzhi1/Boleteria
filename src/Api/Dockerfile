FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Copiar primero los csproj para aprovechar la caché de capas en restore
COPY ["src/core/Domain/Domain.csproj", "src/core/Domain/"]
COPY ["src/core/Application/Application.csproj", "src/core/Application/"]
COPY ["src/infrastructure/Infrastructure.csproj", "src/infrastructure/"]
COPY ["src/Api/Api.csproj", "src/Api/"]

RUN dotnet restore "src/Api/Api.csproj"

# Copiar código fuente necesario y publicar
COPY ["src/core/", "src/core/"]
COPY ["src/infrastructure/", "src/infrastructure/"]
COPY ["src/Api/", "src/Api/"]

RUN dotnet publish "src/Api/Api.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# Directorio para datos locales temporales mientras se migra a base de datos en Azure
RUN mkdir -p /app/data && chown -R ${APP_UID:-1654}:${APP_UID:-1654} /app/data

COPY --from=build /app/publish .

USER ${APP_UID:-1654}

ENTRYPOINT ["dotnet", "Api.dll"]
