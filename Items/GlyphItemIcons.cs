using System;
using System.Reflection;
using ArcaneSyntax.Core.Glyphs;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using ReLogic.Content;
using Terraria;
using Terraria.GameContent;
using Terraria.ModLoader;

namespace ArcaneSyntax.Items
{
	/// <summary>
	/// Frame and background for glyph items without their own art (Heal, potions, Featherfall, Spear...). Drawn glyphs
	/// have the frame baked into <c>&lt;Class&gt;_Item.png</c>; these use a bare vanilla icon, so windows that draw an
	/// item from one texture (item browsers, the world, the cursor) would show it without a frame. On load the icon is
	/// composed the same way tools/bake_glyph_items.py bakes it (tier background + vanilla icon fitted to 16x16 + type
	/// rim) and replaces the item's texture; no vanilla art is stored in the mod. The swap uses ReLogic's internal
	/// asset API (reflection); if it changes, nothing is replaced.
	/// </summary>
	public class GlyphItemIcons : ModSystem
	{
		const int Size = 22;
		const int Inner = 16;

		static readonly System.Collections.Generic.List<Texture2D> created = new();

		public override void PostSetupContent() {
			if (Main.dedServ)
				return;
			Main.QueueMainThreadAction(BuildAll);
		}

		public override void Unload() {
			if (created.Count == 0)
				return;
			var toDispose = created.ToArray();
			created.Clear();
			if (!Main.dedServ)
				Main.QueueMainThreadAction(() => {
					foreach (var t in toDispose)
						if (!t.IsDisposed)
							t.Dispose();
				});
		}

		static void BuildAll() {
			foreach (var g in GlyphRegistry.All) {
				if (g.Source == GlyphSource.Starter || !GlyphItem.TypeOf.TryGetValue(g.FullName, out int type))
					continue;
				if (ModContent.HasAsset(g.IconTexture + "_Item") || ModContent.HasAsset(g.IconTexture) || g.PlaceholderIcon <= 0)
					continue;
				try {
					var tex = Compose(g);
					if (tex != null && Wrap(tex, "ArcaneSyntax/GlyphIcon_" + g.Name) is { } asset) {
						created.Add(tex);
						TextureAssets.Item[type] = asset;
					}
					else
						tex?.Dispose();
				}
				catch (Exception e) {
					ModContent.GetInstance<ArcaneSyntax>().Logger.Warn($"Glyph item icon for {g.Name}: {e.Message}");
					return;   // the asset API differs: leave the other items alone
				}
			}
		}

		static Color[] Pixels(Texture2D t) {
			var px = new Color[t.Width * t.Height];
			t.GetData(px);
			return px;
		}

		static Texture2D Compose(Glyph g) {
			string kind = g.Kind switch { GlyphKind.Form => "Form", GlyphKind.Augment => "Augment", _ => "Effect" };
			var bg = Pixels(ModContent.Request<Texture2D>($"ArcaneSyntax/Assets/UI/Book/SlotBg_Tier{Math.Clamp(g.Tier, 1, 5)}", AssetRequestMode.ImmediateLoad).Value);
			var rim = Pixels(ModContent.Request<Texture2D>($"ArcaneSyntax/Assets/UI/Book/Rim_{kind}", AssetRequestMode.ImmediateLoad).Value);
			var iconTex = Main.Assets.Request<Texture2D>("Images/Item_" + g.PlaceholderIcon, AssetRequestMode.ImmediateLoad).Value;
			var icon = Pixels(iconTex);
			int iw = iconTex.Width, ih = iconTex.Height;
			// fit into 16x16 without blur: nearest-pixel downscale, no upscaling
			float k = Math.Min(1f, Math.Min(Inner / (float)iw, Inner / (float)ih));
			int w = Math.Max(1, (int)(iw * k)), h = Math.Max(1, (int)(ih * k));
			int ox = (Size - w) / 2, oy = (Size - h) / 2;

			var outPx = new Color[Size * Size];
			for (int i = 0; i < outPx.Length; i++)
				outPx[i] = bg[i];
			for (int y = 0; y < h; y++)
				for (int x = 0; x < w; x++) {
					var c = icon[Math.Min(ih - 1, (int)(y / k)) * iw + Math.Min(iw - 1, (int)(x / k))];
					if (c.A == 0)
						continue;
					int i = (oy + y) * Size + ox + x;
					outPx[i] = Over(outPx[i], c);
				}
			for (int i = 0; i < outPx.Length; i++)
				if (rim[i].A > 0)
					outPx[i] = Over(outPx[i], rim[i]);
			var tex = new Texture2D(Main.graphics.GraphicsDevice, Size, Size);
			tex.SetData(outPx);
			return tex;
		}

		/// <summary>Overlay a premultiplied colour (game textures are premultiplied).</summary>
		static Color Over(Color dst, Color src) {
			float a = src.A / 255f;
			return new Color(
				(byte)Math.Min(255, src.R + dst.R * (1f - a)),
				(byte)Math.Min(255, src.G + dst.G * (1f - a)),
				(byte)Math.Min(255, src.B + dst.B * (1f - a)),
				(byte)Math.Min(255, src.A + dst.A * (1f - a)));
		}

		/// <summary>
		/// Wrap a finished texture in an Asset (ReLogic has no public way: internal constructor and
		/// SubmitLoadedContent).
		/// </summary>
		static Asset<Texture2D> Wrap(Texture2D tex, string name) {
			const BindingFlags any = BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public;
			var type = typeof(Asset<Texture2D>);
			var ctor = type.GetConstructor(any, null, new[] { typeof(string) }, null);
			var submit = type.GetMethod("SubmitLoadedContent", any);
			if (ctor == null || submit == null)
				throw new MissingMethodException("Asset<T> internals changed");
			var asset = (Asset<Texture2D>)ctor.Invoke(new object[] { name });
			var args = new object[submit.GetParameters().Length];
			args[0] = tex;
			submit.Invoke(asset, args);
			return asset;
		}
	}
}
