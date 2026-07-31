FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src
COPY . .
RUN dotnet restore MemeTokenHub.PaymentService.sln \
    && dotnet publish src/MemeTokenHub.PaymentService.Api/MemeTokenHub.PaymentService.Api.csproj \
        --configuration Release --no-restore --output /app

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
COPY --from=build /app .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "MemeTokenHub.PaymentService.Api.dll"]
