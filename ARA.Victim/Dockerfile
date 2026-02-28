FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY ["ARA.Victim/ARA.Victim.csproj", "ARA.Victim/"]
COPY ["ARA.Application/ARA.Application.csproj", "ARA.Application/"]
COPY ["ARA.Domain/ARA.Domain.csproj", "ARA.Domain/"]
COPY ["ARA.Infrastructure/ARA.Infrastructure.csproj", "ARA.Infrastructure/"]
RUN dotnet restore "ARA.Victim/ARA.Victim.csproj"
COPY . .
WORKDIR "/src/ARA.Victim"
RUN dotnet build "ARA.Victim.csproj" -c Release -o /app/build

FROM build AS publish
RUN dotnet publish "ARA.Victim.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=publish /app/publish .
ENTRYPOINT ["dotnet", "ARA.Victim.dll"]
