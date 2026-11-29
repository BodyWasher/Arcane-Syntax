using System;
using System.Linq;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Players;
using ArcaneSyntax.UI.Common;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Terraria;
using Terraria.Audio;
using Terraria.ID;
using Terraria.Localization;
using static ArcaneSyntax.UI.Common.BookStyle;

namespace ArcaneSyntax.UI.RadialWheel
{
	/// <summary>
	/// Radial wheel: hold the key and spell medallions of the book appear around the cursor; hover and release to
	/// select. A medallion's icon is the first effect's icon.
	/// </summary>
	public class SpellWheel
	{
		public bool Open { get; private set; }

		BookLimits book;
		Vector2 center;
		bool needsCenter;
		int hovered = -1;
		float appear;

		static string L(string key, params object[] args) => Language.GetTextValue("Mods.ArcaneSyntax.Wheel." + key, args);

		public void Show(BookLimits limits) {
			book = limits;
			needsCenter = true;
			hovered = Main.LocalPlayer.GetModPlayer<SpellbookPlayer>().SelectedFor(book);
			appear = 0f;
			Open = true;
			SoundEngine.PlaySound(SoundID.MenuOpen);
		}

		/// <summary>Key released: select the hovered spell.</summary>
		public void Release() {
			if (!Open)
				return;
			Open = false;
			var player = Main.LocalPlayer;
			var books = player.GetModPlayer<SpellbookPlayer>();
			if (hovered < 0 || hovered == books.SelectedFor(book))
				return;
			books.Select(hovered, book);
			SoundEngine.PlaySound(SoundID.Item4 with { Volume = 0.5f, Pitch = 0.4f });
			var spell = books.PagesOf(book)[hovered];
			string name = spell.Name.Length > 0 ? spell.Name : L("Unnamed", hovered + 1);
			CombatText.NewText(player.Hitbox, Paper, name);
		}

		public void Cancel() => Open = false;

		const int ArtScale = 2;
		const int PlateCap = 16;   // 3-slice: left/right edge of Plate.png in art pixels

		float Radius => 74f + 10f * Math.Min(book.Pages, 10);

		static Color TierRing(int tier) => tier switch {
			2 => new Color(22, 34, 58),
			3 => new Color(42, 22, 54),
			4 => new Color(24, 46, 48),
			>= 5 => new Color(38, 30, 56),
			_ => LeatherDark,
		};

		static void DrawSprite(SpriteBatch sb, Texture2D tex, Vector2 at, Color color) =>
			sb.Draw(tex, new Vector2(MathF.Round(at.X), MathF.Round(at.Y)), null, color, 0f, tex.Size() / 2f, ArtScale, SpriteEffects.None, 0f);

		static void DrawPlate(SpriteBatch sb, Texture2D tex, Rectangle rect, Color color) {
			int cap = PlateCap * ArtScale;
			int midW = Math.Max(0, rect.Width - cap * 2);
			int midSrcW = tex.Width - PlateCap * 2;
			sb.Draw(tex, new Rectangle(rect.X, rect.Y, cap, rect.Height), new Rectangle(0, 0, PlateCap, tex.Height), color);
			if (midW > 0 && midSrcW > 0)
				sb.Draw(tex, new Rectangle(rect.X + cap, rect.Y, midW, rect.Height), new Rectangle(PlateCap, 0, midSrcW, tex.Height), color);
			sb.Draw(tex, new Rectangle(rect.X + cap + midW, rect.Y, cap, rect.Height), new Rectangle(tex.Width - PlateCap, 0, PlateCap, tex.Height), color);
		}

		static void TextOutlined(SpriteBatch sb, string s, Vector2 pos, Color c, Color outline, float scale = 1f, bool center = false) {
			const float d = 1.5f;
			Text(sb, s, pos + new Vector2(-d, 0f), outline, scale, center);
			Text(sb, s, pos + new Vector2(d, 0f), outline, scale, center);
			Text(sb, s, pos + new Vector2(0f, -d), outline, scale, center);
			Text(sb, s, pos + new Vector2(0f, d), outline, scale, center);
			Text(sb, s, pos, c, scale, center);
		}

