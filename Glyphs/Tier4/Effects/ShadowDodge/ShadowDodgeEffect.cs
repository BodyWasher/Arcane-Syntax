using System.Collections.Generic;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.Graphics.Shaders;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier4.Effects.ShadowDodge
{
	/// <summary>
	/// Shadow Dodge: a buff that waits up to 60 s (+20 s per Extend). The first hit taken is dodged whole: the caster dashes
	/// the way they were moving (away from the attacker when standing), fast like the Shield of Cthulhu, leaving 7 afterimages
	/// from black to transparent, and is invulnerable for 0.5 s. Then 45 s of "Shadow spent". Shares the Heal / Barrier key.
	/// </summary>
	public class ShadowDodgeEffect : EffectGlyph
	{
		public override EffectCategory Category => EffectCategory.Buffs;
		public override int Tier => 4;
		public override int ManaCost => 8;
		public override int CastWeight => 3;
		public override string OncePerSpell => "Heal";
		public override SpellTarget Targets => SpellTarget.Self;
		public override AugmentStat AcceptedAugments => AugmentStat.Duration;
		public override int PlaceholderIcon => ItemID.ShadowKey;
		public override Color InkColor => new(90, 70, 120);
		public override InkStyle InkStyle => InkStyle.Shadow;

		public override void Essence(Recipe recipe) => recipe.AddIngredient(ItemID.SpookyWood, 50).AddIngredient(ItemID.Ectoplasm, 3);

		public const int Seconds = 60;
		public const int SecondsPerExtend = 20;

		public override void OnPlayer(SpellCast cast, Player target, GlyphStats stats) {
			if (target.whoAmI != cast.Caster.whoAmI || target.whoAmI != Main.myPlayer || !cast.FirstTime(this))
				return;
			if (target.HasBuff<ShadowSpentBuff>()) {
				cast.Fizzle(this, target.Center);
				return;
			}
			target.AddBuff(ModContent.BuffType<ShadowDodgeBuff>(), 60 * (Seconds + SecondsPerExtend * stats.Duration));
			SoundEngine.PlaySound(SoundID.Item103 with { Volume = 0.6f }, target.Center);
			InkPixels.Burst(target.Center, 50, 4f, InkStyle, InkColor, life: 30);
		}
	}

	/// <summary>Waiting for a hit to dodge.</summary>
	public class ShadowDodgeBuff : ModBuff
	{
	}

	/// <summary>No new Shadow Dodge for a while.</summary>
	public class ShadowSpentBuff : ModBuff
	{
		public const int Ticks = 45 * 60;


		public override void SetStaticDefaults() {
			Main.debuff[Type] = true;
			BuffID.Sets.NurseCannotRemoveDebuff[Type] = true;
		}
	}

	/// <summary>The dodge itself, the dash and its afterimages.</summary>
	public class ShadowDodgePlayer : ModPlayer
	{
		public const int Afterimages = 7;
		public const float DashSpeed = 14f;
		public const int DashTicks = 12;
		public const int ImmuneTicks = 30;

		readonly List<Vector2> trail = new();
		int dashLeft;
		int fadeLeft;

		public override bool FreeDodge(Player.HurtInfo info) {
			if (!Player.HasBuff<ShadowDodgeBuff>())
				return false;
			Player.ClearBuff(ModContent.BuffType<ShadowDodgeBuff>());
			Player.AddBuff(ModContent.BuffType<ShadowSpentBuff>(), ShadowSpentBuff.Ticks);
			Player.SetImmuneTimeForAllTypes(ImmuneTicks);
			int dir = System.Math.Abs(Player.velocity.X) > 0.5f ? System.Math.Sign(Player.velocity.X) : -info.HitDirection;
			if (dir == 0)
				dir = -Player.direction;
			Player.velocity = new Vector2(dir * DashSpeed, System.Math.Min(Player.velocity.Y, -2f));
			dashLeft = DashTicks;
			trail.Clear();
			SoundEngine.PlaySound(SoundID.Item104 with { Volume = 0.7f, Pitch = 0.3f }, Player.Center);
			if (Main.netMode == NetmodeID.MultiplayerClient && Player.whoAmI == Main.myPlayer)
				NetMessage.SendData(MessageID.PlayerControls, -1, -1, null, Player.whoAmI);
			return true;
		}

		public override void PostUpdate() {
			if (dashLeft > 0) {
				dashLeft--;
				Player.velocity.X *= 0.97f;
				if (dashLeft % 2 == 0) {
					trail.Add(Player.position);
					if (trail.Count > Afterimages)
						trail.RemoveAt(0);
				}
				fadeLeft = 24;
			}
			else if (fadeLeft > 0 && --fadeLeft == 0)
				trail.Clear();
		}

		/// <summary>Afterimages: the oldest the most transparent, the newest black.</summary>
		internal void DrawAfterimages() {
			if (trail.Count == 0)
				return;
			int dye = GameShaders.Armor.GetShaderIdFromItemId(ItemID.ShadowDye);
			var saved = new[] { Player.cHead, Player.cBody, Player.cLegs };
			Player.cHead = Player.cBody = Player.cLegs = dye;
			try {
				float fade = fadeLeft / 24f;
				for (int i = 0; i < trail.Count; i++) {
					float age = 1f - (i + 1f) / trail.Count;   // 0 for the newest
					Main.PlayerRenderer.DrawPlayer(Main.Camera, Player, trail[i], 0f, Vector2.Zero, MathHelper.Lerp(0.15f, 0.95f, age) + (1f - fade) * 0.3f, 1f);
				}
			}
			finally {
				Player.cHead = saved[0];
				Player.cBody = saved[1];
				Player.cLegs = saved[2];
			}
		}
	}

	internal class ShadowDodgeDrawSystem : ModSystem
	{
		public override void Load() => On_Main.DrawPlayers_AfterProjectiles += DrawBeforePlayers;

		static void DrawBeforePlayers(On_Main.orig_DrawPlayers_AfterProjectiles orig, Main self) {
			if (!Main.gameMenu) {
				var sb = Main.spriteBatch;
				bool begun = false;
				foreach (var p in Main.ActivePlayers) {
					var sp = p.GetModPlayer<ShadowDodgePlayer>();
					if (!begun) {
						sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.Camera.Sampler, DepthStencilState.None, Main.Camera.Rasterizer, null, Main.Camera.GameViewMatrix.TransformationMatrix);
						begun = true;
					}
					sp.DrawAfterimages();
				}
				if (begun)
					sb.End();
			}
			orig(self);
		}
	}
}
