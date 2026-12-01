# api/Dockerfile: bygges med løsningens rod som context (docker compose build, se docker-compose.yml)
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
# Serverens arkitektur (BuildKit, fx amd64): kun dens native biblioteker kommer med (step 26), fx SQLite og Piper (sherpa-onnx).
ARG TARGETARCH
WORKDIR /src
COPY api/api.csproj api/
RUN dotnet restore api/api.csproj -a $TARGETARCH
COPY . .
RUN dotnet publish api/api.csproj -c Release -a $TARGETARCH -o /app/publish --no-restore -p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p /app/app_dbs /app/app_files && chown -R $APP_UID /app/app_dbs /app/app_files
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=5000
ENV TZ=Europe/Copenhagen
EXPOSE 5000
ENTRYPOINT ["dotnet", "api.dll"]
