# UFeel for Unity

[![Discord](https://img.shields.io/discord/1461581735631523900.svg)](https://discord.gg/TxYTDXMJkM)
[![License](https://img.shields.io/badge/License-Apache%202.0-blue.svg)](LICENSE.md)
![Unity](https://img.shields.io/badge/Unity-%23000000.svg?logo=unity&logoColor=white)
![Linux](https://img.shields.io/badge/Linux-FCC624?logo=linux&logoColor=black)
![Windows](https://img.shields.io/badge/Windows-0078D6?logo=windows&logoColor=white)

Lets a Unity game read the player's emotions, gaze, hands, body, face, voice and heart rate, with the [UFeel](https://github.com/UFeel-dev/ufeel) library. Everything is computed on the player's computer.

Needs Unity 6 (6000.0), Linux x86_64 or Windows x86_64, and Git LFS (native library and models).

## Install

As a submodule of your project, in the folder named after the package:

```sh
git submodule add https://github.com/UFeel-dev/ufeel-unity.git Packages/com.ufcorp.ufeel
```

Clone a project that uses it with `git clone --recurse-submodules`, or run `git submodule update --init` after cloning.

Or in the Package Manager, **Add package from git URL** with `https://github.com/UFeel-dev/ufeel-unity.git`.

## Use

UFeel opens no camera or microphone before the player agrees. Ask them first, then read what you need:

```csharp
using UFeel;

UFeelAPI.Consent.Give(); // once the player agreed, saved for the next starts

if (UFeelAPI.Emotion.Dominant == EmotionType.Happy)
    OpenTheDoor();
```

Scripts need an [assembly definition](https://docs.unity3d.com/6000.0/Documentation/Manual/cus-asmdef.html) with references to `UFeel` and `UFeel.Core`.

Every feature is in the [API reference](Runtime/API.md). Pin the ufeel version your game is written for with [`UFeelAPI.RequireVersion`](Runtime/API.md#version).

## Update the native library

The package is pinned to the ufeel version in `UFEEL_VERSION`. Set the new version there, then run:

```sh
Tools~/update-ufeel.sh
```

The script downloads `ufeel-v<VERSION>-adapter-csharp-x86_64.zip` from the [ufeel releases](https://github.com/UFeel-dev/ufeel/releases), checks it against the `SHA256SUMS` of the release, and replaces `Runtime/Plugins/`, `Runtime/Core` and the version in `package.json`. It needs `curl`, `unzip`, `sha256sum` and `rsync`. To try a release before it is published, put its archives in a `v<VERSION>/` folder and set `UFEEL_RELEASES_URL` to the folder that contains it, such as `file:///path/to/releases`.

Open the project in Unity once afterwards and commit the `.meta` files it creates for new files.

## Contribute

See [Contributing](CONTRIBUTING.md) to run the tests and send a change, the [changelog](CHANGELOG.md), and [Security](SECURITY.md) to report a vulnerability.

## License

[Apache 2.0](LICENSE.md). The native library and its dependencies come with their licenses in `Runtime/Plugins/Linux-x86_64` and `Runtime/Plugins/Windows-x86_64`. The emotion model is for non-commercial use only.
