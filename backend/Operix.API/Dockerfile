FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY ["Operix.API/Operix.API.csproj", "Operix.API/"]
COPY ["Operix.Application/Operix.Application.csproj", "Operix.Application/"]
COPY ["Operix.Domain/Operix.Domain.csproj", "Operix.Domain/"]
COPY ["Operix.Infrastructure/Operix.Infrastructure.csproj", "Operix.Infrastructure/"]

RUN dotnet restore "Operix.API/Operix.API.csproj"

COPY . .

WORKDIR "/src/Operix.API"
RUN dotnet publish "Operix.API.csproj" -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
RUN apt-get update && apt-get install -y curl && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Operix.API.dll"]
