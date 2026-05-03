# Estágio de Build
FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

# Copiar arquivos de projeto e restaurar dependências
COPY ["NexusAsset.Api.csproj", "./"]
RUN dotnet restore "NexusAsset.Api.csproj"

# Copiar o restante do código e compilar
COPY . .
RUN dotnet build "NexusAsset.Api.csproj" -c Release -o /app/build

# Publicar a aplicação
FROM build AS publish
RUN dotnet publish "NexusAsset.Api.csproj" -c Release -o /app/publish /p:UseAppHost=false

# Estágio Final (Imagem de Runtime)
FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS final
WORKDIR /app
EXPOSE 8080
ENV ASPNETCORE_URLS=http://+:8080

# Copiar os arquivos publicados do estágio anterior
COPY --from=publish /app/publish .

# Criar pasta para uploads se não existir (embora em PaaS como Render o disco seja efêmero)
RUN mkdir -p wwwroot/uploads

ENTRYPOINT ["dotnet", "NexusAsset.Api.dll"]
