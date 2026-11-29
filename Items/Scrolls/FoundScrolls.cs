using System.Collections.Generic;
using System.Linq;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;
using Terraria.Utilities;

namespace ArcaneSyntax.Items.Scrolls
{
	/// <summary>
	/// Found scrolls: ready-made spells by place, nothing random in the
	/// chains. A chest of a place gets scrolls with 25% chance, a stack of 3-5 of one preset; the presets of a place
	/// are equally likely. Exceptions: Lihzahrd Temple stacks are 1-2; on the surface a chest with scrolls has a 5%
	/// chance to get one Destroyer (tier IV) on top. Power and slots are the tier book's, the scroll has +4 slots.
	/// Placed at world generation; in an old world use <c>/as found fill</c>.
	/// </summary>
	public class FoundScrolls : ModSystem
	{
		public const float ChestChance = 0.25f;
		public const float DestroyerChance = 0.05f;

		/// <summary>A place: chest check (tile type, style, above the surface?), tier, stack size.</summary>
		sealed record Place(string Id, int Tier, System.Func<int, int, bool, bool> Fits, int MinStack = 3, int MaxStack = 5);

		sealed record Preset(string Place, string Name, string[] Chain);

		// Chest styles (TileID.Containers, frame / 36): 0 wooden, 1 gold, 2 locked gold (Dungeon), 3-4 shadow
		// (Underworld), 10 ivy, 11 frozen, 12 living wood, 13 sky, 15 web, 16 Lihzahrd, 17 water, 32 mushroom.
		// Containers2: 10 sandstone (desert).
		static readonly Place[] Places = {
			new("surface", 1, (t, s, top) => t == TileID.Containers && (s == 0 && top || s == 12)),
			new("ocean", 1, (t, s, top) => t == TileID.Containers && s == 17),
			new("cavern", 2, (t, s, top) => t == TileID.Containers && s == 1 && !top),
			new("sky", 2, (t, s, top) => t == TileID.Containers && s == 13),
			new("snow", 2, (t, s, top) => t == TileID.Containers && s == 11),
			new("desert", 2, (t, s, top) => t == TileID.Containers2 && s == 10),
			new("jungle", 2, (t, s, top) => t == TileID.Containers && s == 10),
			new("mushroom", 2, (t, s, top) => t == TileID.Containers && s == 32),
			new("dungeon", 2, (t, s, top) => t == TileID.Containers && s == 2),
			new("underworld", 3, (t, s, top) => t == TileID.Containers && (s == 3 || s == 4)),
			new("spider", 3, (t, s, top) => t == TileID.Containers && s == 15),
			new("temple", 4, (t, s, top) => t == TileID.Containers && s == 16, 1, 2),
		};

		static string[] C(params string[] g) => g;
		static string[] Rep(string g, int n) => Enumerable.Repeat(g, n).ToArray();
		static string[] Cat(params object[] parts) => parts.SelectMany(p => p as string[] ?? new[] { (string)p }).ToArray();

		const string Projectile = "ProjectileForm", Self = "SelfForm", Touch = "TouchForm", Laser = "LaserForm", Spores = "SporesForm",
			Meteor = "MeteorForm", Boomerang = "BoomerangForm", Spear = "SpearForm", Boulder = "BoulderForm", Flamethrower = "FlamethrowerForm",
			Needles = "NeedleForm", Spirit = "SpiritForm",
			Harm = "HarmEffect", Ignite = "IgniteEffect", Explosion = "ExplosionEffect", Push = "PushEffect", Launch = "LaunchEffect",
			Featherfall = "FeatherfallEffect", Fell = "FellEffect", Dig = "DigEffect", Light = "LightEffect", FrostIgnite = "FrostIgniteEffect",
			Illuminate = "IlluminateEffect", Plummet = "PlummetEffect", Water = "WaterEffect", Chill = "ChillEffect", Poison = "PoisonEffect",
			Bleed = "BleedEffect", Honey = "HoneyEffect", Heal = "HealEffect", Delay = "DelayEffect", Venom = "VenomEffect", Crush = "CrushEffect",
			Blight = "BlightEffect", Shadowflame = "ShadowflameEffect", Retribution = "RetributionEffect", Snare = "SnareEffect",
			Betsy = "BetsysCurseEffect", BloodPrice = "BloodPriceEffect", Siphon = "SiphonEffect",
			Split = "SplitAugment", Amplify = "AmplifyAugment", Pierce = "PierceAugment", PierceII = "PierceIIAugment", Radius = "RadiusAugment",
			RadiusII = "RadiusIIAugment", Homing = "HomingAugment", Accelerate = "AccelerateAugment", Phase = "PhaseAugment",
			Shatter = "ShatterAugment", Bounce = "BounceAugment", Extend = "ExtendAugment", Lightning = "LightningAugment";

