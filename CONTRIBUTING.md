# Contributing

> [<- Back to README](README.md)

Bug fixes, tests and documentation are welcome. For a new feature or a change of the public API, open an issue first so we can agree on it.

`Runtime/Core` and the native library come from [ufeel](https://github.com/UFeel-dev/ufeel). Change them there, the next update would overwrite an edit made here.

## What is where

| Path | Content |
| --- | --- |
| `Runtime/UFeelAPI.cs` | Unity host. It starts the session, loads the saved calibrations, evaluates the rules in `Update` and disposes on quit |
| `Runtime/Facades/` | `UFeelAPI.Emotion`, `.EyeTracking` and the others, which read the snapshot of the frame and keep the features in use running |
| `Runtime/CameraFeed/` | Camera frames for `UFeelAPI.CameraFeed` |
| `Runtime/Core/` | C# adapter of ufeel |
| `Runtime/Plugins/` | Native library, models and licenses of each platform |
| `Editor/` | Plugin import settings, the copy of the models in player builds, and the check of `UFEEL_VERSION` |

## Test your change

```sh
Tests~/run.sh           # the package without Unity
Tests~/update-ufeel.sh  # the update script, with a made-up release
```

They need Linux, the .NET SDK 8 or later, and `zip`. No Unity license, camera or microphone is used. [UnityEngine.cs](Tests~/UFeel/UnityEngine.cs) stands in for the few engine classes the package calls, a picture of a face and one of a hand replace the camera, and UDP port 9999 must be free for the watch test.

The tests do not cover the scripts in `Editor/`. After changing one, build a player from a Unity project.

Add a test for every bug you fix and every feature you add.

## Send it

1. Fork the repository and create a branch from `main`.
2. Keep each commit to one change, and follow [Conventional Commits](https://www.conventionalcommits.org/), such as `fix: stop the camera when the consent is withdrawn`.
3. Update the [API reference](Runtime/API.md) and `Unreleased` in the [changelog](CHANGELOG.md) when users will notice the change.
4. Open a pull request that says what changed and why.

Your contribution is licensed under [Apache 2.0](LICENSE.md), like the rest of the package.
