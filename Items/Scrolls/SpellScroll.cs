using System.Collections.Generic;
using System.IO;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneSyntax.Items.Scrolls
{
	/// <summary>
	/// Spell scroll: one use casts the chain written in it once (held forms: a burst, <see
	/// cref="ScrollBurstPlayer"/>) and consumes the scroll. Anyone can use it, without a book or learned glyphs (a gift
	/// for a teammate). It stores the chain, name and limits of the book it was written with: tier (item class), power,
	/// crit, slots (book +4). Mana is half the chain price after the tier discount. Only identical scrolls stack. The
	/// tier follows the scribe's book: the Apprentice book writes a tier II scroll (each tier has its own class:
	/// picture and rarity).
	/// </summary>
	public abstract class SpellScroll : ModItem
	{
		public abstract int Tier { get; }

		public override string Texture => "ArcaneSyntax/Items/Scrolls/ScrollTier" + Tier;

		Spell spell = new();
		float power = 1f;
		int crit;
		int slots;

		// assembled spell: rebuilt when the chain changes
		CompiledSpell compiled;
		int compiledVersion = -1;

		public BookLimits Limits => new(Tier, slots, 1, power, crit);

		public static int TypeFor(int tier) => tier switch {
			<= 1 => ModContent.ItemType<SpellScrollI>(),
			2 => ModContent.ItemType<SpellScrollII>(),
			3 => ModContent.ItemType<SpellScrollIII>(),
			4 => ModContent.ItemType<SpellScrollIV>(),
			_ => ModContent.ItemType<SpellScrollV>(),
		};

		/// <summary>
		/// Write the spell and the scroll's limits (scribe's book -> <see cref="BookLimits.ForScroll"/>).
		/// </summary>
		public void Inscribe(Spell source, BookLimits scroll) {
			spell = Copy(source);
			power = scroll.Power;
			crit = scroll.Crit;
			slots = scroll.Slots;
			compiledVersion = -1;
			ApplyName();
		}

		static Spell Copy(Spell source) {
			var copy = Spell.Load(source.Save());
			return copy;
		}

		void ApplyName() {
			if (spell.Name.Length > 0)
				Item.SetNameOverride(spell.Name);
			else
				Item.ClearNameOverride();
		}

		CompiledSpell Compiled {
			get {
				if (compiledVersion != spell.Version) {
					var chain = spell.Resolve();
					var check = SpellRules.Check(chain, Limits, null, complete: true);
					compiled = check.Ok ? CompiledSpell.From(chain) : null;
					compiledVersion = spell.Version;
				}
				return compiled;
			}
		}

		public int ManaFor(CompiledSpell s) {
			if (s == null || s.ManaCost <= 0)
				return 0;
			float factor = (1f - BookLimits.ManaDiscountFor(Tier)) * BookLimits.ScrollManaFactor;
			return System.Math.Max(1, (int)System.Math.Round(s.ManaCost * factor));
		}

		public override void SetStaticDefaults() => Item.ResearchUnlockCount = 1;

		public override void SetDefaults() {
			Item.width = 30;
			Item.height = 24;
			Item.maxStack = 9999;
			Item.consumable = true;
			Item.useStyle = ItemUseStyleID.Shoot;
			Item.useTime = 20;
			Item.useAnimation = 20;
			Item.autoReuse = true;   // holding casts repeatedly like the book; the player consumes the stack
			Item.noMelee = true;
			Item.DamageType = DamageClass.Magic;
			// any projectile so that Shoot is called; the projectile itself is not fired (like the book)
			Item.shoot = ProjectileID.PurificationPowder;
			Item.shootSpeed = 10f;
			Item.UseSound = SoundID.Item8;
			Item.rare = Tier switch { 1 => ItemRarityID.Blue, 2 => ItemRarityID.Orange, 3 => ItemRarityID.Pink, 4 => ItemRarityID.Yellow, _ => ItemRarityID.Red };
			Item.value = Item.sellPrice(silver: 10 * Tier);
		}

		public override ModItem Clone(Item newEntity) {
			var clone = (SpellScroll)base.Clone(newEntity);
			clone.spell = Copy(spell);
			clone.compiled = null;
			clone.compiledVersion = -1;
			return clone;
		}

		/// <summary>Identical: the same chain, name and limits.</summary>
		bool Same(SpellScroll other) {
			if (other == null || other.Type != Type || other.spell.Name != spell.Name || other.power != power
				|| other.crit != crit || other.slots != slots || other.spell.Glyphs.Count != spell.Glyphs.Count)
				return false;
			for (int i = 0; i < spell.Glyphs.Count; i++)
				if (other.spell.Glyphs[i] != spell.Glyphs[i])
					return false;
			return true;
		}

		public override bool CanStack(Item source) => Same(source.ModItem as SpellScroll);

		public override bool CanStackInWorld(Item source) => Same(source.ModItem as SpellScroll);

		public override void HoldItem(Player player) {
			var s = Compiled;
			Item.mana = ManaFor(s);
			int time = s?.UseTimeFor(BookLimits.FreeWeightFor(Tier)) ?? 20;
			int burst = s?.Form.ScrollBurst ?? 0;
			// burst: one scroll holds the hand for the whole burst, the next one after it
			Item.useTime = Item.useAnimation = System.Math.Max(2, burst > 0 ? burst : time);
		}

		public override bool CanUseItem(Player player) {
			if (player.GetModPlayer<SpellbookPlayer>().EditorOpen)
				return false;
			var s = Compiled;
			if (s == null)
				return false;
			if (player.whoAmI != Main.myPlayer)
				return true;
			return s.Form.CanCast(new SpellCast(player, s, Limits, player.GetSource_ItemUse(Item), Main.MouseWorld));
		}

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
			var s = Compiled;
			if (s != null) {
				using (Core.Net.FxMirror.Record())
					s.Form.Launch(new SpellCast(player, s, Limits, source, Main.MouseWorld));
				if (s.Form.ScrollBurst > 0)
					player.GetModPlayer<ScrollBurstPlayer>().Start(s, Limits, source, ManaFor(s),
						s.UseTimeFor(BookLimits.FreeWeightFor(Tier)), s.Form.ScrollBurst);
			}
			Core.Net.SwingSync.Send(player);   // the scroll in hand for the other players, like the book
			return false;
		}

		public override void ModifyTooltips(List<TooltipLine> tooltips) {
			string L(string key, params object[] args) => Language.GetTextValue("Mods.ArcaneSyntax.Scroll." + key, args);
			tooltips.RemoveAll(t => t.Mod == "Terraria" && t.Name is "Damage" or "Speed" or "Knockback" or "CritChance" or "UseMana");
			tooltips.Add(new TooltipLine(Mod, "ScrollTier", L("Tier", Roman(Tier), power)) { OverrideColor = new Color(255, 214, 140) });
			if (spell.IsEmpty) {
				tooltips.Add(new TooltipLine(Mod, "ScrollEmpty", L("Empty")) { OverrideColor = new Color(190, 190, 190) });
				return;
			}
			var parts = new List<string>();
			foreach (var g in spell.Resolve())
				parts.Add(g?.DisplayName.Value ?? "?");
			tooltips.Add(new TooltipLine(Mod, "ScrollChain", string.Join(" → ", parts)));
			var s = Compiled;
			if (s != null)
				tooltips.Add(new TooltipLine(Mod, "ScrollMana", L("Mana", ManaFor(s))));
			else
				tooltips.Add(new TooltipLine(Mod, "ScrollBroken", L("Broken")) { OverrideColor = new Color(230, 110, 90) });
			tooltips.Add(new TooltipLine(Mod, "ScrollUse", L("Use")));
		}

		static string Roman(int n) => n switch { 1 => "I", 2 => "II", 3 => "III", 4 => "IV", 5 => "V", _ => n.ToString() };

		public override void SaveData(TagCompound tag) {
			tag["spell"] = spell.Save();
			tag["power"] = power;
			tag["crit"] = crit;
			tag["slots"] = slots;
		}

		public override void LoadData(TagCompound tag) {
			spell = tag.ContainsKey("spell") ? Spell.Load(tag.GetCompound("spell")) : new Spell();
			power = tag.ContainsKey("power") ? tag.GetFloat("power") : 1f;
			crit = tag.GetInt("crit");
			slots = tag.GetInt("slots");
			compiledVersion = -1;
			ApplyName();
		}

		public override void NetSend(BinaryWriter writer) {
			writer.Write(spell.Name);
			writer.Write((byte)spell.Glyphs.Count);
			foreach (var g in spell.Glyphs)
				writer.Write(g);
			writer.Write(power);
			writer.Write((byte)crit);
			writer.Write((byte)slots);
		}

		public override void NetReceive(BinaryReader reader) {
			var tag = new TagCompound { ["name"] = reader.ReadString() };
			int n = reader.ReadByte();
			var glyphs = new List<string>();
			for (int i = 0; i < n; i++)
				glyphs.Add(reader.ReadString());
			tag["glyphs"] = glyphs;
			spell = Spell.Load(tag);
			power = reader.ReadSingle();
			crit = reader.ReadByte();
			slots = reader.ReadByte();
			compiledVersion = -1;
			ApplyName();
		}
	}

	public class SpellScrollI : SpellScroll { public override int Tier => 1; }

	public class SpellScrollII : SpellScroll { public override int Tier => 2; }

	public class SpellScrollIII : SpellScroll { public override int Tier => 3; }

	public class SpellScrollIV : SpellScroll { public override int Tier => 4; }

	public class SpellScrollV : SpellScroll { public override int Tier => 5; }
}
