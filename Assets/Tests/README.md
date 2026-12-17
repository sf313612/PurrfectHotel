# Tests

Property-based tests were dropped by user decision. There is no FsCheck/CsCheck dependency.
The `*` property tasks in the spec are intentionally unimplemented. Only example-based
EditMode and PlayMode tests exist.

## Manual verification checklist

Nothing below has been run yet (the code was written without a Unity editor).

1. **Compile**: open the project in Unity 6000.6. The Console must show no errors.
2. **Generate the scene**: menu `PurrfectHotel > Generate Separate Prototype Scene`.
   - Creates `Assets/Scenes/GeneratedPrototypeRoom*.unity`, `Assets/Data/*` and `Assets/Prefabs/Cat_*.prefab`.
   - The Console must show no "Missing asset" errors and no hiding-spot count error (5 spots expected).
   - `PrototypeRoom.unity` is never overwritten.
3. **Run tests**: `Window > General > Test Runner`, run EditMode, then PlayMode. All must pass.
4. **Play Days 1-5**: open the generated scene and press Play.
   - New Game, confirm the tutorial, press "Start Day 1".
   - Day 1: all three needs, quicker check-ins and pickups, no hiding. Days 2–5: cats hide ("Cat is hiding!"), find them with E or click.
   - Check each day: cats check in with a toast, owner arrives, hand over at the Reception, results screen shows stars and coins. Day 5 (4 cats) ends on the final screen.
   - Esc pauses everything (needs, day timer, movement); Resume continues.
5. **Save / Continue**: finish Day 2, choose Exit to Menu, press Play again. Continue must be enabled and start Day 3 without the tutorial. Check that the volume setting persists. Save file: `purrfect-save.json` in `Application.persistentDataPath`. A corrupted file must leave Continue disabled with only a Console warning.
6. **Performance**: with 4 cats active (Day 5), the game should hold about 60 fps.
