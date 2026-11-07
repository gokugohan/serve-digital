# Build context: repository root
#   docker build -f src/ServeDigital.Api/Dockerfile -t hchebre/serve-digital-api .
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/ServeDigital.Domain/*.csproj src/ServeDigital.Domain/
COPY src/ServeDigital.Application/*.csproj src/ServeDigital.Application/
COPY src/ServeDigital.Infrastructure/*.csproj src/ServeDigital.Infrastructure/
COPY src/ServeDigital.Api/*.csproj src/ServeDigital.Api/
RUN dotnet restore src/ServeDigital.Api/ServeDigital.Api.csproj
COPY src/ src/
RUN dotnet publish src/ServeDigital.Api/ServeDigital.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
# QuestPDF (SkiaSharp) needs fontconfig/freetype on Linux
RUN apt-get update \
 && apt-get install -y --no-install-recommends libfontconfig1 libfreetype6 fonts-dejavu-core libgssapi-krb5-2 \
 && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
RUN mkdir -p /app/App_Data/Documents /app/App_Data/Import && chown -R $APP_UID /app/App_Data
USER $APP_UID
ENV ASPNETCORE_URLS=http://+:8080 \
    ASPNETCORE_ENVIRONMENT=Production \
    ASPNETCORE_FORWARDEDHEADERS_ENABLED=true \
    Database__AutoMigrate=true
EXPOSE 8080
VOLUME /app/App_Data/Documents
# Legacy register lists (personal data) are mounted here, never baked into the image:
ENV LegacyImport__DataPath=/app/App_Data/Import
VOLUME /app/App_Data/Import
ENTRYPOINT ["dotnet", "ServeDigital.Api.dll"]
