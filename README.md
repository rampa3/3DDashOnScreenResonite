## Due to being low on free time, mod is on maintenance only!!! PRs accepted, releases and manifest PRs will be slow due to being low on time to do release QA.

# 3D Dash On Screen for Resonite

A [ResoniteModLoader](https://github.com/resonite-modding-group/ResoniteModLoader/) mod for [Resonite](https://resonite.com/) that replaces 2D overlay dash in Screen mode with the regular 3D one.<br>
F4 (remappable trough mod config) is now the edit mode toggle button, spawning of facets and UI in userspace is fixed to not spawn into overlay.<br>
Additionally, VR behaviour of camera controls UI and notifications are restored together with desktop tab control panel keybind (default key is N, configurable trough mod config). The mod can be disabled using mod config if needed.

## Installation
1. Install [ResoniteModLoader](https://github.com/resonite-modding-group/ResoniteModLoader/).
1. Place [3DDashOnScreenResonite.dll](https://github.com/rampa3/3DDashOnScreenResonite/releases/latest/download/3DDashOnScreenResonite.dll) into your `rml_mods` folder. This folder should be at `C:\Program Files (x86)\Steam\steamapps\common\Resonite\rml_mods` for a default install. You can create it if it's missing, or if you launch the game once with ResoniteModLoader installed it will create the folder for you.
1. Start the game. If everything is working, your 2D dash will be replaced with the regular 3D one, when using Screen mode.

## Credits
- [rampa3](https://github.com/rampa3) - original idea and research
- [eia485](https://github.com/eia485) - added cursor parking lot and helped fix errors
- [art0007i](https://github.com/art0007i) - wrote a couple of transpilers
- [NepuShiro](https://github.com/NepuShiro) - helped fixing errors
- [989onan](https://github.com/989onan) - added ability to toggle mod without restarting Resonite
