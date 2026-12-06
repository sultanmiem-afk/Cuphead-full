# Mobile touch controls

This branch adds a runtime-generated touch HUD for Android/iOS builds.

## Included controls
- Left virtual stick: movement and crouch direction.
- FIRE: hold to shoot; releasing stops shooting.
- JUMP / PARRY: invokes the existing jump/parry action.
- DASH: invokes the existing dash action.
- SUPER: invokes the existing super action.

## Integration
1. Open the project in Unity 2022.3.7f1 or a compatible newer 2022.3 LTS editor.
2. In the Project window, select `Assets/Player/Player.prefab`.
3. Add the `MobileTouchControls` component to the same GameObject as `PlayerStateManager`.
4. Save the prefab.
5. Build for Android in Landscape orientation. The HUD is created only on mobile platforms.
6. Test in the Unity Editor using a touch-capable device or an Android build. Desktop keyboard/gamepad input remains unchanged.

The UI is generated at runtime, so no scene Canvas wiring is needed. An EventSystem with Input System UI module is created only if the scene does not already contain an EventSystem.

Note: this commit adds the component and integration guide; the prefab is intentionally not modified automatically. Attach the component in Unity so the serialized prefab remains easy to inspect and revert.
