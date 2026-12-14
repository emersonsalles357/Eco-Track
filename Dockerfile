# Stage 1: Build e publicação (API + Front-end Blazor WebAssembly mesma origem)
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["global.json", "./"]
COPY ["src/EcoTrack.API/EcoTrack.API.csproj", "src/EcoTrack.API/"]
COPY ["src/EcoTrack.Web/EcoTrack.Web.csproj", "src/EcoTrack.Web/"]
RUN dotnet restore "src/EcoTrack.API/EcoTrack.API.csproj"

COPY ["src/EcoTrack.API/", "src/EcoTrack.API/"]
COPY ["src/EcoTrack.Web/", "src/EcoTrack.Web/"]
WORKDIR /src/src/EcoTrack.API
RUN dotnet publish "EcoTrack.API.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Stage 2: Runtime enxuto não-root sem segredos
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

COPY --from=build /app/publish .
USER $APP_UID

ENTRYPOINT ["dotnet", "EcoTrack.API.dll"]
