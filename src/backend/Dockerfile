# Build stage
FROM mcr.microsoft.com/dotnet/sdk:10.0-preview AS build
WORKDIR /src

# Copy solution and project files for layer-cached restore
COPY ClinicPOS.sln .
COPY ClinicPOS.Domain/ClinicPOS.Domain.csproj ClinicPOS.Domain/
COPY ClinicPOS.Application/ClinicPOS.Application.csproj ClinicPOS.Application/
COPY ClinicPOS.Infrastructure/ClinicPOS.Infrastructure.csproj ClinicPOS.Infrastructure/
COPY ClinicPOS.Api/ClinicPOS.Api.csproj ClinicPOS.Api/
COPY ClinicPOS.Tests/ClinicPOS.Tests.csproj ClinicPOS.Tests/

RUN dotnet restore

# Copy everything and build
COPY . .
RUN dotnet publish ClinicPOS.Api/ClinicPOS.Api.csproj -c Release -o /app/publish

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:10.0-preview AS runtime
WORKDIR /app
COPY --from=build /app/publish .

EXPOSE 5000
ENV ASPNETCORE_URLS=http://+:5000
ENV ASPNETCORE_ENVIRONMENT=Production

ENTRYPOINT ["dotnet", "ClinicPOS.Api.dll"]
