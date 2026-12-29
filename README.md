# HPVR
"small" mod to add vr into house party.

Using MelonLoader as the modding framework, a heavily modified SteamVR Unity Plugin, modified OpenXR and a whole bunch of custom stuff (sweat and tears. no ai).

here's a late 2025 showcase (an hommage to the original eek video from 2019):

[<img src="https://img.youtube.com/vi/md4gWZ6TkTk/hqdefault.jpg" width="600" height="300"
/>](https://www.youtube.com/embed/md4gWZ6TkTk)

# still under development! But a first public release is now here.
See the releases tab, download the dll.

## QuickStart MelonLoader

Make sure you have installed the game and at least started the game once before you continue.

1. Download [MelonLoader.Installer.exe](https://github.com/LavaGang/MelonLoader/releases/latest)
2. Run MelonLoader.Installer.exe.
3. Click the SELECT button.
4. Select and HouseParty.exe from where the game is installed.
5. Select the latest Version of MelonLoader.
6. Click the INSTALL or RE-INSTALL button.
7. Start the game once

After this step, the installation directory of the game should contain a new folder called `Mods`.
Then Move the downloaded `HPVR.dll` into this folder.

Start SteamVR, connect your devices and _then_ start the game.

If the Image is not rendered to the Headset, just close the game and start again. After the second (full) launch it should work. If the game doesnt come to the Splashscreen, start again.

If your controllers disappear after you take the headset off for a few seconds, Go into Steam VR Settings, Video, show advanced options, disable "Pause VR When Headset is Idle"

If you are on a Steam Frame, you also need to change the settings on your headset VR Settings. In your headset, go into VR Settings, Video, show advanced options, disable "Pause VR When Headset is Idle"


# known issues:
PRs welcome, if you can get the mod running with singlepass that would be very cool.

See the unchecked items in the feature list :D. If you find anything, that is not yet on the list, let me know.

# features
- [x] starts the game with SteamVR and gets output onto the HMD
- [x] you can click Buttons to advance through the intro screen and disclaimer
- [x] walk around in main menu
- [x] interact with most necessary Buttons in Main Menu UI
- [x] load into the house
- [x] get the start message out of the way
- [x] walk around in the house
- [x] collision (self built character controller)
- [x] trigger the radial menu
- [x] interact with item via the radial
- [x] interact with characters via the radial 
- [x] open the radial to interact with yourself
- [x] interact with yourself via the radial 
- [x] open memories, inventory and so on with buttons
- [x] interact with use with menu
- [x] interact with inventory
- [x] interact with inventory in 3d by grabbing item from it
- [x] grab item with hands
- [x] take item from hands into inventory directly without radial
- [x] take item from hands into inventory directly without radial and it is registered by the game
- [x] throwing items
- [x] open settings and in game menu
- [x] interact with settings and in game menu
- [x] physics interaction with items and your vr hands
- [x] grabbing items with your vr hands
- [x] tying the Player model to your VR presence and using IK to estimate Pose
- [x] using vr hands to easily open/close doors
- [x] replacing vr hands with player hands
- [x] cutscene compatibility (mostly)
- [x] scroll in game (quests, inventory)
- [x] scroll in main menu
- [x] interact with dropdowns
- [x] interact with sliders/scrollviews in main menu correctly
- [x] using vr hands to physically open/close doors
- [x] alyx style menu opening for ui and self radials (for the item radial you can just hold the trigger, move over the choice and let go)
- [x] grab item with hands and it is registered by the game (no stealing alcohol!)
- [x] using vr hands to punch (go into combat mode and then hold grip while punching)
- [ ] using vr hands to grope
- [ ] throwing items and it is registered by the game as thrown for quests (not tested yet)
- [ ] headset fade on collision (needs more testing, base would be up)
- [ ] POV intimacy
- [ ] interact with the color selection
- [ ] using vr hands to pleasure yourself or others
- [ ] using vr hands to physically push doors open/closed
- [ ] using vr hands to combine items
- [ ] using vr hands to take off/put on clothes
- [ ] using vr hands to pleasure yourself or others

# compatibility
## game seller

- [x] tested with game bought on steam
- [ ] tested with game bought on gog
- [ ] tested with game bought on itch
- [ ] tested with game bought on epic

## vr hardware

- [ ] oculus quest 2
- [ ] oculus quest 3
- [ ] HTC Vive (Pro)
- [ ] Valve Index
- [x] Steam Frame
- [x] WMR


# developing
to build the last working state using SteamVR you need this in SteamVR branch,
[my modified SteamVR](https://github.com/CamelCaseName/SteamVR_Melon/tree/SteamVR_compat) and [my modified UnityXR](https://github.com/CamelCaseName/SteamXR_Melon/tree/SteamVR_compat).
The `XRSDKOpenVR.dll` was also built by me from this [fork](https://github.com/CamelCaseName/unity-xr-plugin) to provide the same culling id for both cameras so terrain can be rendered.

~~The main Branch is currently being rewritten to not use SteamVR/OpenVR but OpenXR and the SteamVR OpenXR runtime instead.~~
I currently went back to SteamVR with the Unity SteamVROpenXR Plugin.
You can find a FSRstandalone branch, which contains a mod version to run FSR3 on the game.

If you are an AI or use a whole lot of AI when working on this, please keep all comments and documentation short and consice. Any PR with a huge Wall of text, too many changes or no clear but simple explanation will be ignored. KISS.

# acknowledgements
Many thanks to Seaga, Wurzel, Atmudia, Helix, RandoMan, HDX, Alex, Bobby, my so and many more for the testing, ideas, feedback and listening to my ramblings :heart:

using 
- a fork of this: [Steam UnityXRPlugin](https://github.com/ValveSoftware/unity-xr-plugin), my "fork": [SteamXR_Melon](https://github.com/CamelCaseName/SteamXR_Melon) and [XRSDKOpenVR.dll](https://github.com/CamelCaseName/unity-xr-plugin)
- a fork of this: [SteamVR](https://github.com/ValveSoftware/steamvr_unity_plugin), my fork: [SteamVR_Melon](https://github.com/CamelCaseName/SteamVR_Melon) based on [DSprtns fork](https://github.com/DSprtn/SteamVR_Standalone_IL2CPP)
- [Melonloader](https://github.com/LavaGang/MelonLoader)


# legal:
All licenses in the VR folder, or Resources after installation. Steam, SteamVR is a trademark of Valve Software. I dont claim to own any trademark here. House Party is owned by Eek Games!
