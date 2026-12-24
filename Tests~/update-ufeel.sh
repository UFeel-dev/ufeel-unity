#!/usr/bin/env bash

# * runs Tools~/update-ufeel.sh on a copy of the package with a made-up release

set -euo pipefail

error() { printf 'error: %s\n' "$*" >&2; exit 1; }

package_dir="$(realpath "$(dirname "$0")/..")"
work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
export UFEEL_RELEASES_URL="file://$work/releases"

package="$work/package"
native="$package/Runtime/Plugins"
core="$package/Runtime/Core"
mkdir -p "$package/Tools~" "$core/Rules" "$native/Linux-x86_64/dependencies" "$native/Linux-x86_64/models"
cp "$package_dir/Tools~/update-ufeel.sh" "$package/Tools~/"
cp "$package_dir/package.json" "$package/"
echo old >"$core/Old.cs"
echo old >"$core/Old.cs.meta"
echo kept >"$core/Rules/RuleSet.cs.meta"
echo old >"$native/Linux-x86_64/dependencies/libold.so.1"
echo old >"$native/Linux-x86_64/models/old.onnx"
echo old >"$native/Linux-x86_64/models/old.onnx.meta"
mkdir "$core/Empty"
echo old >"$core/Empty/Gone.cs.meta"
echo old >"$core/Empty.meta"

release="$work/releases/v9.8.7"
source="$work/ufeel-v9.8.7/adapters/csharp"
mkdir -p "$release" "$source/linux/dependencies" "$source/windows" "$source/UFeel.Core/Rules"
for platform in linux windows; do
    mkdir -p "$source/$platform/models" "$source/$platform/licenses"
    echo model >"$source/$platform/models/new.onnx"
    echo license >"$source/$platform/licenses/LICENSE"
    echo license >"$source/$platform/LICENSE"
    echo notice >"$source/$platform/THIRD_PARTY_NOTICES.md"
done
echo linux >"$source/linux/libufeel_wrapper.so"
echo dependency >"$source/linux/dependencies/libnew.so.1.2.3"
ln -s libnew.so.1.2.3 "$source/linux/dependencies/libnew.so.1"
echo windows >"$source/windows/ufeel_wrapper.dll"
echo notes >"$source/windows/ufeel_wrapper.pdb"
echo rules >"$source/UFeel.Core/Rules/RuleSet.cs"
archive=ufeel-v9.8.7-adapter-csharp-x86_64.zip
(cd "$work" && zip -qry "$release/$archive" ufeel-v9.8.7)
(cd "$release" && sha256sum "$archive" >SHA256SUMS)

update() { "$package/Tools~/update-ufeel.sh" >"$work/log" 2>&1; }

refuses()
{
    ! update || error "the update accepted $1"
    grep -q "$2" "$work/log" || { cat "$work/log" >&2; error "the refusal of $1 does not say '$2'"; }
    [[ -f "$core/Old.cs" ]] || error "the refusal of $1 changed the package"
}

echo latest >"$package/UFEEL_VERSION"
refuses "a version that is not one" "not a ufeel version"
echo 9.9.9 >"$package/UFEEL_VERSION"
refuses "a version without a release" "cannot download"
echo 9.8.7 >"$package/UFEEL_VERSION"
cp "$release/SHA256SUMS" "$work/sums"
echo "$(printf '0%.0s' {1..64})  $archive" >"$release/SHA256SUMS"
refuses "a damaged archive" "does not match"
cp "$work/sums" "$release/SHA256SUMS"

update || { cat "$work/log" >&2; error "the update failed"; }

expect() { [[ "$(cat "$1")" == "$2" ]] || error "$1 does not hold '$2'"; }
gone() { [[ ! -e "$1" ]] || error "$1 is left over"; }
expect "$native/Linux-x86_64/libufeel_wrapper.so" linux
expect "$native/Linux-x86_64/dependencies/libnew.so.1" dependency
expect "$native/Linux-x86_64/models/new.onnx" model
expect "$native/Windows-x86_64/ufeel_wrapper.dll" windows
expect "$native/Windows-x86_64/licenses/LICENSE" license
expect "$core/Rules/RuleSet.cs" rules
expect "$core/Rules/RuleSet.cs.meta" kept
[[ ! -L "$native/Linux-x86_64/dependencies/libnew.so.1" ]] || error "the dependencies hold a link"
gone "$native/Linux-x86_64/dependencies/libnew.so.1.2.3"
gone "$native/Linux-x86_64/dependencies/libold.so.1"
gone "$native/Linux-x86_64/models/old.onnx"
gone "$native/Windows-x86_64/ufeel_wrapper.pdb"
gone "$core/Old.cs"
gone "$core/Old.cs.meta"
gone "$native/Linux-x86_64/models/old.onnx.meta"
gone "$core/Empty"
grep -q '"version": "9.8.7",' "$package/package.json" || error "package.json does not name the new version"

echo "The update script works."
