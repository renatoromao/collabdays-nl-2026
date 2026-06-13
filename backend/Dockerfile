FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

COPY src/CollabDays.AgentApi/CollabDays.AgentApi.csproj src/CollabDays.AgentApi/
RUN dotnet restore src/CollabDays.AgentApi/CollabDays.AgentApi.csproj

COPY src/ src/
RUN dotnet publish src/CollabDays.AgentApi/CollabDays.AgentApi.csproj -c Release -o /app

FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_URLS=http://0.0.0.0:5080
EXPOSE 5080

ENTRYPOINT ["dotnet", "CollabDays.AgentApi.dll"]