		public void Draw(SpriteBatch sb) {
			var player = Main.LocalPlayer;
			if (player.dead) {
				Cancel();
				return;
			}
			var books = player.GetModPlayer<SpellbookPlayer>();
			appear = Math.Min(1f, appear + 0.15f);
			float ease = 1f - (1f - appear) * (1f - appear);
			int n = Math.Max(1, book.Pages);
			float radius = Radius * (0.6f + 0.4f * ease);
			int active = books.SelectedFor(book);
			int tier = book.Tier;

			var mouse = Main.MouseScreen;
			if (needsCenter) {
				var screen = new Vector2(Main.screenWidth, Main.screenHeight) / Main.UIScale;
				float marginX = Radius + 52f;
				float marginTop = Radius + 52f;
				float marginBottom = Radius + 118f;
				center = new Vector2(
					MathHelper.Clamp(mouse.X, marginX, Math.Max(marginX, screen.X - marginX)),
					MathHelper.Clamp(mouse.Y, marginTop, Math.Max(marginTop, screen.Y - marginBottom)));
				needsCenter = false;
			}
			var offset = mouse - center;
			if (offset.Length() > 28f) {
				float angle = (float)Math.Atan2(offset.Y, offset.X) + MathHelper.PiOver2;
				angle = MathHelper.WrapAngle(angle);
				if (angle < 0f)
					angle += MathHelper.TwoPi;
				hovered = (int)Math.Round(angle / (MathHelper.TwoPi / n)) % n;
			}
			player.mouseInterface = true;

			// backing ring (in the dark tone of the book's tier)
			Circle(sb, center, radius + 48f, TierRing(tier) * 0.55f * ease);

			var slotTex = BookArt.WheelFor("Slot", tier);
			var hoverTex = BookArt.WheelFor("Slot_Hover", tier);
			var activeTex = BookArt.WheelFor("Slot_Active", tier);
			var centerTex = BookArt.WheelFor("Center", tier);
			var plateTex = BookArt.WheelFor("Plate", tier);

			// compute the plate data first to draw it in the pixel pass
			string plateName = null, plateSub = null;
			bool plateOk = false;
			Rectangle plateRect = default;
			Vector2 plateAt = default;
			if (hovered >= 0 && hovered < n) {
				var data = books.PagesOf(book)[hovered];
				var compiled = books.Compile(hovered, book, out var check);
				plateName = data.Name.Length > 0 ? data.Name : L("Unnamed", hovered + 1);
				int mana = compiled != null && compiled.ManaCost > 0
					? Math.Max(1, (int)Math.Round(compiled.ManaCost * (1f - book.ManaDiscount)))
					: 0;
				plateSub = compiled != null ? L("Mana", mana) : data.IsEmpty ? L("Empty") : check.Text();
				plateOk = compiled != null;
				plateAt = center + new Vector2(0f, radius + 54f);
				float contentW = Math.Max(Measure(plateName, 0.85f).X, Measure(plateSub, 0.72f).X);
				int plateW = Math.Max(PlateCap * 2 * ArtScale + 16, (int)MathF.Ceiling(contentW) + 38);
				int plateH = plateTex != null ? plateTex.Height * ArtScale : 56;
				plateRect = new Rectangle((int)MathF.Round(plateAt.X - plateW / 2f), (int)MathF.Round(plateAt.Y), plateW, plateH);
			}

			// pixel pass (PointClamp): medallions, icons, centre, plate
			sb.End();
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, DepthStencilState.None, Main.Rasterizer, null, Main.UIScaleMatrix);

			var tint = Color.White * ease;
			for (int i = 0; i < n; i++) {
				float a = -MathHelper.PiOver2 + MathHelper.TwoPi * i / n;
				var pos = center + a.ToRotationVector2() * radius;
				bool isHover = i == hovered;
				bool isActive = i == active;
				var tex = isHover ? (hoverTex ?? slotTex) : isActive ? (activeTex ?? slotTex) : slotTex;
				if (tex != null) {
					DrawSprite(sb, tex, pos, tint);
				}
				else {
					float r = isHover ? 38f : 32f;
					Circle(sb, pos, r + 4f, (isHover ? Gold : LeatherDark) * ease);
					Circle(sb, pos, r, (isHover ? Paper : PaperShade) * ease);
				}

				var compiled = books.Compile(i, book, out _);
				var data = books.PagesOf(book)[i];
				var icon = data.Resolve().FirstOrDefault(g => g is EffectGlyph) ?? data.Resolve().FirstOrDefault(g => g != null);
				if (icon != null) {
					float alpha = compiled != null ? 1f : 0.35f;
					Icon(sb, icon, new Rectangle((int)MathF.Round(pos.X) - 16, (int)MathF.Round(pos.Y) - 21, 32, 32), Color.White * alpha * ease);
				}
			}

			if (centerTex != null)
				DrawSprite(sb, centerTex, center, tint);
			else
				Circle(sb, center, 26f, Leather * ease);

			if (plateName != null) {
				if (plateTex != null) {
					DrawPlate(sb, plateTex, plateRect, tint);
				}
				else {
					Rect(sb, plateRect, Leather * 0.95f * ease);
					Border(sb, plateRect, LeatherDark * ease, 2);
				}
			}

			// text pass (LinearClamp): slot numbers, name and mana
			sb.End();
			sb.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.LinearClamp, DepthStencilState.None, Main.Rasterizer, null, Main.UIScaleMatrix);

			for (int i = 0; i < n; i++) {
				float a = -MathHelper.PiOver2 + MathHelper.TwoPi * i / n;
				var pos = center + a.ToRotationVector2() * radius;
				bool isActive = i == active;
				var data = books.PagesOf(book)[i];
				var icon = data.Resolve().FirstOrDefault(g => g is EffectGlyph) ?? data.Resolve().FirstOrDefault(g => g != null);
				if (icon == null)
					Text(sb, "—", new Vector2(pos.X, pos.Y - 14), InkFaint * ease, 1f, center: true);
				Text(sb, Roman(i + 1), new Vector2(pos.X, pos.Y + 12), (isActive ? InkRed : InkFaint) * ease, 0.7f, center: true);
			}

			if (plateName != null) {
				var outline = Color.Black * 0.85f * ease;
				TextOutlined(sb, plateName, new Vector2(plateAt.X, plateRect.Y + 11f), Paper * ease, outline, 0.85f, center: true);
				TextOutlined(sb, plateSub, new Vector2(plateAt.X, plateRect.Y + 31f), (plateOk ? Gold : new Color(255, 130, 110)) * ease, outline, 0.72f, center: true);
			}
		}
	}
}