		static readonly Preset Destroyer = new("surface", "Супер-мега-уничтожитель-3000",
			Cat(Spirit, Pierce, Homing, RadiusII, Radius, Accelerate, Phase, Shatter, Push, Rep(Amplify, 2)));

		static readonly Preset[] Presets = {
			new("surface", "Впрыск", Cat(Projectile, Split, Split, Harm, Amplify, Amplify)),
			new("surface", "Вылет", Cat(Self, Push, Launch, Rep(Amplify, 3), Featherfall)),
			new("surface", "Искорка", Cat(Projectile, Ignite, Explosion, Rep(Amplify, 3))),
			new("surface", "Ночной дозор", C(Projectile, Pierce, Harm, Ignite, Amplify)),
			new("surface", "Лесоруб", Cat(Projectile, Rep(Pierce, 3), Fell)),
			new("surface", "Землекоп", C(Projectile, Split, Split, Dig)),
			new("ocean", "Гарпун", C(Projectile, Pierce, Pierce, Harm, Amplify, Push)),
			new("ocean", "Маяк", C(Projectile, Split, Split, Light)),
			new("ocean", "Холодное течение", C(Projectile, Split, FrostIgnite, Amplify, Harm)),
			new("cavern", "Шахтёрская лампа", C(Self, Light, Illuminate)),
			new("cavern", "Обвал", C(Touch, Dig, Radius, Amplify, Amplify)),
			new("cavern", "Рикошет", Cat(Projectile, Bounce, Bounce, Pierce, Harm, Rep(Amplify, 3))),
			new("sky", "Небесный шаг", C(Self, Launch, Amplify, Featherfall, Extend, Extend)),
			new("sky", "Сбить гарпию", C(Laser, Plummet, Harm, Amplify, Amplify)),
			new("snow", "Ледяная ловушка", C(Projectile, Water, Chill, Harm, Amplify)),
			new("snow", "Метель", C(Projectile, Split, Split, FrostIgnite, Amplify, Chill, Harm, Amplify)),
			new("desert", "Скарабей", Cat(Projectile, Rep(Bounce, 3), Poison, Harm)),
			new("desert", "Солнечный ожог", C(Laser, Ignite, Amplify, Harm, Amplify)),
			new("jungle", "Отравленная кровь", C(Projectile, Split, Bleed, Poison)),
			new("jungle", "Улей", C(Spores, Honey, Poison)),
			new("jungle", "Сладость", C(Self, Honey, Extend, Extend, Heal)),
			new("mushroom", "Грибница", C(Spores, Split, Poison, Harm, Amplify, Amplify)),
			new("mushroom", "Светлячок", C(Projectile, Split, Split, Light, Illuminate)),
			new("dungeon", "Костолом", C(Projectile, Pierce, Pierce, Harm, Amplify, Amplify, Push)),
			new("dungeon", "Отложенный взрыв", C(Projectile, Delay, Explosion, Radius, Amplify, Amplify)),
			new("dungeon", "Рико", C(Projectile, Split, Bounce, Bounce, Harm, Amplify, Explosion, Amplify)),
			new("underworld", "Адский дождь", C(Meteor, RadiusII, Homing, Ignite, Amplify, Explosion, Amplify, Crush, Amplify)),
			new("underworld", "Кара демонов", C(Boomerang, Pierce, Blight, Shadowflame, Retribution, Amplify, Amplify)),
			new("underworld", "Цепь Ада", C(Laser, Lightning, Lightning, Harm, Amplify, Amplify, Snare, Extend)),
			new("spider", "Укус!", Cat(Self, Venom, Rep(Extend, 3))),
			new("temple", "Копьё стража", C(Spear, PierceII, Ignite, Amplify, Delay, Explosion, RadiusII, Amplify, Amplify)),
			new("temple", "Катящийся валун", C(Boulder, Bounce, Bounce, Crush, Amplify, Amplify, Push)),
			new("temple", "Огненная ловушка", C(Flamethrower, Radius, Ignite, Amplify, Blight, Betsy)),
			new("temple", "Отравленные дротики", C(Needles, Split, Poison, Venom, Extend, Harm, Amplify)),
			new("temple", "Алтарь крови", C(Spirit, Betsy, BloodPrice, Amplify, Amplify, Siphon)),
		};

