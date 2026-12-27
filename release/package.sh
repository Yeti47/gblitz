#!/usr/bin/env bash
# Builds a release that runs without .NET. Usage: release/package.sh <version> <linux-x64|win-x64>
# The archive ends up in dist/.
set -euo pipefail

if [[ $# -ne 2 || ! $1 =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.-]+)?$ || ! $2 =~ ^(linux|win)-x64$ ]]; then
  echo "Usage: $0 <version, like 0.1.0 or 0.1.0-beta.1> <linux-x64|win-x64>" >&2
  exit 1
fi

version=$1
platform=$2
root=$(cd "$(dirname "$0")/.." && pwd)
dist=$root/dist
name=G-Blitz-$version-$platform
folder=$dist/$name

rm -rf "$folder" "$folder.zip" "$folder.tar.gz"
dotnet publish "$root/src/GBlitz" \
  --configuration Release \
  --runtime "$platform" \
  --self-contained \
  --output "$folder" \
  -p:Version="$version" \
  -p:DebugType=embedded \
  -p:RestoreLockedMode=true

dotnet_root=$(dirname "$(readlink -f "$(command -v dotnet)")")
mkdir "$folder/licenses"
cp "$root/LICENSE" "$folder/licenses/G-Blitz.txt"
cp "$root/release/third-party.txt" "$folder/licenses/third-party.txt"
cp "$root/release/LGPL-2.1.txt" "$folder/licenses/LGPL-2.1.txt"
cp "$dotnet_root/LICENSE.txt" "$folder/licenses/dotnet.txt"
cp "$dotnet_root/ThirdPartyNotices.txt" "$folder/licenses/dotnet-third-party.txt"
sed "s/@VERSION@/$version/" "$root/release/README.txt" > "$folder/README.txt"

cd "$dist"
if [[ $platform == win-x64 ]]; then
  sed -i 's/$/\r/' "$name/README.txt"
  zip -qr "$name.zip" "$name"
else
  tar -czf "$name.tar.gz" --owner=0 --group=0 "$name" # unlike zip, keeps the game executable
fi
ls -lh "$name".*
