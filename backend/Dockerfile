FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY FoodDelivery.sln ./
COPY src/FoodDelivery.Domain/FoodDelivery.Domain.csproj src/FoodDelivery.Domain/
COPY src/FoodDelivery.Application/FoodDelivery.Application.csproj src/FoodDelivery.Application/
COPY src/FoodDelivery.Infrastructure/FoodDelivery.Infrastructure.csproj src/FoodDelivery.Infrastructure/
COPY src/FoodDelivery.Api/FoodDelivery.Api.csproj src/FoodDelivery.Api/
RUN dotnet restore src/FoodDelivery.Api/FoodDelivery.Api.csproj
COPY src/ src/
RUN dotnet publish src/FoodDelivery.Api/FoodDelivery.Api.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
ENTRYPOINT ["dotnet", "FoodDelivery.Api.dll"]
