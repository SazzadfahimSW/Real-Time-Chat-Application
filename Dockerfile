FROM node:22-alpine AS client
WORKDIR /src
COPY client/package*.json ./
RUN npm ci
COPY client/ ./
RUN npm run build -- --configuration production

FROM mcr.microsoft.com/dotnet/sdk:11.0 AS api
WORKDIR /src
COPY UserRegistration/UserRegistration.csproj UserRegistration/
RUN dotnet restore UserRegistration/UserRegistration.csproj
COPY UserRegistration/ UserRegistration/
RUN dotnet publish UserRegistration/UserRegistration.csproj -c Release -o /app/publish

FROM mcr.microsoft.com/dotnet/aspnet:11.0 AS final
WORKDIR /app
COPY --from=api /app/publish ./
COPY --from=client /src/dist/client/browser ./wwwroot
ENV ASPNETCORE_URLS=http://+:10000
EXPOSE 10000
ENTRYPOINT ["dotnet", "UserRegistration.dll"]