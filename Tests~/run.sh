#!/usr/bin/env bash

# * runs the package without Unity, camera, microphone or display

set -euo pipefail

error() { printf 'error: %s\n' "$*" >&2; exit 1; }

tests_dir="$(realpath "$(dirname "$0")")"
package_dir="$(dirname "$tests_dir")"
native_dir="$package_dir/Runtime/Plugins/Linux-x86_64"
command -v dotnet >/dev/null || error "dotnet is required"
[[ "$(head -c 7 "$native_dir/libufeel_wrapper.so")" != version ]] ||
    error "the native library is a Git LFS pointer, run git lfs pull"

work="$(mktemp -d)"
trap 'rm -rf "$work"' EXIT
mkdir -p "$work/StreamingAssets"
ln -s "$native_dir" "$work/StreamingAssets/UFeel"
cp "$tests_dir/face.jpg" "$work/face_000.jpg"
cp "$tests_dir/hand_000.jpg" "$work/"

dotnet build "$tests_dir/UFeel.Tests" --nologo -v quiet -o "$work/bin"

failed=0
run_suite()
{
    local suite="$1" video="$2" status=0
    shift 2
    XDG_DATA_HOME="$work/$suite" \
        PULSE_SERVER=unix:/nonexistent/pulse \
        DBUS_SYSTEM_BUS_ADDRESS=unix:path=/nonexistent/bus \
        ALSA_CONFIG_PATH=/nonexistent/alsa.conf \
        UFEEL_PACKAGE="$package_dir" \
        UFEEL_STREAMING_ASSETS="$work/StreamingAssets" \
        UFEEL_FIXTURES="$work" \
        UFEEL_VIDEO="$video" \
        timeout 300 dotnet "$work/bin/UFeel.Tests.dll" "$suite" "$@" >"$work/$suite.log" 2>&1 || status=$?
    if ((status != 0)); then
        failed=1
        cat "$work/$suite.log"
        printf '%s exited with %d\n' "$suite" "$status"
    else
        grep -aE "^\[pass\]|passed, " "$work/$suite.log"
    fi
}

run_suite Fixtures ""
run_suite FirstRun "$work/moving_%03d.ppm"
run_suite DamagedPreferences "$work/hand_%03d.jpg"
run_suite BrokenVideo "$work/missing.avi"
run_suite BlankVideo "" --ufeel-video=

((failed == 0)) || error "some tests failed"
