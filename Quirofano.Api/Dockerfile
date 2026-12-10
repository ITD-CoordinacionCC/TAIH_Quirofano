# Imagen de solo ejecución: copia la salida de
#   dotnet publish Quirofano.Api -c Release -o publish/Quirofano.Api
# (la misma que publica el CD). Se construye desde la raíz del repositorio.
FROM mcr.microsoft.com/dotnet/aspnet:10.0
WORKDIR /app
COPY publish/Quirofano.Api/ .
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "Quirofano.Api.dll"]
