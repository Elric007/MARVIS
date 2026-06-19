FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["Domain/MARVIS.Domain.csproj", "Domain/"]
COPY ["Application/MARVIS.Application.csproj", "Application/"]
COPY ["Infrastructure/MARVIS.Infrastructure.csproj", "Infrastructure/"]
COPY ["API/MARVIS.API.csproj", "API/"]
RUN dotnet restore "API/MARVIS.API.csproj"

COPY . .
WORKDIR "/src/API"
RUN dotnet build "MARVIS.API.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "MARVIS.API.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
EXPOSE 80
ENTRYPOINT ["dotnet", "MARVIS.API.dll"]
