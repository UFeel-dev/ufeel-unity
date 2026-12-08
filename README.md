# UFeel for Unity

Unity package `com.ufcorp.ufeel` for the [UFeel](https://github.com/UFeel-dev/ufeel) native library: emotion detection, eye tracking, speech to text and heart rate as gameplay inputs.

Needs Unity 6 (6000.0), Linux x86_64 and Git LFS (native library and models).

## Install

As a submodule of your project, in the folder named after the package:

```sh
git submodule add https://github.com/UFeel-dev/ufeel-unity.git Packages/com.ufcorp.ufeel
```

Clone a project that uses it with `git clone --recurse-submodules`, or run `git submodule update --init` after cloning.

Or in the Package Manager, **Add package from git URL** with `https://github.com/UFeel-dev/ufeel-unity.git`.

## Use

See the [API reference](Runtime/API.md).

## Update the native library

```sh
Tools~/update-ufeel.sh path/to/release
```

`path/to/release` is `package/release` of a ufeel build (`./build.sh all --adapter csharp`), or the folder where `ufeel-v<VERSION>-linux-x86_64.zip` and `ufeel-v<VERSION>-adapter-csharp.zip` are extracted. The script replaces `Runtime/Plugins/Linux-x86_64` and the C# adapter in `Runtime/Core`. Then set `version` in `package.json` to the ufeel version.

## License

[Apache 2.0](LICENSE.md). The native library and its dependencies come with their licenses in `Runtime/Plugins/Linux-x86_64`.
