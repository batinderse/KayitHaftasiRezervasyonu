#!/usr/bin/env bash
SCRIPT_DIR="$(cd "$(dirname "${BASH_SOURCE[0]}")" && pwd)"
BIN_DLL="$SCRIPT_DIR/bin/Debug/net9.0/KayitHaftasiSunucusu.dll"
if [ -f "$BIN_DLL" ]; then
    dotnet "$BIN_DLL" "$@"
else
    dotnet run --project "$SCRIPT_DIR/KayitHaftasiSunucusu.csproj" --no-launch-profile -- "$@"
fi
