FROM mcr.microsoft.com/dotnet/aspnet:10.0.13 AS runtime

FROM mcr.microsoft.com/dotnet/sdk:10.0.100 AS build
COPY --from=runtime /usr/share/dotnet/shared/ /usr/share/dotnet/shared/
WORKDIR /src
COPY global.json Directory.Build.props MemeGenerator.sln ./
COPY src/ src/
RUN dotnet publish src/MemeGenerator.Server -c Release -o /app -p:RestoreLockedMode=true

FROM runtime
WORKDIR /app
COPY --from=build /app .
COPY THIRD-PARTY-NOTICES.md /app/notices/THIRD-PARTY-NOTICES.md
COPY docs/licenses/ /app/notices/licenses/
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "MemeGenerator.Server.dll"]

