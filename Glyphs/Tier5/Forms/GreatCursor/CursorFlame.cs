using System.Collections.Generic;
using ArcaneSyntax.Core.Visuals;
using ArcaneSyntax.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneSyntax.Glyphs.Tier5.Forms.GreatCursor
{
	/// <summary>
	/// Flame around the mouse cursor while the held book's selected spell is Great Cursor: an 8-frame sheet tinted with the
	/// spell colour; it grows brighter, bigger and faster with heat. Drawn in the layer just before the game cursor.
	/// </summary>
	public class CursorFlame : ModSystem
	{
		const string Sheet = "ArcaneSyntax/Glyphs/Tier5/Forms/GreatCursor/CursorFlame";
		const int Frame = 26, Frames = 8;
		/// <summary>Frame pixel that sits on the cursor tip.</summary>
		static readonly Vector2 Tip = new(8f, 13f);

		/// <summary>Spark rising from the cursor, in screen coordinates (not world).</summary>
		struct Ember
		{
			public Vector2 Pos, Vel;
			public float Age, Life, Size;
			public Color Color;
		}

		static readonly List<Ember> embers = new();
		static float spawnDebt;

		public override void PostUpdateEverything() {
			if (Main.dedServ)
				return;
			for (int i = embers.Count - 1; i >= 0; i--) {
				var e = embers[i];
				if (++e.Age >= e.Life) {
					embers.RemoveAt(i);
					continue;
				}
				e.Vel.X *= 0.95f;
				e.Vel.Y -= 0.05f;
				e.Pos += e.Vel;
				embers[i] = e;
			}
			var spell = Active(out int heat);
			if (spell == null)
				return;
			float k = heat / (float)GreatCursorPlayer.MaxHeat;
			float scale = 2f * Main.cursorScale * (0.85f + 0.35f * k);
			spawnDebt += 0.8f + 2.4f * k;
			while (spawnDebt >= 1f && embers.Count < 220) {
				spawnDebt -= 1f;
				var at = Main.MouseScreen + new Vector2(Main.rand.NextFloat(-5f, 11f), Main.rand.NextFloat(-9f, 7f)) * scale;
				embers.Add(new Ember {
					Pos = at,
					Vel = new Vector2(Main.rand.NextFloat(-0.6f, 0.6f), -Main.rand.NextFloat(0.8f, 2.2f) * (1f + 0.5f * k)),
					Life = Main.rand.NextFloat(22f, 46f),
					Size = Main.rand.NextFloat(1.2f, 2.6f) * (0.8f + 0.4f * k),
					Color = Main.rand.NextBool(4) ? Color.White : Color.Lerp(spell.Ink, Color.White, Main.rand.NextFloat(0.35f)),
				});
			}
		}

		public override void OnWorldUnload() => embers.Clear();

		/// <summary>The selected spell if it is Great Cursor (and its heat), else null.</summary>
		static Core.Spells.CompiledSpell Active(out int heat) {
			heat = 0;
			var player = Main.LocalPlayer;
			if (player == null || !player.active || player.dead || Main.gameMenu)
				return null;
			var books = player.GetModPlayer<SpellbookPlayer>();
			if (books.EditorOpen || books.HeldBook is not { } limits)
				return null;
			var spell = books.Compile(books.SelectedFor(limits), limits, out _);
			if (spell?.Form is not GreatCursorForm)
				return null;
			heat = player.GetModPlayer<GreatCursorPlayer>().Heat;
			return spell;
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers) {
			int index = layers.FindIndex(l => l.Name.Contains("Cursor"));
			if (index < 0)
				index = layers.Count;
			layers.Insert(index, new LegacyGameInterfaceLayer("ArcaneSyntax: Cursor Flame", () => {
				Draw();
				return true;
			}, InterfaceScaleType.None));
		}

		static void Draw() {
			// sparks keep drawing after the book is put away so they burn out
			foreach (var e in embers) {
				float u = e.Age / e.Life;
				float fade = u < 0.15f ? u / 0.15f : 1f - (u - 0.15f) / 0.85f;
				SoftGlow.Draw(e.Pos + Main.screenPosition, e.Color * fade, e.Size * 1.4f);
				SoftGlow.Draw(e.Pos + Main.screenPosition, Color.White * (0.6f * fade), e.Size * 0.5f);
			}
			var spell = Active(out int heat);
			if (spell == null)
				return;
			float k = heat / (float)GreatCursorPlayer.MaxHeat;
			int every = (int)MathHelper.Lerp(6f, 2f, k);
			int frame = (int)(Main.GameUpdateCount / (uint)every % Frames);
			float scale = 2f * Main.cursorScale * (0.85f + 0.35f * k);
			float alpha = 0.55f + 0.45f * k;
			// InkSprite draws in world space: pass the screen point as world (the interface batch has no view matrix)
			InkSprite.Draw(Sheet, Main.MouseScreen + Main.screenPosition, spell.Ink, 0f, scale, alpha, 0.25f + 0.5f * k, Tip,
				new Rectangle(frame * Frame, 0, Frame, Frame));
		}
	}
}
