#!/bin/bash
# build.sh: makes out/Automatio.zip, the file for "External Logic" in the ODC Portal
set -euo pipefail
cd "$(dirname "$0")"
rm -f out/Automatio.zip
dotnet publish src -c Release --no-self-contained -o out/lib
cd out/lib
python3 -m zipfile -c ../Automatio.zip ./*.dll ./*.deps.json
