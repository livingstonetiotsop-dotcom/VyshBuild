FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/VyshBuild.FileStorage/VyshBuild.FileStorage.csproj", "src/VyshBuild.FileStorage/"]
RUN dotnet restore "src/VyshBuild.FileStorage/VyshBuild.FileStorage.csproj"

COPY . .
WORKDIR /src/src/VyshBuild.FileStorage
RUN dotnet publish "VyshBuild.FileStorage.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "VyshBuild.FileStorage.dll"]
