FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY src/SaudeFacil/src/SaudeFacil.Domain/SaudeFacil.Domain.csproj SaudeFacil.Domain/
COPY src/SaudeFacil/src/SaudeFacil.Application/SaudeFacil.Application.csproj SaudeFacil.Application/
COPY src/SaudeFacil/src/SaudeFacil.Infrastructure/SaudeFacil.Infrastructure.csproj SaudeFacil.Infrastructure/
COPY src/SaudeFacil/src/SaudeFacil.WebUI/SaudeFacil.WebUI.csproj SaudeFacil.WebUI/
RUN dotnet restore SaudeFacil.WebUI/SaudeFacil.WebUI.csproj

COPY src/SaudeFacil/src/ ./
RUN dotnet publish SaudeFacil.WebUI/SaudeFacil.WebUI.csproj -c Release --no-restore -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys \
    && chown "$APP_UID" /home/app/.aspnet/DataProtection-Keys
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "SaudeFacil.WebUI.dll"]
