FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["ARA.Worker/ARA.Worker.csproj", "ARA.Worker/"]
COPY ["ARA.Application/ARA.Application.csproj", "ARA.Application/"]
COPY ["ARA.Domain/ARA.Domain.csproj", "ARA.Domain/"]
COPY ["ARA.Infrastructure/ARA.Infrastructure.csproj", "ARA.Infrastructure/"]
RUN dotnet restore "ARA.Worker/ARA.Worker.csproj"
COPY . .
WORKDIR "/src/ARA.Worker"
RUN dotnet build "ARA.Worker.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ARA.Worker.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ARA.Worker.dll"]
