# syntax=docker/dockerfile:1
# Build from the repository root: docker build -f src/Frontend/Dockerfile .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source

# Restore in its own layer, so code changes reuse the downloaded packages.
COPY global.json ./
COPY src/Frontend/Frontend.csproj src/Frontend/
RUN dotnet restore src/Frontend/Frontend.csproj

COPY src/Frontend/ src/Frontend/
RUN dotnet publish src/Frontend/Frontend.csproj --configuration Release --no-restore --output /app /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine AS runtime
WORKDIR /app
COPY --from=build /app ./

# Non-root user that comes with the image. Secrets are given at run time, never baked in.
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Frontend.dll"]
