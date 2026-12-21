# ---------------------------------------------------------------- compilación
FROM mcr.microsoft.com/dotnet/sdk:8.0 AS build
WORKDIR /src

COPY src/FacturaExtractor.Api/FacturaExtractor.Api.csproj src/FacturaExtractor.Api/
COPY src/FacturaExtractor.Application/FacturaExtractor.Application.csproj src/FacturaExtractor.Application/
COPY src/FacturaExtractor.Infrastructure/FacturaExtractor.Infrastructure.csproj src/FacturaExtractor.Infrastructure/
COPY tests/FacturaExtractor.Tests/FacturaExtractor.Tests.csproj tests/FacturaExtractor.Tests/
RUN dotnet restore tests/FacturaExtractor.Tests/FacturaExtractor.Tests.csproj

COPY src/ src/
COPY tests/ tests/
COPY fixtures/ fixtures/
RUN dotnet publish src/FacturaExtractor.Api/FacturaExtractor.Api.csproj -c Release -o /app/publish --no-restore /p:UseAppHost=false

# ---------------------------------------------------------------- pruebas (docker build --target pruebas)
FROM build AS pruebas
RUN apt-get update \
    && apt-get install -y --no-install-recommends poppler-utils tesseract-ocr tesseract-ocr-spa imagemagick \
    && rm -rf /var/lib/apt/lists/*
ENV FACTURA_EXTRACTOR_INTEGRACION=1 \
    FacturaExtractor__ImageMagickEjecutable=convert
CMD ["dotnet", "test", "tests/FacturaExtractor.Tests/FacturaExtractor.Tests.csproj", "--no-restore", "--logger", "console;verbosity=normal"]

# ---------------------------------------------------------------- imagen final
FROM mcr.microsoft.com/dotnet/aspnet:8.0 AS final
RUN apt-get update \
    && apt-get install -y --no-install-recommends poppler-utils tesseract-ocr tesseract-ocr-spa imagemagick \
    && rm -rf /var/lib/apt/lists/*
WORKDIR /app
COPY --from=build /app/publish .

# Con el ImageMagick de Debian el ejecutable es "convert", no "magick".
ENV ASPNETCORE_HTTP_PORTS=8080 \
    FacturaExtractor__ImageMagickEjecutable=convert
USER $APP_UID
EXPOSE 8080
ENTRYPOINT ["dotnet", "FacturaExtractor.Api.dll"]
