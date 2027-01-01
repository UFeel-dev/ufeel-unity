# Test pictures

| File | Origin |
| --- | --- |
| `face.jpg` | Portrait of Eileen Collins by NASA (GPN-2000-001177), in the public domain. Neither endorses this project. |
| `hand_000.jpg` | "Hand Palm" by Toa Heftiba on [StockSnap](https://stocksnap.io/photo/hand-palm-Y8KRPWD8ZO), resized, CC0 1.0. |

They only replace the camera in the tests and are not part of a game built with UFeel.

## Player build regression test

Use an empty scene in a Unity project with UFeel installed. Clear the Console before each build.

1. Build for WebGL. The build should succeed with one UFeel warning naming WebGL and the supported Linux and Windows x86_64 targets. Check that `StreamingAssets/UFeel` is absent from the output.
2. Build for Windows x86_64 or Linux x86_64 in a separate folder. The build should succeed without that warning. Check that `StreamingAssets/UFeel/models` and `StreamingAssets/UFeel/licenses` are present in the player's data directory.
