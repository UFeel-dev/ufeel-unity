#!/usr/bin/env bash

# * downloads the C# adapter archive of the ufeel version in UFEEL_VERSION and syncs it into this package

set -euo pipefail

readonly RELEASES_URL="${UFEEL_RELEASES_URL:-https://github.com/UFeel-dev/ufeel/releases/download}"

error() { printf 'error: %s\n' "$*" >&2; exit 1; }

package_dir="$(realpath "$(dirname "$0")/..")"
version="$(tr -d '[:space:]' < "$package_dir/UFEEL_VERSION")"
[[ "$version" =~ ^[0-9]+\.[0-9]+\.[0-9]+(-[0-9A-Za-z.-]+)?$ ]] || error "UFEEL_VERSION holds '$version', not a ufeel version"
for tool in curl unzip sha256sum rsync; do
    command -v "$tool" >/dev/null || error "$tool is required"
done

download_dir="$(mktemp -d)"
trap 'rm -rf "$download_dir"' EXIT
archive="ufeel-v$version-adapter-csharp-x86_64.zip"
for asset in SHA256SUMS "$archive"; do
    curl -fsSL --retry 3 -o "$download_dir/$asset" "$RELEASES_URL/v$version/$asset" ||
        error "cannot download $asset of ufeel v$version"
done
(
    cd "$download_dir"
    grep -F "  $archive" SHA256SUMS > expected
    sha256sum --quiet --check expected
) || error "$archive does not match the SHA256SUMS of ufeel v$version"
unzip -q "$download_dir/$archive" -d "$download_dir"

adapter_dir="$download_dir/ufeel-v$version/adapters/csharp"
linux_source="$adapter_dir/linux"
windows_source="$adapter_dir/windows"
linux_dir="$package_dir/Runtime/Plugins/Linux-x86_64"
windows_dir="$package_dir/Runtime/Plugins/Windows-x86_64"
core_dir="$package_dir/Runtime/Core"

[[ -f "$linux_source/libufeel_wrapper.so" ]] || error "$archive has no Linux package"
[[ -f "$windows_source/ufeel_wrapper.dll" ]] || error "$archive has no Windows package"
[[ -d "$adapter_dir/UFeel.Core" ]] || error "$archive has no C# adapter sources"

sync() { rsync -a --delete --exclude='*.meta' "$@"; }

sync_shared()
{
    local source="$1" destination="$2"
    sync "$source/models/" "$destination/models/"
    sync "$source/licenses/" "$destination/licenses/"
    sync "$source/LICENSE" "$source/THIRD_PARTY_NOTICES.md" "$destination/"
}

mkdir -p "$linux_dir" "$windows_dir"
sync "$linux_source/libufeel_wrapper.so" "$linux_dir/"
sync --copy-links --exclude='*.so.*.*.*' "$linux_source/dependencies/" "$linux_dir/dependencies/"
sync_shared "$linux_source" "$linux_dir"
rsync -a --delete --exclude='*.meta' --include='*.dll' --exclude='*' "$windows_source/" "$windows_dir/"
sync_shared "$windows_source" "$windows_dir"
sync "$adapter_dir/UFeel.Core/" "$core_dir/"

remove_orphans()
{
    local removed=0 meta
    while IFS= read -r -d '' meta; do
        [[ -e "${meta%.meta}" || -L "${meta%.meta}" ]] && continue
        rm -- "$meta"
        removed=1
    done < <(find "$linux_dir" "$windows_dir" "$core_dir" -name '*.meta' -print0 2>/dev/null)
    while IFS= read -r -d '' directory; do
        rmdir -- "$directory"
        removed=1
    done < <(find "$linux_dir" "$windows_dir" "$core_dir" -mindepth 1 -depth -type d -empty -print0 2>/dev/null)
    ((removed))
}

while remove_orphans; do :; done

sed -i -E "0,/\"version\":/s/(\"version\": *\")[^\"]*\"/\1$version\"/" "$package_dir/package.json"
printf 'Updated %s to ufeel v%s\n' "$package_dir" "$version"
