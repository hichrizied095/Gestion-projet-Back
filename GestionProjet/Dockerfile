# Étape 1 : build
FROM mcr.microsoft.com/dotnet/sdk:8.0.407 AS build
WORKDIR /src

# Copier le fichier .csproj et restaurer les dépendances
COPY GestionProjet.csproj ./
RUN dotnet restore

# Copier le reste des fichiers et publier en mode Release
COPY . ./
RUN dotnet publish -c Release -o /app/publish

# Étape 2 : image runtime
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS runtime
WORKDIR /app
COPY --from=build /app/publish ./

# Exposer le port (à adapter si besoin)
EXPOSE 80

# Lancer l'application
ENTRYPOINT ["dotnet", "GestionProjet.dll"]
