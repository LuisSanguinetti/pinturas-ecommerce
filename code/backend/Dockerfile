FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY Backend.sln .
COPY Backend.Domain/Backend.Domain.csproj Backend.Domain/
COPY Backend.DataAccess/Backend.DataAccess.csproj Backend.DataAccess/
COPY Backend.BusinessLogic/Backend.BusinessLogic.csproj Backend.BusinessLogic/
COPY Backend.WebApi/Backend.WebApi.csproj Backend.WebApi/
COPY Backend.Tests/Backend.Tests.csproj Backend.Tests/
RUN dotnet restore Backend.WebApi/Backend.WebApi.csproj

COPY . .
RUN dotnet publish Backend.WebApi/Backend.WebApi.csproj -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app .

ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080

# Run as the non-root user shipped with the aspnet base image.
USER app

ENTRYPOINT ["dotnet", "Backend.WebApi.dll"]
