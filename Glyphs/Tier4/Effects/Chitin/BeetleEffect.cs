using Microsoft.Xna.Framework.Graphics;
using Terraria.DataStructures;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier4.Effects.Chitin
{
	/// <summary>
	/// Chitin: a beetle shell on the caster, like Beetle armor's endurance. Each cast adds a layer (up to 3), each layer cuts
	/// damage taken by 10%; the shell lasts 20 s (+10 s per Extend) from the last cast.
	/// </summary>
	public class BeetleEffect : EffectGlyph
	{
		public override EffectCategory Category => EffectCategory.Buffs;
		public override int Tier => 4;
		public override int ManaCost => 5;
		public override int CastWeight => 2;
		public override SpellTarget Targets => SpellTarget.Self;
		public override AugmentStat AcceptedAugments => AugmentStat.Duration;
		public override int PlaceholderIcon => ItemID.BeetleHusk;
		public override Color InkColor => new(120, 90, 200);
		public override InkStyle InkStyle => InkStyle.Earth;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.BeetleHusk, 5);

		public const int Seconds = 20;
		public const int SecondsPerExtend = 10;

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (target.whoAmI != cast.Caster.whoAmI || target.whoAmI != Main.myPlayer || !cast.FirstTime(this))
				return;
			int layers = target.GetModPlayer<ChitinPlayer>().AddLayer(60 * (Seconds + SecondsPerExtend * stats.Duration));
			SoundEngine.PlaySound(SoundID.Item37 with { Pitch = -0.3f + 0.2f * layers }, target.Center);
			InkPixels.Burst(target.Center, 30 + 15 * layers, 3f, InkStyle, InkColor, life: 30);
		}
	}

	/// <summary>The shell: layers (1-3) and the time left, shown as a buff.</summary>
	public class ChitinPlayer : ModPlayer
	{
		public const int MaxLayers = 3;
		public const float CutPerLayer = 0.1f;

		public int Layers { get; private set; }

		public int AddLayer(int ticks) {
			Layers = System.Math.Min(MaxLayers, Layers + 1);
			Player.AddBuff(ModContent.BuffType<ChitinBuff>(), ticks);
			return Layers;
		}

		public override void PostUpdateEquips() {
			if (!Player.HasBuff<ChitinBuff>()) {
				Layers = 0;
				return;
			}
			Player.endurance += CutPerLayer * Layers;
		}
	}

	/// <summary>
	/// One vanilla beetle (the Beetle armor's endurance beetles, <c>TextureAssets.Beetle</c>) per shell layer, circling the
	/// caster with a wobble, so the layer count reads at a glance.
	/// </summary>
	public class ChitinBeetles : PlayerDrawLayer
	{
		public override Position GetDefaultPosition() => new AfterParent(PlayerDrawLayers.FrontAccFront);

		public override bool GetDefaultVisibility(PlayerDrawSet info) =>
			!info.drawPlayer.dead && info.shadow == 0f && info.drawPlayer.GetModPlayer<ChitinPlayer>().Layers > 0;

		protected override void Draw(ref PlayerDrawSet info) {
			var player = info.drawPlayer;
			int layers = player.GetModPlayer<ChitinPlayer>().Layers;
			var tex = Terraria.GameContent.TextureAssets.Beetle.Value;
			const int frames = 3;
			int fh = tex.Height / frames;
			float time = Main.GlobalTimeWrappedHourly;
			for (int i = 0; i < layers; i++) {
				float a = time * 2.2f + i * MathHelper.TwoPi / layers;
				float wobble = (float)System.Math.Sin(time * 5.3f + i * 1.7f);
				var offset = new Vector2((float)System.Math.Cos(a) * (26f + 4f * wobble), (float)System.Math.Sin(a * 1.3f + i) * 18f + 3f * wobble);
				var pos = player.Center + offset + new Vector2(0f, player.gfxOffY);
				int frame = (int)(time * 20f + i) % frames;
				var fx = System.Math.Cos(a) > 0 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;
				info.DrawDataCache.Add(new DrawData(tex, (pos - Main.screenPosition).Floor(), new Rectangle(0, frame * fh, tex.Width, fh),
					Lighting.GetColor(pos.ToTileCoordinates()), 0f, new Vector2(tex.Width / 2f, fh / 2f), 1f, fx, 0));
			}
		}
	}

	/// <summary>Chitin shell buff (time left; the layers are on <see cref="ChitinPlayer"/>).</summary>
	public class ChitinBuff : ModBuff
	{
		public override string Texture => $"Terraria/Images/Buff_{BuffID.BeetleEndurance1}";

		public override void ModifyBuffText(ref string buffName, ref string tip, ref int rare) =>
			tip = Terraria.Localization.Language.GetTextValue("Mods.ArcaneSyntax.Buffs.ChitinBuff.Layers", Main.LocalPlayer.GetModPlayer<ChitinPlayer>().Layers * 10);
	}
}
