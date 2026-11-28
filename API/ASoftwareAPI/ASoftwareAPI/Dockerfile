# Imagem da API (.NET 8) em dois estágios:
#  1. "build": usa o SDK (pesado) para compilar e publicar
#  2. final:   usa só o runtime do ASP.NET (leve) e copia o resultado do estágio 1
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

# Copia primeiro só o .csproj para o Docker reaproveitar o cache do restore quando só o código mudar
COPY ASoftwareVersaoFisioterapiaAPI.csproj NuGet.Config ./
RUN dotnet restore

COPY . .
RUN dotnet publish -c Release -o /app --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /app .

# A API escuta HTTP na porta 8080 só dentro da rede do Docker; o HTTPS é feito pelo Caddy
ENV ASPNETCORE_HTTP_PORTS=8080
EXPOSE 8080

# Roda sem ser root (usuário "app" já existe nas imagens do .NET 8)
USER $APP_UID

ENTRYPOINT ["dotnet", "ASoftwareVersaoFisioterapiaAPI.dll"]
