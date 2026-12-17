# FinishLine.Web - ASP.NET Core MVC front end (gets all of its data from FinishLine.API)
#
# Build from the repository root:
#   docker build -f FinishLine.Web/Dockerfile -t finishline-web .
# Or start it with the API address already set:
#   docker compose up --build

# ---------- Build stage: full .NET SDK ----------
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, using only the project file, so this layer is cached until the packages change
COPY FinishLine.Web/FinishLine.Web.csproj FinishLine.Web/
RUN dotnet restore FinishLine.Web/FinishLine.Web.csproj

# Then copy the source and publish a Release build (framework-dependent, no native launcher)
COPY FinishLine.Web/ FinishLine.Web/
RUN dotnet publish FinishLine.Web/FinishLine.Web.csproj \
        --configuration Release \
        --no-restore \
        --output /app/publish \
        /p:UseAppHost=false

# ---------- Runtime stage: small ASP.NET Core runtime image, no SDK ----------
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

# The container serves plain HTTP on port 8080 (no HTTPS certificate inside the container)
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

COPY --from=build /app/publish .

# Run as the built-in non-root "app" user ($APP_UID is set by the .NET base image)
USER $APP_UID

ENTRYPOINT ["dotnet", "FinishLine.Web.dll"]
