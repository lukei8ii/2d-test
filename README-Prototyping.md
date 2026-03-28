Treasure Train — Quick Prototype Instructions

1) Open this project in Unity. Let the editor compile scripts.

2) In the Unity menu bar, open: Treasure Train -> Create Prototype Scene
   - This will create `Assets/Scenes/Prototype.unity` with a graybox player, a train placeholder, and a camera that follows the player.

3) Open `Assets/Scenes/Prototype.unity`, press Play.
   - Controls (prototype):
     - Gamepad: left thumbstick to move + aim (left stick controls both movement and facing)
     - Keyboard: `WASD` or arrow keys will also work via Unity's default Input axes

4) Next iteration suggestions:
   - Add item pickup/drop and train-slot interactions.
   - Add simple enemy prefab and room prefabs to flesh out a procedural zone.
   - Swap to the Unity Input System later for more robust controller mapping.

Notes
- The prototype uses a gray 32x32 pixel sprite generated into `Assets/Generated`.
- No animations are included; visual polish is intentionally minimal for quick iteration.
