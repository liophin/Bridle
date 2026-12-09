# syntax=docker/dockerfile:1
# The API image. Build from the repository root: docker build -f deploy/api.Dockerfile .

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first, from the project files only, so the layer is reused until a dependency changes.
COPY global.json ./
COPY apps/api/Directory.Build.props apps/api/Directory.Packages.props apps/api/
COPY apps/api/src/Bridle.Domain/Bridle.Domain.csproj apps/api/src/Bridle.Domain/
COPY apps/api/src/Bridle.Application/Bridle.Application.csproj apps/api/src/Bridle.Application/
COPY apps/api/src/Bridle.Infrastructure/Bridle.Infrastructure.csproj apps/api/src/Bridle.Infrastructure/
COPY apps/api/src/Bridle.Api/Bridle.Api.csproj apps/api/src/Bridle.Api/
RUN dotnet restore apps/api/src/Bridle.Api/Bridle.Api.csproj

COPY .editorconfig ./
COPY apps/api/src apps/api/src
RUN dotnet publish apps/api/src/Bridle.Api/Bridle.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS runtime
WORKDIR /app

# The commit this image was built from, reported by GET /version.
ARG GIT_SHA=unknown
ENV GIT_SHA=$GIT_SHA \
    ASPNETCORE_HTTP_PORTS=8080 \
    DOTNET_SYSTEM_GLOBALIZATION_INVARIANT=true

COPY --from=build /app .

# The non-root user the .NET images ship with.
USER $APP_UID
EXPOSE 8080

# `migrate` as the command applies migrations and exits (see Program.cs); no argument serves the API.
ENTRYPOINT ["dotnet", "Bridle.Api.dll"]
