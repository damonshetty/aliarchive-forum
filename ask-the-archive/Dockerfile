# Ask the Archive API (forum mode). Retrieval-only, no model, no secrets baked in.
# Build from ask-the-archive/:  docker build -t ask-the-archive:1 .
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src
COPY src/AliArchive.Rag/AliArchive.Rag.csproj src/AliArchive.Rag/
COPY src/AliArchive.Forum/AliArchive.Forum.csproj src/AliArchive.Forum/
COPY src/AliArchive.Ask.Api/AliArchive.Ask.Api.csproj src/AliArchive.Ask.Api/
RUN dotnet restore src/AliArchive.Ask.Api/AliArchive.Ask.Api.csproj
COPY src/AliArchive.Rag/ src/AliArchive.Rag/
COPY src/AliArchive.Forum/ src/AliArchive.Forum/
COPY src/AliArchive.Ask.Api/ src/AliArchive.Ask.Api/
RUN dotnet publish src/AliArchive.Ask.Api -c Release -o /out --no-restore /p:UseAppHost=false

FROM mcr.microsoft.com/dotnet/aspnet:8.0
WORKDIR /app
COPY --from=build /out .
RUN mkdir -p /data && chown app:app /data
USER app
ENV ASPNETCORE_URLS=http://0.0.0.0:8080 \
    ASK_DATA_PATH=/data/forum-snapshot.json \
    ASK_RESYNC_MINUTES=15 \
    DOTNET_gcServer=0
VOLUME /data
EXPOSE 8080
HEALTHCHECK --interval=60s --timeout=5s --start-period=20s --retries=3 \
  CMD ["dotnet", "AliArchive.Ask.Api.dll", "--healthcheck"]
ENTRYPOINT ["dotnet", "AliArchive.Ask.Api.dll"]
