FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY Directory.Build.props ./
COPY src/ ./src/
RUN dotnet publish src/Adf.Api/Adf.Api.csproj -c Release -o /out
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /out .
ENV ADF_LISTEN=http://0.0.0.0:8080 ADF_JOURNAL=/data/cases.jsonl
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet","Adf.Api.dll"]
