FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/VyshBuild.Gateway/VyshBuild.Gateway.csproj", "src/VyshBuild.Gateway/"]
RUN dotnet restore "src/VyshBuild.Gateway/VyshBuild.Gateway.csproj"

COPY . .
WORKDIR /src/src/VyshBuild.Gateway
RUN dotnet publish "VyshBuild.Gateway.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "VyshBuild.Gateway.dll"]
