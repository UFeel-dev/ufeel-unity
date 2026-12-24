# UFeel for Unity

Unity package `com.ufcorp.ufeel` for the [UFeel](https://github.com/UFeel-dev/ufeel) native library: emotion detection, eye tracking, hand tracking, body tracking, face recognition, speech to text and heart rate as gameplay inputs.

Needs Unity 6 (6000.0), Linux x86_64 or Windows x86_64, and Git LFS (native library and models).

## Install

As a submodule of your project, in the folder named after the package:

```sh
git submodule add https://github.com/UFeel-dev/ufeel-unity.git Packages/com.ufcorp.ufeel
```

Clone a project that uses it with `git clone --recurse-submodules`, or run `git submodule update --init` after cloning.

Or in the Package Manager, **Add package from git URL** with `https://github.com/UFeel-dev/ufeel-unity.git`.

## Use

See the [API reference](Runtime/API.md). Pin the ufeel version of your game with `UFeelAPI.RequireVersion` (see [Version](Runtime/API.md#version)).

## Update the native library

The package is pinned to the ufeel version in `UFEEL_VERSION`. Set the new version there, then run:

```sh
Tools~/update-ufeel.sh
```

The script downloads `ufeel-v<VERSION>-adapter-csharp-x86_64.zip` from the [ufeel releases](https://github.com/UFeel-dev/ufeel/releases), checks it against the release `SHA256SUMS`, replaces `Runtime/Plugins/Linux-x86_64`, `Runtime/Plugins/Windows-x86_64` and the C# adapter in `Runtime/Core`, and sets `version` in `package.json`. It needs `curl`, `unzip`, `sha256sum` and `rsync`. `UFEEL_RELEASES_URL` replaces the download URL, for example `file:///path/to/archives` with the archives of a release dry run in `v<VERSION>/`.

Open the project in Unity once afterwards and commit the `.meta` files it creates for new files.

## License

[Apache 2.0](LICENSE.md). The native library and its dependencies come with their licenses in `Runtime/Plugins/Linux-x86_64` and `Runtime/Plugins/Windows-x86_64`. The emotion model is for non-commercial use only.
