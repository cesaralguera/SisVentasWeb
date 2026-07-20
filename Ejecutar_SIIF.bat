@echo off
REM Ejecuta la version ya compilada de SIIF (carpeta publish\)
REM sin necesidad de abrir Visual Studio.
cd /d "%~dp0publish"

set ASPNETCORE_URLS=http://localhost:5267

echo Iniciando SIIF...
start "" http://localhost:5267/Login
SisVentasWeb.exe
