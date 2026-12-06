# Mobile touch controls

This branch adds a runtime-generated touch HUD for Android/iOS builds.

## Gameplay controls
- Left virtual stick: movement and crouch direction.
- AUTO FIRE: tap once to start continuous shooting; tap again to stop.
- JUMP / PARRY: invokes the existing jump/parry action.
- DASH: invokes the existing dash action.
- SUPER: invokes the existing super action.

## Touch control settings
- Tap **CONTROL SETTINGS** at the top of the screen to open the settings panel.
- **BUTTON SIZE** changes the size of the gameplay controls.
- **TRANSPARENCY** changes their opacity.
- Tap **EDIT LAYOUT**, then drag each control to its preferred position. Tap **DONE - PLAY** when finished.
- **RESET** restores the default positions, size, and opacity.
- Positions and appearance settings are saved locally with PlayerPrefs and persist between launches.

## Integration
1. Open the project in Unity 2022.3.7f1 or a compatible newer 2022.3 LTS editor.
2. Select `Assets/Player/Player.prefab` and make sure `MobileTouchControls` is attached to the same GameObject as `PlayerStateManager`.
3. Build for Android in Landscape orientation.
4. Test on an Android device. The HUD is created only on mobile platforms; desktop keyboard/gamepad input remains unchanged.

The UI is generated at runtime, so no scene Canvas wiring is needed. An EventSystem with Input System UI module is created only if the scene does not already contain an EventSystem.

Note: GitHub source updates do not produce an APK. The project still needs to be opened and tested in a compatible Unity Editor before an Android build can be verified.
