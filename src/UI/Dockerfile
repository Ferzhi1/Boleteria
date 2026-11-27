FROM mcr.microsoft.com/dotnet/sdk:11.0 AS build
WORKDIR /src

# Copiar primero los csproj para aprovechar la caché de capas en restore
COPY ["src/UI/UI/UI.csproj", "src/UI/UI/"]
COPY ["src/UI/UI.Client/UI.Client.csproj", "src/UI/UI.Client/"]

RUN dotnet restore "src/UI/UI/UI.csproj"

# Copiar código fuente de UI y publicar (incluye assets WASM de UI.Client)
COPY ["src/UI/", "src/UI/"]

RUN dotnet publish "src/UI/UI/UI.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .

USER ${APP_UID:-1654}

ENTRYPOINT ["dotnet", "UI.dll"]
