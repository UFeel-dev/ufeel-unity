#!/usr/bin/env bash

# * syncs a ufeel release folder (package/release, or the extracted ufeel-v<VERSION> archives) into this package

set -euo pipefail

error() { printf 'error: %s\n' "$*" >&2; exit 1; }

(($# == 1)) || error "usage: $0 <ufeel release directory holding linux/ and adapters/>"

release_dir="$(realpath "$1")"
source_dir="$release_dir/linux"
adapter_dir="$release_dir/adapters/csharp/UFeel.Core"
package_dir="$(realpath "$(dirname "$0")/..")"
plugins_dir="$package_dir/Runtime/Plugins/Linux-x86_64"
core_dir="$package_dir/Runtime/Core"

[[ -f "$source_dir/libufeel_wrapper.so" ]] || error "$source_dir/libufeel_wrapper.so not found"
[[ -d "$source_dir/licenses" ]] || error "$source_dir/licenses not found, rebuild the package"
[[ -d "$adapter_dir" ]] || error "$adapter_dir not found, build with --adapter csharp or extract the adapter-csharp archive"

sync() { rsync -a --delete --exclude='*.meta' "$@"; }

mkdir -p "$plugins_dir"
sync "$source_dir/libufeel_wrapper.so" "$plugins_dir/"
sync --copy-links --exclude='*.so.*.*.*' "$source_dir/dependencies/" "$plugins_dir/dependencies/"
sync "$source_dir/models/" "$plugins_dir/models/"
sync "$source_dir/licenses/" "$plugins_dir/licenses/"
sync "$source_dir/LICENSE" "$source_dir/THIRD_PARTY_NOTICES.md" "$plugins_dir/"
sync "$adapter_dir/" "$core_dir/"

remove_orphans()
{
    local removed=0 meta
    while IFS= read -r -d '' meta; do
        [[ -e "${meta%.meta}" || -L "${meta%.meta}" ]] && continue
        rm -- "$meta"
        removed=1
    done < <(find "$plugins_dir" "$core_dir" -name '*.meta' -print0 2>/dev/null)
    while IFS= read -r -d '' directory; do
        rmdir -- "$directory"
        removed=1
    done < <(find "$plugins_dir" "$core_dir" -mindepth 1 -depth -type d -empty -print0 2>/dev/null)
    ((removed))
}

while remove_orphans; do :; done

printf 'Updated %s from %s\n' "$package_dir" "$release_dir"
