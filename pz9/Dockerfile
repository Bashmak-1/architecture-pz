# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src
# Спочатку лише проєктні файли, щоб шар restore кешувався
COPY Directory.Build.props ./
COPY src/ArchPZ.Domain/*.csproj src/ArchPZ.Domain/
COPY src/ArchPZ.Application/*.csproj src/ArchPZ.Application/
COPY src/ArchPZ.Infrastructure/*.csproj src/ArchPZ.Infrastructure/
COPY src/ArchPZ.WebApi/*.csproj src/ArchPZ.WebApi/
RUN dotnet restore src/ArchPZ.WebApi/ArchPZ.WebApi.csproj
COPY src/ src/
RUN dotnet publish src/ArchPZ.WebApi/ArchPZ.WebApi.csproj -c Release --no-restore -o /out /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
# Каталог даних належить непривілейованому користувачу app (uid 1654, є в образі)
RUN mkdir /data && chown app:app /data
COPY --from=build /out .
USER app
ENV ASPNETCORE_URLS=http://+:8080 \
    Database__Path=/data/archpz.db
EXPOSE 8080
ENTRYPOINT ["dotnet", "ArchPZ.WebApi.dll"]
