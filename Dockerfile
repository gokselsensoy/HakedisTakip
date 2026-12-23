# Web arayüzü ve API tek imajda: aynı origin, CORS ve ayrı web sunucusu gerekmez.
FROM node:24-alpine AS web
WORKDIR /web
COPY web/package.json web/package-lock.json ./
RUN npm ci
COPY web/ ./
RUN npm run build

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY Directory.Build.props ./
COPY src/ src/
# Demo modelleri ve örnek ihale WebApi'nin içine gömülür.
COPY datasets/ datasets/
RUN dotnet publish src/Host/WebApi/WebApi.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app ./
COPY --from=web /web/dist ./wwwroot
# Oturum anahtarları burada durur; volume bağlanmazsa her dağıtımda herkesin oturumu kapanır.
# /files: yüklenen ekler ve IFC modelleri; o da kalıcı volume ister.
RUN mkdir /keys /files && chown $APP_UID /keys /files
ENV DataProtection__KeysPath=/keys FileStorage__Path=/files
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "WebApi.dll"]
