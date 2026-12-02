FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /src

COPY Vortex.Gov.slnx ./
COPY src/Vortex.Gov.SharedKernel/Vortex.Gov.SharedKernel.csproj src/Vortex.Gov.SharedKernel/
COPY src/Vortex.Gov.Identity/Vortex.Gov.Identity.csproj src/Vortex.Gov.Identity/
COPY src/Vortex.Gov.Cadastros/Vortex.Gov.Cadastros.csproj src/Vortex.Gov.Cadastros/
COPY src/Vortex.Gov.Contabilidade/Vortex.Gov.Contabilidade.csproj src/Vortex.Gov.Contabilidade/
COPY src/Vortex.Gov.Licitacoes/Vortex.Gov.Licitacoes.csproj src/Vortex.Gov.Licitacoes/
COPY src/Vortex.Gov.Almoxarifado/Vortex.Gov.Almoxarifado.csproj src/Vortex.Gov.Almoxarifado/
COPY src/Vortex.Gov.Patrimonio/Vortex.Gov.Patrimonio.csproj src/Vortex.Gov.Patrimonio/
COPY src/Vortex.Gov.Transparencia/Vortex.Gov.Transparencia.csproj src/Vortex.Gov.Transparencia/
COPY src/Vortex.Gov.Persistence/Vortex.Gov.Persistence.csproj src/Vortex.Gov.Persistence/
COPY src/Vortex.Gov.Api/Vortex.Gov.Api.csproj src/Vortex.Gov.Api/

RUN dotnet restore src/Vortex.Gov.Api/Vortex.Gov.Api.csproj

COPY src/ src/
RUN dotnet publish src/Vortex.Gov.Api/Vortex.Gov.Api.csproj -c Release -o /app/publish --no-restore

FROM mcr.microsoft.com/dotnet/aspnet:10.0 AS runtime
WORKDIR /app
ENV ASPNETCORE_URLS=http://+:8080
EXPOSE 8080
COPY --from=build /app/publish .
ENTRYPOINT ["dotnet", "Vortex.Gov.Api.dll"]
