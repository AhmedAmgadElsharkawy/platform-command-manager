# Docker multi-stage builds
# -----The 1st Stage-----
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build-env
WORKDIR /app

COPY *csproj ./
RUN dotnet restore

COPY . ./
# prepare deployment directory
RUN dotnet publish -c release -o out

# -----The 2nd stage-----
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build-env /app/out .
ENV ASPNETCORE_HTTP_PORTS=5035
ENTRYPOINT [ "dotnet", "PlatformService.dll" ]