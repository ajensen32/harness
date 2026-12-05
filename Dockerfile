FROM mcr.microsoft.com/dotnet/sdk:10.0 AS backend
WORKDIR /build
COPY Directory.Build.props global.json ./
COPY src/ src/
RUN dotnet restore src/Harness.Web --locked-mode
RUN dotnet publish src/Harness.Web -c Release --no-restore -o /out

FROM node:24-alpine AS frontend
WORKDIR /client
COPY client/package*.json ./
RUN npm ci
COPY client/ .
RUN npm run build

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=backend /out/ ./
COPY --from=frontend /client/dist/ wwwroot/
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Harness.Web.dll"]
