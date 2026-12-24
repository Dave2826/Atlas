# Etapa 1: compilar con el SDK
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Restaurar primero para aprovechar la cache cuando solo cambia el codigo
COPY Atlas.csproj ./
RUN dotnet restore Atlas.csproj

COPY . .
RUN dotnet publish Atlas.csproj -c Release -o /app --no-restore /p:UseAppHost=false

# Etapa 2: imagen final, solo con el runtime
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app

# Aqui se guardan las llaves de las cookies (se monta como volumen)
RUN mkdir -p /home/app/.aspnet/DataProtection-Keys && chown -R $APP_UID /home/app/.aspnet

COPY --from=build /app .

# Usuario sin privilegios que ya trae la imagen
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Atlas.dll"]
