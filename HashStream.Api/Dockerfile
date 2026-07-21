FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props BannedSymbols.txt .editorconfig ./
COPY HashStream.Contracts/HashStream.Contracts.csproj HashStream.Contracts/
COPY HashStream.Messaging/HashStream.Messaging.csproj HashStream.Messaging/
COPY HashStream.Persistence/HashStream.Persistence.csproj HashStream.Persistence/
COPY HashStream.Api/HashStream.Api.csproj HashStream.Api/
RUN dotnet restore HashStream.Api/HashStream.Api.csproj

COPY HashStream.Contracts/ HashStream.Contracts/
COPY HashStream.Messaging/ HashStream.Messaging/
COPY HashStream.Persistence/ HashStream.Persistence/
COPY HashStream.Api/ HashStream.Api/
RUN dotnet publish HashStream.Api/HashStream.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
USER $APP_UID
ENTRYPOINT ["dotnet", "HashStream.Api.dll"]
