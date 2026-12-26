# HPVR
"small" mod to add vr into house party.
based on MelonLoader, modified SteamVR, modified OpenXR and a whole bunch of custom stuff.

to build the last working state using SteamVR you need this in SteamVR branch,
[my modified SteamVR](https://github.com/CamelCaseName/SteamVR_Melon/tree/SteamVR_compat) and [my modified UnityXR](https://github.com/CamelCaseName/SteamXR_Melon/tree/SteamVR_compat).

~~The main Branch is currently being rewritten to not use SteamVR/OpenVR but OpenXR and the SteamVR OpenXR runtime instead.~~
I currently went back to SteamVR with the Unity SteamVROpenXR Plugin.
You can find a FSRstandalone branch, which contains a mod version to run FSR3 on the game.

late 2025 showcase:

[<img src="https://img.youtube.com/vi/md4gWZ6TkTk/hqdefault.jpg" width="600" height="300"
/>](https://www.youtube.com/embed/md4gWZ6TkTk)
# currently still under development!.
to use it you need to clone the repo and build the mod dll yourself!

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
- [ ] scroll in main menu (in progress)
- [ ] interact with dropdowns (in progress)
- [ ] interact with sliders/scrollviews in main menu correctly (in progress)
- [ ] throwing items and it is registered by the game as thrown for quests (not tested yet)
- [ ] grab item with hands and it is registered by the game (in progress)
- [ ] using vr hands to punch (in progress)
- [ ] headset fade on collision (needs more testing, base would be up)
- [ ] POV intimacy
- [ ] interact with the color selection
- [x] using vr hands to physically open/close doors
- [ ] using vr hands to physically push doors open/closed
- [ ] using vr hands to combine items
- [ ] using vr hands to take off/put on clothes
- [ ] using vr hands to pleasure yourself or others

# compatibility
## game seller

- [x] tested with game bought on steam
- [ ] tested with game bought on gog
- [ ] tested with game bought on epic

## vr hardware

- [ ] oculus quest 2
- [ ] oculus quest 3
- [ ] HTC Vive (Pro)
- [ ] Valve Index
- [x] Steam Frame
- [x] WMR

## QuickStart MelonLoader

~~Make sure you have installed the game and at least started the game once before you continue.~~


~~1. Download [MelonLoader.Installer.exe](https://github.com/HerpDerpinstine/MelonLoader/releases/latest/download/MelonLoader.Installer.exe)
2. Run MelonLoader.Installer.exe.
3. Click the SELECT button.
4. Select and HouseParty.exe from where the game is installed.
5. Select the latest Version of MelonLoader.
6. Click the INSTALL or RE-INSTALL button.~~

~~After this the installation directory of the game should contain a new folder called `Mods`.
Then Move the downloaded `.dll` into this folder and start the game.~~

~~Connect your devices first and then start the game.~~
