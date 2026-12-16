# syntax=docker/dockerfile:1
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restore first so the package layer stays cached until a project file changes.
COPY common.props ./
COPY src/Embarance.Domain.Shared/Embarance.Domain.Shared.csproj src/Embarance.Domain.Shared/
COPY src/Embarance.Domain/Embarance.Domain.csproj src/Embarance.Domain/
COPY src/Embarance.Application.Contracts/Embarance.Application.Contracts.csproj src/Embarance.Application.Contracts/
COPY src/Embarance.Application/Embarance.Application.csproj src/Embarance.Application/
COPY src/Embarance.EntityFrameworkCore/Embarance.EntityFrameworkCore.csproj src/Embarance.EntityFrameworkCore/
COPY src/Embarance.HttpApi/Embarance.HttpApi.csproj src/Embarance.HttpApi/
COPY host/Embarance.HttpApi.Host/Embarance.HttpApi.Host.csproj host/Embarance.HttpApi.Host/
RUN dotnet restore host/Embarance.HttpApi.Host/Embarance.HttpApi.Host.csproj

COPY src/ src/
COPY host/ host/
RUN dotnet publish host/Embarance.HttpApi.Host/Embarance.HttpApi.Host.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
# Documents and data-protection keys live in mounted directories; a fresh named volume takes over this ownership.
RUN mkdir -p /app/data/documents /app/data/keys && chown -R "$APP_UID" /app/data
# The image's built-in unprivileged user.
USER $APP_UID
ENTRYPOINT ["dotnet", "Embarance.HttpApi.Host.dll"]
