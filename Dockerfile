FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
ARG HOST
WORKDIR /source
COPY global.json Directory.Build.props Directory.Packages.props .editorconfig ./
COPY src ./src
COPY tools ./tools
RUN dotnet publish "$(find src tools -name "${HOST}.csproj")" -c Release -o /app -nologo

FROM mcr.microsoft.com/dotnet/aspnet:10.0
ARG HOST
WORKDIR /app
COPY --from=build /app .
RUN mkdir /spool /mail && chown "$APP_UID" /spool /mail
USER $APP_UID
ENV ASPNETCORE_HTTP_PORTS=8080 HOST_ASSEMBLY="${HOST}.dll"
EXPOSE 8080
ENTRYPOINT ["sh", "-c", "exec dotnet \"$HOST_ASSEMBLY\" \"$@\"", "--"]
