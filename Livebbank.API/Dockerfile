# Build stage
FROM mcr.microsoft.com/dotnet/sdk:9.0 AS build
WORKDIR /src

# Copy solution and project files
COPY *.sln ./
COPY FiancaAluguel.Common/FiancaAluguel.Common.csproj FiancaAluguel.Common/
COPY FiancaAluguel.DataAccess/FiancaAluguel.DataAccess.csproj FiancaAluguel.DataAccess/
COPY FiancaAluguel.Models/FiancaAluguel.Models.csproj FiancaAluguel.Models/
COPY FiancaAluguel.Repository/FiancaAluguel.Repository.csproj FiancaAluguel.Repository/
COPY FiancaAluguel.Service/FiancaAluguel.Service.csproj FiancaAluguel.Service/
COPY Livebbank.API/Livebbank.api.csproj Livebbank.API/

RUN dotnet restore Livebbank.API/Livebbank.api.csproj

# Copy the rest of the source
COPY . .

RUN dotnet publish Livebbank.API/Livebbank.api.csproj -c Release -o /app/publish /p:UseAppHost=false

# Runtime stage
FROM mcr.microsoft.com/dotnet/aspnet:9.0 AS final
WORKDIR /app

# Expose the container port
EXPOSE 8080

ENV ASPNETCORE_URLS=http://+:8080

COPY --from=build /app/publish .

ENTRYPOINT ["dotnet", "Livebbank.api.dll"]


