using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArcaneSyntax.Core.Visuals
{
	/// <summary>
	/// White hit flash: the creature becomes a full white silhouette for a frame, then half white, then normal
	/// (<c>WhiteFlash.fx</c>), drawn over its usual picture. Visual only, on the client that hit.
	/// </summary>
	public class HitFlash : GlobalNPC
	{
		/// <summary>Whiteness per frame after a hit: 100%, 50%, then nothing.</summary>
		static readonly float[] Steps = { 1f, 0.5f };

		static Asset<Effect> shader;

		public override bool InstancePerEntity => true;

		/// <summary>Flash steps left (2 is fresh).</summary>
		int left;

		/// <summary>Flash white. A hit happens in the update; the frame right after it is 100%.</summary>
		public static void Flash(NPC npc) {
			if (!Main.dedServ && npc.active)
				npc.GetGlobalNPC<HitFlash>().left = Steps.Length;
		}

		/// <summary>Creatures update before projectiles, so a hit this tick is not yet counted down.</summary>
		public override void PostAI(NPC npc) {
			if (left > 0)
				left--;
		}

		public override void PostDraw(NPC npc, SpriteBatch spriteBatch, Vector2 screenPos, Color drawColor) {
			if (left <= 0 || Main.dedServ)
				return;
			float white = Steps[Steps.Length - left];
			if (npc.IsABestiaryIconDummy)
				return;
			shader ??= ModContent.Request<Effect>("ArcaneSyntax/Assets/FX/Shaders/WhiteFlash", AssetRequestMode.ImmediateLoad);
			var fx = shader.Value;
			fx.Parameters["uWhite"]?.SetValue(white);

			var tex = TextureAssets.Npc[npc.type].Value;
			var frame = npc.frame;
			var half = frame.Size() / 2f;
			int frames = System.Math.Max(1, Main.npcFrameCount[npc.type]);
			// same position as the vanilla draw (Main.DrawNPCDirect)
			var pos = new Vector2(
				npc.position.X - screenPos.X + npc.width / 2f - tex.Width * npc.scale / 2f + half.X * npc.scale,
				npc.position.Y - screenPos.Y + npc.height - tex.Height * npc.scale / frames + 4f + half.Y * npc.scale + npc.gfxOffY + Main.NPCAddHeight(npc));
			var effects = npc.spriteDirection == 1 ? SpriteEffects.FlipHorizontally : SpriteEffects.None;

			spriteBatch.End();
			spriteBatch.Begin(SpriteSortMode.Immediate, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, fx, Main.GameViewMatrix.TransformationMatrix);
			spriteBatch.Draw(tex, pos, frame, Color.White, npc.rotation, half, npc.scale, effects, 0f);
			spriteBatch.End();
			spriteBatch.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, Main.DefaultSamplerState, DepthStencilState.None, Main.Rasterizer, null, Main.GameViewMatrix.TransformationMatrix);
		}

		public override void Unload() => shader = null;
	}
}
