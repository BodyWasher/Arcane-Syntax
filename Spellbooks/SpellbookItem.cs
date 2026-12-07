using System.Collections.Generic;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.DataStructures;
using Terraria.ID;
using Terraria.Localization;
using Terraria.ModLoader;

namespace ArcaneSyntax.Spellbooks
{
	/// <summary>
	/// The shared spell book. The book's tier limits the glyph tier, the chain length and the number of spells. LMB
	/// casts the selected spell (mana = sum of the glyphs), RMB in the inventory opens the editor.
	/// </summary>
	public abstract class SpellbookItem : ModItem
	{
		public abstract int Tier { get; }
		public abstract int Slots { get; }
		public abstract int Pages { get; }

		/// <summary>Book power: the damage multiplier of effects (tier 1 = x1).</summary>
		public abstract float Power { get; }

		/// <summary>The book without a Seal (with a prefix: damage -> power, crit).</summary>
		public BookLimits Limits => new(Tier, Slots, Pages, Power * Prefix.Damage, Prefix.Crit);

		/// <summary>The book for this character: with the Seal of its tier, +1 slot and power x1.25.</summary>
		public BookLimits LimitsFor(Player player) => player.GetModPlayer<BookSealPlayer>().Has(Tier)
			? Limits with { Slots = Slots + BookSealPlayer.ExtraSlots, Power = Limits.Power * BookSealPlayer.PowerMultiplier }
			: Limits;

		// ---- Prefixes. The book takes magic prefixes (Goblin Tinkerer, chests) like a vanilla staff: the item has
		// nominal damage, mana and use time (Nominal); vanilla Item.Prefix scales them, and we read the multipliers
		// and apply them to the spell: damage -> book power, mana and speed -> the cast, crit -> crit chance.

		/// <summary>Nominal item values from which the prefix multipliers are computed.</summary>
		const int Nominal = 100;

		public readonly record struct PrefixStats(float Damage, float Mana, float Speed, int Crit);

		static readonly Dictionary<(int type, int prefix), PrefixStats> prefixCache = new();

		/// <summary>Prefix multipliers of this book (a probe item with the same prefix; the result is cached).</summary>
		public PrefixStats Prefix {
			get {
				if (Item.prefix <= 0)
					return new(1f, 1f, 1f, 0);
				var key = (Type, Item.prefix);
				if (!prefixCache.TryGetValue(key, out var stats)) {
					var probe = new Item(Type);
					probe.Prefix(Item.prefix);
					stats = new(probe.damage / (float)Nominal, probe.mana / (float)Nominal, probe.useTime / (float)Nominal, probe.crit);
					prefixCache[key] = stats;
				}
				return stats;
			}
		}

		public override void Unload() => prefixCache.Clear();

		/// <summary>Prefixes are magic ones, like staffs.</summary>
		public override bool MagicPrefix() => true;

		/// <summary>
		/// Cast mana with this book: sum of the glyphs - tier discount, x prefix; at least 1 unless the spell is free.
		/// </summary>
		public int ManaFor(CompiledSpell spell, BookLimits limits) {
			if (spell == null || spell.ManaCost <= 0)
				return 0;
			return System.Math.Max(1, (int)System.Math.Round(spell.ManaCost * (1f - limits.ManaDiscount) * Prefix.Mana));
		}

		public override void SetDefaults() {
			Item.width = 30;
			Item.height = 26;
			Item.useStyle = ItemUseStyleID.Shoot;
			Item.holdStyle = 0;
			Item.autoReuse = true;
			Item.noMelee = true;
			Item.DamageType = DamageClass.Magic;
			// nominal values for prefixes (spell damage is computed by the glyphs, see Prefix)
			Item.damage = Nominal;
			Item.mana = Nominal;
			Item.useTime = Item.useAnimation = Nominal;
			Item.knockBack = 0f;
			// any projectile so that Shoot is called; the projectile itself is not fired
			Item.shoot = ProjectileID.PurificationPowder;
			Item.shootSpeed = 10f;
			Item.UseSound = SoundID.Item8;
			SetBookDefaults();
		}

		protected virtual void SetBookDefaults() { }

		CompiledSpell Current(Player player, out SpellCheck check) {
			var book = player.GetModPlayer<SpellbookPlayer>();
			var limits = LimitsFor(player);
			return book.Compile(book.SelectedFor(limits), limits, out check);
		}

		public override void UpdateInventory(Player player) => player.GetModPlayer<SpellbookPlayer>().ReportOwned(LimitsFor(player));

