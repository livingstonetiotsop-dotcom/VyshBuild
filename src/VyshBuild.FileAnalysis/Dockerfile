FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY ["src/VyshBuild.FileAnalysis/VyshBuild.FileAnalysis.csproj", "src/VyshBuild.FileAnalysis/"]
RUN dotnet restore "src/VyshBuild.FileAnalysis/VyshBuild.FileAnalysis.csproj"

COPY . .
WORKDIR /src/src/VyshBuild.FileAnalysis
RUN dotnet publish "VyshBuild.FileAnalysis.csproj" -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
WORKDIR /app
COPY --from=build /app/publish .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "VyshBuild.FileAnalysis.dll"]
