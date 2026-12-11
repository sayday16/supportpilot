FROM --platform=$BUILDPLATFORM node:22-alpine AS admin
WORKDIR /admin
COPY admin/package.json admin/package-lock.json ./
RUN npm ci
COPY admin/ ./
RUN npm run build

FROM --platform=$BUILDPLATFORM node:22-alpine AS widget
WORKDIR /widget
COPY widget/package.json widget/package-lock.json ./
RUN npm ci
COPY widget/ ./
RUN npm run build

FROM --platform=$BUILDPLATFORM mcr.microsoft.com/dotnet/sdk:10.0 AS api
ARG TARGETARCH
WORKDIR /src
COPY global.json Directory.Build.props .editorconfig ./
COPY src/SupportPilot.Domain/SupportPilot.Domain.csproj src/SupportPilot.Domain/
COPY src/SupportPilot.Infrastructure/SupportPilot.Infrastructure.csproj src/SupportPilot.Infrastructure/
COPY src/SupportPilot.Api/SupportPilot.Api.csproj src/SupportPilot.Api/
RUN dotnet restore src/SupportPilot.Api/SupportPilot.Api.csproj -a $TARGETARCH
COPY src/ src/
RUN dotnet publish src/SupportPilot.Api/SupportPilot.Api.csproj -c Release -a $TARGETARCH --no-restore -o /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0-noble-chiseled-extra
WORKDIR /app
COPY --from=api /app ./
COPY --from=admin /admin/dist/admin/browser ./wwwroot/
COPY --from=widget /widget/dist/widget.js ./wwwroot/widget.js
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "SupportPilot.Api.dll"]
