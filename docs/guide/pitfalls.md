# Pitfalls

Traps in tModLoader and Terraria that this project has already fallen into. Each one cost real debugging time.

## Loading
- **Duplicate type names.** Every `ModType` class name must be unique across the mod, nested classes included. Two
  nested `ModSystem` classes both named `Loader` in different files stop the mod from loading.
- **Folder names.** A folder named like a Terraria type (`Projectile`, `Item`, `NPC`) makes tModLoader fail with
  `CommonCollisionName`.
- **Hjson values.** A value that starts with `"` has to be quoted as a whole. `Key: "{0}" can only…` is read as the
  string `{0}` followed by garbage. A value that starts with `{` (a placeholder such as `{0}`) must be quoted too,
  because unquoted Hjson reads it as an object. `dotnet build` does not catch either case; the mod fails only when the
  game loads it.
- **Building while the game runs.** `dotnet build` reports TML003 and does not write the `.tmod` while tModLoader is
  open. The code still compiles. Check for `error CS` lines to see whether it does.

## Fields and data
- **Shared collections.** A collection field with an initializer (`List<int> hits = new();`) in a `ModProjectile` or
  `ModNPC` is shared by every instance, because tModLoader clones the template shallowly. Create collections in your
  own setup method or in `AI`.
- **`ai[]` is a float.** Storing a packed colour (32 bits) there loses the low byte. Store 24-bit RGB, which a float
  holds exactly.
- **Runaway counters.** A counter that is packed together with other values (a swing index next to a Radius level)
  must wrap or be clamped, or it eventually spills into its neighbour.

## Drawing
- **Vanilla dust drops particles.** Once half of `Main.maxDustToDraw` is in use, `Dust.NewDust` refuses new dust at
  random, and the graphics quality setting lowers that limit further. Draw important particles yourself.
- **Thin lines in the pixel layer vanish.** Anything under about 2 px wide disappears when the layer is halved.
- **Raw triangles during player drawing.** Drawing primitives from inside the player draw (a held projectile) crashed
  the game. Draw them from a projectile or world layer instead.
- **Retro lighting** has no screen filters, so shader screen effects do nothing there.

## Gameplay
- **Piggy bank opened from code.** Setting `player.chest = -2` closes again at once unless a piggy bank tile or a
  tracked flying piggy bank is nearby. The Piggy Bank effect spawns the flying one and registers it.
- **Unassigned mod keys.** A player with an old control profile can have no key bound to a mod key.
  `GetAssignedKeys()` is then empty and `JustPressed` never fires. Read the default key yourself as a fallback.
- **Key conflicts.** `C` opens the Journey mode menu, which is why the editor uses `X`.
- **Non-friendly projectiles cut nothing.** Vanilla cuts grass, vines and cobwebs only for friendly projectiles. Spell
  projectiles are not friendly (they deal damage themselves), so each form calls `PlantCutter` on its path.
- **Timers on tiles.** A timer that removes a temporary tile must check it is still its own placement: the player can
  break it and place a real tile of the same type there. `TemporaryTiles` keeps a placement id per cell.
- **Shaders in someone else's batch.** A dye or shader needs a batch the mod begins itself. The pylon crystal is drawn
  after the tiles in its own batch; the map draws in a vanilla batch, so the map icon is coloured on the CPU instead.

## Multiplayer
- **Client changes to NPCs are overwritten.** The server owns NPCs. See the [multiplayer page](multiplayer.md).
- **Projectile setup after spawn is lost.** The spawn packet leaves before the setup. Send the setup in extra AI and
  sync the projectile again.
- **Echoed packets.** A handler that calls a method which sends again creates an endless loop. `SpellNet` stays silent
  on a client while it handles a message, and the server never sends a message back to its sender.
