FROM mcr.microsoft.com/dotnet/sdk:10.0-alpine AS build
WORKDIR /src
COPY stats.csproj .
RUN dotnet restore
COPY . .
RUN dotnet publish --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0-alpine
RUN install -d -o $APP_UID -g $APP_UID -m 700 /data
COPY --from=build /app /app
# Time zone names, so that TZ works.
COPY --from=build /usr/share/zoneinfo /usr/share/zoneinfo
WORKDIR /app
USER $APP_UID
VOLUME /data
EXPOSE 8080

HEALTHCHECK --interval=30s --timeout=3s --start-period=10s \
  CMD wget -q -O /dev/null http://127.0.0.1:8080/healthz || exit 1

ENTRYPOINT ["dotnet", "stats.dll"]
