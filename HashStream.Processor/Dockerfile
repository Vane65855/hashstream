FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Directory.Build.props Directory.Packages.props BannedSymbols.txt .editorconfig ./
COPY HashStream.Contracts/HashStream.Contracts.csproj HashStream.Contracts/
COPY HashStream.Messaging/HashStream.Messaging.csproj HashStream.Messaging/
COPY HashStream.Persistence/HashStream.Persistence.csproj HashStream.Persistence/
COPY HashStream.Processor/HashStream.Processor.csproj HashStream.Processor/
RUN dotnet restore HashStream.Processor/HashStream.Processor.csproj

COPY HashStream.Contracts/ HashStream.Contracts/
COPY HashStream.Messaging/ HashStream.Messaging/
COPY HashStream.Persistence/ HashStream.Persistence/
COPY HashStream.Processor/ HashStream.Processor/
RUN dotnet publish HashStream.Processor/HashStream.Processor.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
RUN apt-get update \
    && apt-get install -y --no-install-recommends curl \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
USER $APP_UID
ENTRYPOINT ["dotnet", "HashStream.Processor.dll"]
