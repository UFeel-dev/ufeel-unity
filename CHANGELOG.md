# Changelog

> [<- Back to README](README.md)

The version of the package is the ufeel version it ships. What changed in the library is in the [ufeel changelog](https://github.com/UFeel-dev/ufeel/blob/main/CHANGELOG.md).

## Unreleased

### Added

- **Hand tracking**: `UFeelAPI.HandTracking` gives the hands, a screen pointer, pinches, swipes and gestures.
- **Body tracking**: `UFeelAPI.BodyTracking` gives the body landmarks and arm angles.
- **Face recognition**: `UFeelAPI.FaceRecognition` remembers players who ask for it, with a name and their own calibrations.
- **Emotions**: `Emotion.Current.Affect` holds the valence and arousal of the face.
- **Heart rate**: `HeartRateStatus.WrongPairingCode` when the watch app sends another code.
- **Performance**: `UFeelAPI.Performance` has a light mode for demanding games.

### Changed

- **Eye tracking**: follows every camera frame.
- **Consent**: `Withdraw` returns false when the remembered players could not be removed.
- **Camera feed**: no picture is taken while the game reads neither the feed nor a camera feature.

### Fixed

- **Player builds**: Unity now warns when the target platform is unsupported and UFeel is left out.
- **Camera feed**: withdrawing the consent removes the last camera picture.
- **Rules**: they are kept when the player withdraws the consent and gives it again.
- **Start**: a damaged watch pairing code or speech language in the saved settings is replaced instead of stopping UFeel.
- **Start**: an incomplete tracking model file is reported instead of crashing the game.
- **Start**: UFeel starts for a user whose application data folder does not exist yet.
- **Start**: an empty `--ufeel-video` uses the camera.

### Internal

- **Tests**: `Tests~/run.sh` runs the package without camera or Unity, and CI runs it on every pull request.
- **CI**: a check fails when `Runtime/Core` differs from the ufeel version in `UFEEL_VERSION`.

## [2.3.0] - 2026-12-08

### Added

- **Package**: first version in its own repository, with ufeel 2.3.0 for Linux and Windows.

[2.3.0]: https://github.com/UFeel-dev/ufeel-unity/commit/512850a1c99439dbb6e1186cb143be2543710dac