		static readonly int[] BookSlots = { 3, 5, 7, 9 };
		static readonly float[] BookPower = { 1f, 2f, 4f, 7f };

		/// <summary>Scroll limits of a tier: like the tier's book (no seal or prefix), +4 slots.</summary>
		static BookLimits LimitsFor(int tier) => new BookLimits(tier, BookSlots[tier - 1], 1, BookPower[tier - 1]).ForScroll;

		static Spell SpellOf(Preset p) {
			var spell = new Spell();
			spell.SetGlyphs(p.Chain.Select(n => GlyphRegistry.Get("ArcaneSyntax/" + n)));
			spell.SetName(p.Name);
			return spell;
		}

		static int TierOf(Preset p) => p == Destroyer ? 4 : Places.First(x => x.Id == p.Place).Tier;

		static Item Make(Preset p, int stack) {
			var item = new Item(SpellScroll.TypeFor(TierOf(p)));
			((SpellScroll)item.ModItem).Inscribe(SpellOf(p), LimitsFor(TierOf(p)));
			item.stack = stack;
			return item;
		}

		/// <summary>
		/// Validate presets on load: a typo in a glyph name or a broken rule is logged and that preset is not placed.
		/// </summary>
		static readonly HashSet<Preset> broken = new();

		public override void PostSetupContent() {
			broken.Clear();
			foreach (var p in Presets.Append(Destroyer)) {
				var chain = p.Chain.Select(n => GlyphRegistry.Get("ArcaneSyntax/" + n)).ToList();
				string why = chain.Contains(null) ? "unknown glyph " + p.Chain[chain.IndexOf(null)]
					: SpellRules.Check(chain, LimitsFor(TierOf(p)), null, complete: true) is { Ok: false } c ? c.Text() : null;
				if (why != null) {
					broken.Add(p);
					Mod.Logger.Warn($"Found scroll \"{p.Name}\" skipped: {why}");
				}
			}
		}

		public override void PostWorldGen() => Fill(WorldGen.genRand);

		/// <summary>Place scrolls into the world's chests. Returns how many chests got scrolls.</summary>
		public static int Fill(UnifiedRandom rand) {
			int filled = 0;
			for (int i = 0; i < Main.maxChests; i++) {
				var chest = Main.chest[i];
				if (chest == null || !WorldGen.InWorld(chest.x, chest.y))
					continue;
				var tile = Main.tile[chest.x, chest.y];
				if (!tile.HasTile)
					continue;
				int style = tile.TileFrameX / 36;
				bool top = chest.y < Main.worldSurface;
				var place = Places.FirstOrDefault(p => p.Fits(tile.TileType, style, top));
				if (place == null || rand.NextFloat() >= ChestChance)
					continue;
				var options = Presets.Where(p => p.Place == place.Id && !broken.Contains(p)).ToArray();
				if (options.Length == 0)
					continue;
				if (!Put(chest, Make(options[rand.Next(options.Length)], rand.Next(place.MinStack, place.MaxStack + 1))))
					continue;
				filled++;
				if (place.Id == "surface" && !broken.Contains(Destroyer) && rand.NextFloat() < DestroyerChance)
					Put(chest, Make(Destroyer, 1));
			}
			return filled;
		}

		static bool Put(Chest chest, Item item) {
			int slot = System.Array.FindIndex(chest.item, it => it == null || it.IsAir);
			if (slot < 0)
				return false;
			chest.item[slot] = item;
			return true;
		}

		/// <summary>All presets (one stack each), for the lab.</summary>
		public static IEnumerable<Item> All(string place) =>
			Presets.Append(Destroyer).Where(p => !broken.Contains(p) && (place == null || p.Place == place))
				.Select(p => Make(p, p == Destroyer ? 1 : 3));

		public static IEnumerable<string> PlaceIds => Places.Select(p => p.Id);
	}
}
