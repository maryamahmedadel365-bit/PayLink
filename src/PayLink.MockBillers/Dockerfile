FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY src/PayLink.MockBillers/PayLink.MockBillers.csproj src/PayLink.MockBillers/
RUN dotnet restore src/PayLink.MockBillers/PayLink.MockBillers.csproj
COPY src/PayLink.MockBillers/ src/PayLink.MockBillers/
RUN dotnet publish src/PayLink.MockBillers/PayLink.MockBillers.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish .
EXPOSE 8081
ENV ASPNETCORE_HTTP_PORTS=8081
ENTRYPOINT ["dotnet", "PayLink.MockBillers.dll"]
