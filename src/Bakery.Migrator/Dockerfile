# Build context: repository root.
FROM mcr.microsoft.com/dotnet/sdk:10.0.404-noble@sha256:8c6edfb26c85153f236d26efebd9ad349aec403583f343f201ee67838b23658d AS build
WORKDIR /repo
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/ src/
RUN dotnet publish src/Bakery.Migrator/Bakery.Migrator.csproj -c Release -o /app -p:RestoreLockedMode=true

FROM mcr.microsoft.com/dotnet/runtime:10.0.15-noble-chiseled@sha256:d7841dcba3234bd757f835cdaf03de1cae42b301e7f19677cd87a7bbc2064b27
WORKDIR /app
COPY --from=build /app .
COPY web/migrations/ /migrations/web/
ENTRYPOINT ["dotnet", "Bakery.Migrator.dll"]
