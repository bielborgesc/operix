# Build context: backend/ (docker build -f Operix.API/Dockerfile backend)
FROM mcr.microsoft.com/dotnet/sdk:10.0.301 AS build
WORKDIR /src

COPY ["Operix.API/Operix.API.csproj", "Operix.API/"]
COPY ["Operix.Application/Operix.Application.csproj", "Operix.Application/"]
COPY ["Operix.Domain/Operix.Domain.csproj", "Operix.Domain/"]
COPY ["Operix.Infrastructure/Operix.Infrastructure.csproj", "Operix.Infrastructure/"]

RUN dotnet restore "Operix.API/Operix.API.csproj"

COPY . .

WORKDIR "/src/Operix.API"
RUN dotnet publish "Operix.API.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0.9 AS final
WORKDIR /app
COPY --from=build /app/publish .

# Runs as the image's unprivileged "app" user. The key folder is created here so a named volume
# mounted on it is owned by that user (ASP.NET keeps its Data Protection keys there).
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys && chown -R "$APP_UID" /home/app/.aspnet
USER $APP_UID

ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Health check with bash alone (no curl in the image). "localhost" must be in AllowedHosts.
HEALTHCHECK --interval=15s --timeout=5s --start-period=60s --retries=5 \
  CMD ["bash", "-c", "exec 3<>/dev/tcp/127.0.0.1/8080 && printf 'GET /api/health HTTP/1.0\\r\\nHost: localhost\\r\\n\\r\\n' >&3 && head -n 1 <&3 | grep -q ' 200 '"]

ENTRYPOINT ["dotnet", "Operix.API.dll"]
