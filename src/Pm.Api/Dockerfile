FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY Sneget.Pms.sln ./
COPY Pm.Domain/Pm.Domain.csproj Pm.Domain/
COPY Pm.Application/Pm.Application.csproj Pm.Application/
COPY Pm.Infrastructure/Pm.Infrastructure.csproj Pm.Infrastructure/
COPY Pm.Api/Pm.Api.csproj Pm.Api/

RUN dotnet restore Pm.Api/Pm.Api.csproj

COPY . .
RUN dotnet publish Pm.Api/Pm.Api.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app
RUN mkdir -p /data/artifacts /data/artifacts-archive
RUN apt-get update \
    && apt-get install -y --no-install-recommends \
        libldap-2.5-0 \
        libsasl2-2 \
    && rm -rf /var/lib/apt/lists/*
ENV ASPNETCORE_URLS=http://+:8080
ENV ArtifactStorage__RootPath=/data/artifacts
ENV ArtifactStorage__ArchivePath=/data/artifacts-archive
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Pm.Api.dll"]
