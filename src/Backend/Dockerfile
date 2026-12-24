# syntax=docker/dockerfile:1
# Build from the repository root: docker build -f src/Backend/Dockerfile .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Restore in its own layer, so code changes reuse the downloaded packages.
COPY global.json ./
COPY src/Backend/Backend.csproj src/Backend/
RUN dotnet restore src/Backend/Backend.csproj

COPY src/Backend/ src/Backend/
RUN dotnet publish src/Backend/Backend.csproj --configuration Release --no-restore --output /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
WORKDIR /app
COPY --from=build /app ./

# Non-root user that comes with the image. Secrets are given at run time, never baked in.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Backend.dll"]
