# ==============================================================================
# WMS KHO VẬT TƯ (HTMV1 & HTMV2) — Multi-Stage Production / Cloud Sandbox Dockerfile
# Compatible 100% with Render.com, Railway.app, Fly.io, and self-hosted Docker VPS
# Stack locked: React 18 + Vite (Frontend) + .NET 8 ASP.NET Core (Backend) + PostgreSQL 16
# ==============================================================================

# ---------- Stage 1: Build Frontend (React 18 + TypeScript + Vite + Tailwind) ----------
FROM node:20-alpine AS frontend-build
WORKDIR /src/frontend

COPY 01_SOURCE_CODE/frontend/package*.json ./
RUN npm ci

COPY 01_SOURCE_CODE/frontend/ ./
RUN npm run build

# ---------- Stage 2: Build & Publish Backend (.NET 8 Release) ----------
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS backend-build
WORKDIR /src/backend

COPY 01_SOURCE_CODE/backend/WmsDemo.Core/WmsDemo.Core.csproj WmsDemo.Core/
COPY 01_SOURCE_CODE/backend/WmsDemo.Infrastructure/WmsDemo.Infrastructure.csproj WmsDemo.Infrastructure/
COPY 01_SOURCE_CODE/backend/WmsDemo.Api/WmsDemo.Api.csproj WmsDemo.Api/
RUN dotnet restore WmsDemo.Api/WmsDemo.Api.csproj

COPY 01_SOURCE_CODE/backend/WmsDemo.Core/ WmsDemo.Core/
COPY 01_SOURCE_CODE/backend/WmsDemo.Infrastructure/ WmsDemo.Infrastructure/
COPY 01_SOURCE_CODE/backend/WmsDemo.Api/ WmsDemo.Api/
RUN dotnet publish WmsDemo.Api/WmsDemo.Api.csproj -c Release -o /app/publish --no-restore

# ---------- Stage 3: Minimal Runtime Image (.NET 8 ASP.NET Core) ----------
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_ENVIRONMENT=Production
ENV TZ=Asia/Ho_Chi_Minh
ENV PORT=5000

# Copy published .NET 8 API
COPY --from=backend-build /app/publish ./

# Copy fresh built React/Vite SPA into wwwroot (same-origin serving)
RUN rm -rf /app/wwwroot
COPY --from=frontend-build /src/frontend/dist ./wwwroot

# Copy SQL schema & initial demo seed for opt-in Cloud DB auto-initialization (WMS_AUTO_INIT_DB=true)
COPY 02_DATABASE/migrations/001_init_07db_core.sql ./db/001_init_07db_core.sql
COPY 02_DATABASE/seed_demo/002_seed_07db_demo.sql ./db/002_seed_07db_demo.sql

EXPOSE 5000

ENTRYPOINT ["dotnet", "WmsDemo.Api.dll"]
