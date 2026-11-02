@echo off
setlocal
set "BIN_EXE=%~dp0bin\Debug\net9.0\KayitHaftasiSunucusu.exe"
if exist "%BIN_EXE%" (
    "%BIN_EXE%" %*
) else (
    dotnet run --project "%~dp0KayitHaftasiSunucusu.csproj" --no-launch-profile -- %*
)
