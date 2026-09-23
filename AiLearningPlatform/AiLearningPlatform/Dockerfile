FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS base
WORKDIR /app
EXPOSE 8080

FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["AiLearningPlatform/AiLearningPlatform.csproj", "AiLearningPlatform/"]
RUN dotnet restore "AiLearningPlatform/AiLearningPlatform.csproj"

COPY . .

WORKDIR "/src/AiLearningPlatform"

RUN dotnet publish "AiLearningPlatform.csproj" \
    -c Release \
    -o /app/publish \
    /p:UseAppHost=false

FROM base AS final
WORKDIR /app

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "AiLearningPlatform.dll"]