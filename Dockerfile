FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copy csproj files first for better layer caching
COPY ["CreditFlow/CreditFlow.csproj", "CreditFlow/"]
COPY ["CreditFlow.Common/CreditFlow.Common.csproj", "CreditFlow.Common/"]
COPY ["CreditFlow.DataAccess/CreditFlow.DataAccess.csproj", "CreditFlow.DataAccess/"]
COPY ["CreditFLow.Domain/CreditFLow.Domain.csproj", "CreditFLow.Domain/"]
COPY ["CreditFlow.Service/CreditFlow.BussinesLogic.csproj", "CreditFlow.Service/"]

RUN dotnet restore "CreditFlow/CreditFlow.csproj"

# Copy the rest of the source code and publish
COPY . .
WORKDIR "/src/CreditFlow"
RUN dotnet publish "CreditFlow.csproj" -c Release -o /app/publish /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app

ENV ASPNETCORE_URLS=http://+:8080
ENV ASPNETCORE_ENVIRONMENT=Production

EXPOSE 8080

COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "CreditFlow.dll"]
