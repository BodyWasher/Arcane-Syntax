# Multiplayer

In multiplayer, a spell runs on the caster's own client. The caster's machine decides what the spell hits and how
much damage it deals. Everything else on this page is about getting the results of that work to the server and to the
other players.

## Who owns what
- **The server owns creatures.** A client may change an NPC locally, but the next update from the server overwrites
  it. A client's `npc.netUpdate` is ignored.
- **Each client owns its player and its projectiles.** Vanilla syncs projectile position and the basic `ai` values.
- **Damage is already synced.** `SpellCast.Strike` goes through `Player.ApplyDamageToNPC`, which vanilla sends to the
  server. Vanilla debuffs added with `npc.AddBuff` are sent too.

So the work left for the mod is everything vanilla does not know about: its own states on creatures, direct changes to
NPCs, projectile setup and visuals.

## States: `SpellNet`
`Core/Net/SpellNet.cs` is one packet channel shared by the whole mod. A state class registers a message under its own
name in `Load`, and its public entry point sends its arguments before applying them:

```csharp
public override void Load() => SpellNet.Register(nameof(BleedingNPC), r => {
	var npc = r.ReadNpc();
	int dps = r.ReadInt32(), ticks = r.ReadInt32();
	if (npc != null)
		Apply(npc, dps, ticks);
});

public static void Apply(NPC npc, int damagePerSecond, int ticks) {
	SpellNet.Send(nameof(BleedingNPC), w => {
		w.WriteNpc(npc);
		w.Write(damagePerSecond);
		w.Write(ticks);
	});
	// ...apply the state locally
}
```

`Send` does nothing in single player. On a client it sends the message to the server. The server runs the handler,
which calls `Apply` again, and that second `Apply` forwards the message to every other client, never back to the one
that sent it. While a handler runs, `Send` on a client stays silent, so a received message is never echoed.

The result is that the state runs on every machine. The server has the real outcome, the caster sees it at once, and
the other players see the visuals that the state drives (a thrown creature's trail, the embers of a burning one).

Anything that needs the cast, such as damage on landing, happens only where the cast exists. State classes keep a
`SpellCast` reference that is null on every machine except the caster's, and check it before striking.

## Direct NPC changes: `NpcSync`
Moving an NPC (Swap) or healing one goes through `NpcSync.Place` and `NpcSync.Heal`. The caster applies the change at
once for a smooth look; the server applies it and sends the NPC to everyone.

## Projectiles
Vanilla sends a projectile's spawn packet the moment it is created, before the mod has set its colour, size or other
data. Two rules follow:

1. Extra data goes through `SendExtraAI` and `ReceiveExtraAI`.
2. After setting a projectile up, the owner calls `SpellNet.SyncProjectile(projectile)` to send the full state again.

Without this, other players see plain grey bolts, wrong speeds and projectiles flying in from the world origin.

## Visuals: `FxMirror`
Effects contain no network code for their particles. Instead, `Core/Net/FxMirror.cs` records them. While an effect is
being applied (`SpellHit.Apply` wraps it in `FxMirror.Record()`), every call to the particle helpers and every
positioned sound is written down on the caster's client. Once per tick the batch goes to the server, which forwards
it, and the other clients replay the same calls.

Two scopes control this:

- `FxMirror.Pause()` stops recording. Use it when the same look is already produced on every client by a synced state
  or projectile; otherwise other players would see it twice.
- `FxMirror.Mute()` is for helpers built from other helpers, so their parts are not recorded on top of the whole.

Screen effects (shake, hit frames, flashes) are personal and never mirrored.

## The book in other players' hands
Other clients do not run a player's spell, so they cannot always animate the swing. `Core/Net/SwingSync` sends the
angle, length and facing after each cast.

## Checklist for new code
- Changes a creature's state that the mod keeps itself: give the state a `SpellNet` message in its entry point.
- Moves, heals or otherwise edits an NPC directly: use `NpcSync`.
- Spawns a projectile and then changes it: send the setup with extra AI and call `SyncProjectile`.
- Draws its look from synced state: wrap the particle calls in `FxMirror.Pause()`.
- Changes tiles or liquids: use the vanilla messages (`SendTileSquare`, `sendWater`).

## Testing
Run a dedicated server and two clients on one machine. Start the server with
`-server -world <path to .wld> -port <port>`, then two clients with `-join 127.0.0.1 -port <port> -player <name>`.
Give each client its own save folder with `-tmlsavedirectory <folder>`, so the two players do not share a character
file or mod settings. Turn on the developer commands in each folder's mod config to get test dummies and spawn
control (`/as mob`, `/as nospawn`).
