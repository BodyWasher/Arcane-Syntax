using System;
using System.Collections.Generic;
using System.Text.Json;
using ArcaneSyntax.Core.Visuals;
using Microsoft.Xna.Framework;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Effects.Supernova
{
	/// <summary>Four-ray star animation loaded from <c>star.json</c> (exported from the animator). Time is in ticks since the blast began
	/// (<see cref="SupernovaBlast.Charge"/> of charge, then the flash). A key holds ray length (fraction of the blast radius), thickness (px), rotation (degrees), opacity,
	/// diagonal length (fraction of the ray) and core glow radius (px); ease is the curve to the next key. Without a file, <see cref="Fallback"/> is used.</summary>
	public static class SupernovaStar
	{
		public struct Pose
		{
			public float Len, Width, Rot, Alpha, Diag, Core;
		}

		struct Key
		{
			public int T;
			public Pose P;
			public string Ease;
		}

		const string Path = "Glyphs/Tier5/Effects/Supernova/star.json";

		static List<Key> keys;

		/// <summary>Last animation tick (no star after it).</summary>
		public static int Length => Keys[^1].T;

		static List<Key> Keys => keys ??= Load();

		internal static void Unload() => keys = null;

		/// <summary>Pose at tick <paramref name="t"/> since the blast began (between keys, the curve of the left key).</summary>
		public static Pose At(float t) {
			var k = Keys;
			if (t <= k[0].T)
				return k[0].P;
			for (int i = 0; i < k.Count - 1; i++) {
				var a = k[i];
				var b = k[i + 1];
				if (t <= b.T) {
					float u = Easing.Get(a.Ease, (t - a.T) / Math.Max(1f, b.T - a.T));
					return new Pose {
						Len = MathHelper.Lerp(a.P.Len, b.P.Len, u), Width = MathHelper.Lerp(a.P.Width, b.P.Width, u),
						Rot = MathHelper.Lerp(a.P.Rot, b.P.Rot, u), Alpha = MathHelper.Lerp(a.P.Alpha, b.P.Alpha, u),
						Diag = MathHelper.Lerp(a.P.Diag, b.P.Diag, u), Core = MathHelper.Lerp(a.P.Core, b.P.Core, u),
					};
				}
			}
			return k[^1].P;
		}

		static List<Key> Load() {
			var list = new List<Key>();
			var mod = ModContent.GetInstance<global::ArcaneSyntax.ArcaneSyntax>();
			try {
				if (mod.FileExists(Path)) {
					using var doc = JsonDocument.Parse(mod.GetFileBytes(Path));
					foreach (var k in doc.RootElement.GetProperty("keys").EnumerateArray())
						list.Add(new Key {
							T = k.GetProperty("t").GetInt32(),
							P = new Pose {
								Len = F(k, "len", 0f), Width = F(k, "width", 0f), Rot = F(k, "rot", 0f),
								Alpha = F(k, "alpha", 1f), Diag = F(k, "diag", 0.35f), Core = F(k, "core", 0f),
							},
							Ease = k.TryGetProperty("ease", out var e) ? e.GetString() : "sineInOut",
						});
				}
			}
			catch (Exception ex) {
				mod.Logger.Warn("star.json unreadable, using the default flash: " + ex.Message);
				list.Clear();
			}
			if (list.Count < 2)
				list = Fallback();
			list.Sort((a, b) => a.T.CompareTo(b.T));
			return list;
		}

		static float F(JsonElement k, string name, float def) =>
			k.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetSingle() : def;

		/// <summary>Fallback flash: grows over 2 ticks, fades by tick 38 and turns about 16 degrees.</summary>
		static List<Key> Fallback() => new() {
			new Key { T = SupernovaBlast.Charge, P = new Pose { Diag = 0.35f, Width = 2f, Core = 8f }, Ease = "sineInOut" },
			new Key { T = SupernovaBlast.Charge + 2, P = new Pose { Len = 0.8f, Width = 11f, Alpha = 1f, Diag = 0.35f, Core = 18f }, Ease = "sineInOut" },
			new Key { T = SupernovaBlast.Charge + 24, P = new Pose { Len = 0f, Width = 2f, Rot = 16f, Alpha = 0f, Diag = 0.35f, Core = 8f }, Ease = "linear" },
		};
	}

	internal class SupernovaStarSystem : ModSystem
	{
		public override void Unload() => SupernovaStar.Unload();
	}
}
