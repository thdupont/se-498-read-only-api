# syntax=docker/dockerfile:1.7

FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY src/PokeApi/PokeApi.csproj src/PokeApi/
RUN dotnet restore src/PokeApi/PokeApi.csproj
COPY src/PokeApi/ src/PokeApi/
RUN dotnet publish src/PokeApi/PokeApi.csproj -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080
ENTRYPOINT ["dotnet", "PokeApi.dll"]
