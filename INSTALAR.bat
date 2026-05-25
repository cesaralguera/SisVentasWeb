@echo off
echo ============================================
echo   SIIF Web - Instalador de dependencias
echo ============================================
echo.

REM Verificar .NET 8
dotnet --version > nul 2>&1
IF %ERRORLEVEL% NEQ 0 (
    echo ERROR: .NET 8 SDK no encontrado.
    echo Descargalo de: https://dotnet.microsoft.com/download/dotnet/8.0
    pause
    exit /b 1
)

echo [1/3] Configurando NuGet...
dotnet nuget add source https://api.nuget.org/v3/index.json --name nuget.org 2>nul

echo [2/3] Restaurando paquetes...
dotnet restore SisVentasWeb.csproj

echo [3/3] Compilando proyecto...
dotnet build SisVentasWeb.csproj

echo.
echo ============================================
echo   Listo! Ejecuta con: dotnet run
echo   O abre en Visual Studio y presiona F5
echo ============================================
pause
