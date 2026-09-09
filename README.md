# DirectInput for NWH Vehicle Physics 2

Windows x64 DirectInput and force-feedback libraries for NWH Vehicle Physics 2 (NVP2).
This package provides the native DLL, C# API, and Unity Input System device support.
The vehicle integration, input manager, prefabs, and demo scene are supplied by NVP2's
**Direct Input FFB Sample**.

## Installation

Use Unity 2021.3 or newer on Windows with a Windows 64-bit build target. NVP2 has its
own Unity version requirements. Git must be installed and available on your PATH.

1. Open **Window > Package Manager**.
2. Select **+ > Add package from git URL** (or **Install package from git URL**).
3. Enter:

   ```text
   https://github.com/arescec/Unity-DirectInput-NVP2.git#v1.2.1
   ```

4. Install the package and restart Unity so it loads the native DLL.
5. Enable **Input System Package (New)** or **Both** under **Player > Active Input Handling**.

The package declares its Input System dependency. The release tag pins the package
version; updating to a later release requires changing the tag in Package Manager.

## NVP2 setup

With NWH Vehicle Physics 2 14.3 or newer installed, select **NWH Vehicle Physics 2**
in Package Manager and import **Direct Input FFB Sample** from its **Samples** section.
Open `Scenes/NVP2 FFB Demo.unity` inside the imported sample.

The sample includes the vehicle, driving area, camera, `DIInputManager`,
`FFBInputProvider`, and `FFBVehicleSettings`. Follow NVP2's **FFB Input Provider
(Steering Wheel Support)** manual to map the pedals and shifter and configure wheel
rotation, peak torque, and force direction.

This repository contains no sample scenes, prefabs, `.unitypackage` demos, or
standalone device-explorer application. When upgrading an existing project, remove
previously imported DirectInput demos, including the retired NVP2 v13 FFB sample,
before importing the current NVP2 sample to avoid duplicate integration scripts.

## Library contents

- `Runtime/DirectInputManager.cs`: device discovery, state polling, force effects,
  and external force-writer ownership through `DIManager`.
- `Runtime/Plugins/VirtualInputSystemDevice.cs`: DirectInput devices exposed through
  Unity's Input System.
- `Runtime/Plugins/DLL/DirectInputForceFeedback.dll`: Windows x64 native library.
- `src~/DirectInputForceFeedback~`: native C++ source and Visual Studio solution.
- `Tests/Editor`: managed lifecycle and hot-plug regression tests.

Version 1.2.1 includes the 1.2.0 fixes required by NVP2: external force-writer leases,
serialized native operations, deferred teardown, main-thread hot-plug dispatch,
and corrected native interop layouts. It removes the remaining upstream demos and
their UI dependencies.

## Building the native library

Open `src~/DirectInputForceFeedback~/DirectInputForceFeedback.sln` in Visual Studio
with the v143 C++ toolset and Windows SDK installed. Build **Release | x64**.
The build copies the DLL to `Runtime/Plugins/DLL`. Restart Unity after replacing it.
The Windows x64 player needs the Microsoft Visual C++ runtime used by that build.

## License and credits

This fork builds on [imDanoush/Unity-DirectInput](https://github.com/imDanoush/Unity-DirectInput)
and the original work by MrTimcakes. The DirectInput library is licensed under
[LGPL-3.0](LICENSE). NWH Vehicle Physics 2 is distributed separately under its own license.
