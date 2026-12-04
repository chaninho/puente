# syntax=docker/dockerfile:1.7
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/Puente.Api/Puente.Api.csproj src/Puente.Api/
RUN dotnet restore src/Puente.Api/Puente.Api.csproj

COPY . .
RUN dotnet publish src/Puente.Api/Puente.Api.csproj \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app

RUN apt-get update \
    && apt-get install -y --no-install-recommends libgssapi-krb5-2 \
    && rm -rf /var/lib/apt/lists/*

ENV ASPNETCORE_ENVIRONMENT=Production
ENV ASPNETCORE_URLS=http://+:10000
ENV DOTNET_RUNNING_IN_CONTAINER=true

COPY --from=build /app/publish .
EXPOSE 10000

ENTRYPOINT ["dotnet", "Puente.Api.dll"]