		public override void HoldItem(Player player) {
			player.GetModPlayer<SpellbookPlayer>().ReportHeld(LimitsFor(player));
			var spell = Current(player, out _);
			var limits = LimitsFor(player);
			Item.mana = ManaFor(spell, limits);
			int time = spell?.UseTimeFor(limits.FreeWeight) ?? 20;   // long chains are slower, higher books ignore part of the weight
			// forms with their own fixed rhythm (Great Cursor's click cap, Orbital's pulses) skip the book's hidden speed
			float bookSpeed = spell != null && spell.Form.IgnoresWeight ? 1f : limits.CastSpeed;
			time = System.Math.Max(2, (int)System.Math.Round(time * Prefix.Speed / bookSpeed));
			Item.useTime = time;
			Item.useAnimation = time;
			Item.autoReuse = spell == null || !spell.Form.ClickOnly;
		}

		/// <summary>
		/// A free cast of a form (<see cref="FormGlyph.CastIsFree"/>) if the mana is enough for a normal cast,
		/// otherwise as usual.
		/// </summary>
		public override void ModifyManaCost(Player player, ref float reduce, ref float mult) {
			var spell = Current(player, out _);
			if (spell != null && player.statMana >= Item.mana && spell.Form.CastIsFree(player))
				mult = 0f;
		}

		public override bool CanUseItem(Player player) {
			if (player.whoAmI != Main.myPlayer)
				return true;   // another player: their spells live on their client; only the swing animation is shown here
			if (player.GetModPlayer<SpellbookPlayer>().EditorOpen)
				return false;
			var spell = Current(player, out _);
			// vanilla pays Item.mana right after this hook; HoldItem runs later in the frame, so a book that was just
			// picked, reforged or loaded would still carry the nominal 100 here
			Item.mana = ManaFor(spell, LimitsFor(player));
			if (spell == null)
				return false;
			return spell.Form.CanCast(new SpellCast(player, spell, LimitsFor(player), player.GetSource_ItemUse(Item), Main.MouseWorld));
		}

		public override bool Shoot(Player player, EntitySource_ItemUse_WithAmmo source, Vector2 position, Vector2 velocity, int type, int damage, float knockback) {
			var spell = Current(player, out _);
			if (spell != null)
				using (Core.Net.FxMirror.Record())
					spell.Form.Launch(new SpellCast(player, spell, LimitsFor(player), source, Main.MouseWorld));
			Core.Net.SwingSync.Send(player);
			return false;
		}


		public override bool CanRightClick() => true;

		public override void RightClick(Player player) => player.GetModPlayer<SpellbookPlayer>().EditorRequest = LimitsFor(player);

		public override bool ConsumeItem(Player player) => false;

		public override void ModifyTooltips(List<TooltipLine> tooltips) {
			var player = Main.LocalPlayer;
			var book = player.GetModPlayer<SpellbookPlayer>();
			var limits = LimitsFor(player);
			int page = book.SelectedFor(limits);
			var spellData = book.PagesOf(limits)[page];
			var spell = book.Compile(page, limits, out var check);

			string L(string key, params object[] args) => Language.GetTextValue("Mods.ArcaneSyntax.Book." + key, args);

			// the nominal vanilla tooltip lines mean nothing: damage, speed, knockback, crit and mana come from the
			// spell
			tooltips.RemoveAll(t => t.Mod == "Terraria" && t.Name is "Damage" or "Speed" or "Knockback" or "CritChance" or "UseMana");

			tooltips.Add(new TooltipLine(Mod, "BookLimits", L("Limits", Tier, limits.Slots, Pages, limits.Power)));
			if (player.GetModPlayer<BookSealPlayer>().Has(Tier))
				tooltips.Add(new TooltipLine(Mod, "BookSealed", L("Sealed")) { OverrideColor = new Color(255, 214, 140) });
			string name = spellData.Name.Length > 0 ? spellData.Name : L("Unnamed", page + 1);
			tooltips.Add(new TooltipLine(Mod, "Spell", L("Current", name)) { OverrideColor = new Color(255, 214, 140) });
			if (spell != null) {
				var parts = new List<string>();
				foreach (var g in spellData.Resolve())
					parts.Add(g.DisplayName.Value);
				tooltips.Add(new TooltipLine(Mod, "Chain", string.Join(" → ", parts)));
				tooltips.Add(new TooltipLine(Mod, "Mana", L("Mana", ManaFor(spell, limits))));
			}
			else {
				tooltips.Add(new TooltipLine(Mod, "Error", check.Text()) { OverrideColor = new Color(230, 110, 90) });
			}
			tooltips.Add(new TooltipLine(Mod, "Controls", L("Controls")));
		}
	}
}
