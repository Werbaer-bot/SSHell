FROM mcr.microsoft.com/dotnet/sdk:10.0 AS build
WORKDIR /source
COPY Directory.Build.props .
COPY src/SSHell/ src/SSHell/
COPY src/SSHell.Shared/ src/SSHell.Shared/
RUN dotnet publish src/SSHell/SSHell.csproj -c Release -o /out --no-self-contained

FROM mcr.microsoft.com/dotnet/runtime:10.0
WORKDIR /app
COPY --from=build /out/ .
ENV SSHELL_BIND=0.0.0.0
EXPOSE 2222
USER $APP_UID
ENTRYPOINT ["dotnet", "SSHell.dll"]
