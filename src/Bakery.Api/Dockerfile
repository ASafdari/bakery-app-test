# Build context: repository root.
FROM mcr.microsoft.com/dotnet/sdk:10.0.404-noble@sha256:8c6edfb26c85153f236d26efebd9ad349aec403583f343f201ee67838b23658d AS build
WORKDIR /repo
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src/ src/
RUN dotnet publish src/Bakery.Api/Bakery.Api.csproj -c Release -o /app -p:RestoreLockedMode=true

# -extra adds tzdata and ICU: slot times and cutoffs use the bakery's IANA time zone (AC-026).
FROM mcr.microsoft.com/dotnet/aspnet:10.0.15-noble-chiseled-extra@sha256:34effe1dcde0312696c4d45bcb8782f8b3f8dbc7b05510e4c80b3d7ba23252b6
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "Bakery.Api.dll"]
