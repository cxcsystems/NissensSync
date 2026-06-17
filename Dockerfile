FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["NissensSync.Worker/NissensSync.Worker.csproj", "NissensSync.Worker/"]
COPY ["NissensSync.Core/NissensSync.Core.csproj", "NissensSync.Core/"]
RUN dotnet restore "NissensSync.Worker/NissensSync.Worker.csproj"
COPY . .
WORKDIR "/src/NissensSync.Worker"
RUN dotnet build "NissensSync.Worker.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "NissensSync.Worker.csproj" -c Release -o /app/publish

FROM base AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENV DOTNET_ENVIRONMENT=Production
ENTRYPOINT ["dotnet", "NissensSync.Worker.dll"]