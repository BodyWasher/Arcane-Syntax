using System;
using System.Collections.Generic;
using System.Text.Json;
using Microsoft.Xna.Framework;
using Terraria.ModLoader;

namespace ArcaneSyntax.Glyphs.Tier5.Forms.Slash
{
	/// <summary>
	/// Slash clip loaded from slash.json (next to this file, made with the animator). The blade is free, not tied to the
	/// hand: a key holds the blade pivot relative to the player centre (game px), rotation, stretch along and across, and
	/// visibility. Authored for a player facing right with the cursor straight ahead; in game the clip is mirrored for a
	/// left-facing player and, if <see cref="Aim"/>, rotated toward the cursor. Between keys each value follows the later key's curve.
	/// </summary>
	public sealed class SlashClip
	{
		public struct Pose
		{
			public float X, Y, Rot, Sx, Sy, Alpha;
		}

		sealed class Key
		{
			public int T;
			public Pose P;
			public string Ease = "sineInOut";
		}

		/// <summary>Default blade pivot (art px), from the file root.</summary>
		static Vector2 filePivot = new(38, 31);

		/// <summary>Blade pivot of this attack (art px): its own "pivot" or the file root's.</summary>
		public Vector2 Pivot = new(38, 31);
		public string Name = "";
		public int Length = 24;
		public int HitFrom, HitTo;

		/// <summary>Ticks over which the trail ribbon is drawn ("trail": [from, to] in the attack). Without it, one tick wider than the hit window.</summary>
		public int TrailFrom = -1, TrailTo = -1;
		public bool Aim = true;
		readonly List<Key> keys = new();

		const string Path = "Glyphs/Tier5/Forms/Slash/slash.json";
		static List<SlashClip> loaded;

		/// <summary>How many ticks before the previous swing ends the next one starts ("overlap" in the file root; default 2).</summary>
		static int overlap = 2;

		/// <summary>Ticks after this attack starts at which the next may start ("next" in the attack). Without it, the attack length minus the overlap, so a long fade can burn out over the next swing.</summary>
		public int Next;

		/// <summary>Form cast time: the longest <see cref="Next"/> among attacks (at least 2 ticks).</summary>
		public static int Cadence {
			get {
				int longest = 2;
				foreach (var c in All)
					longest = Math.Max(longest, c.Next > 0 ? c.Next : c.Length - overlap);
				return Math.Max(2, longest);
			}
		}

		/// <summary>Attacks in order (cycled in game: 1, 2, 3, 1...). Never empty.</summary>
		public static List<SlashClip> All => loaded ??= LoadAll();

		public static SlashClip Get(int attack) => All[((attack % All.Count) + All.Count) % All.Count];

		internal static void Unload() => loaded = null;

		/// <summary>Version 1: one attack in the file root; version 2: an "attacks" list.</summary>
		static List<SlashClip> LoadAll() {
			var list = new List<SlashClip>();
			var mod = ModContent.GetInstance<global::ArcaneSyntax.ArcaneSyntax>();
			try {
				using var doc = JsonDocument.Parse(mod.GetFileBytes(Path));
				var root = doc.RootElement;
				if (root.TryGetProperty("pivot", out var pv))
					filePivot = new Vector2(pv[0].GetSingle(), pv[1].GetSingle());
				overlap = root.TryGetProperty("overlap", out var ov) && ov.ValueKind == JsonValueKind.Number ? Math.Max(0, ov.GetInt32()) : 2;
				if (root.TryGetProperty("attacks", out var attacks))
					foreach (var a in attacks.EnumerateArray())
						list.Add(Read(a));
				else
					list.Add(Read(root));
			}
			catch (Exception ex) {
				mod.Logger.Warn("slash.json unreadable, using a plain arc: " + ex.Message);
				list.Clear();
			}
			if (list.Count == 0)
				list.Add(Fallback());
			return list;
		}

		static SlashClip Read(JsonElement r) {
			var clip = new SlashClip { Pivot = filePivot };
			{
				if (r.TryGetProperty("pivot", out var own))
					clip.Pivot = new Vector2(own[0].GetSingle(), own[1].GetSingle());
				if (r.TryGetProperty("name", out var nm) && nm.ValueKind == JsonValueKind.String)
					clip.Name = nm.GetString();
				if (r.TryGetProperty("length", out var len))
					clip.Length = Math.Max(2, len.GetInt32());
				if (r.TryGetProperty("hit", out var hit)) {
					clip.HitFrom = hit[0].GetInt32();
					clip.HitTo = hit[1].GetInt32();
				}
				if (r.TryGetProperty("trail", out var tr) && tr.ValueKind == JsonValueKind.Array && tr.GetArrayLength() == 2) {
					clip.TrailFrom = tr[0].GetInt32();
					clip.TrailTo = tr[1].GetInt32();
				}
				if (r.TryGetProperty("next", out var nx) && nx.ValueKind == JsonValueKind.Number)
					clip.Next = Math.Max(2, nx.GetInt32());
				if (r.TryGetProperty("aim", out var aim))
					clip.Aim = aim.GetBoolean();
				foreach (var k in r.GetProperty("keys").EnumerateArray())
					clip.keys.Add(new Key {
						T = k.GetProperty("t").GetInt32(),
						P = new Pose { X = F(k, "x", 0), Y = F(k, "y", 0), Rot = F(k, "rot", 0), Sx = F(k, "sx", 1), Sy = F(k, "sy", 1), Alpha = F(k, "alpha", 1) },
						Ease = k.TryGetProperty("ease", out var e) ? e.GetString() : "sineInOut",
					});
			}
			if (clip.keys.Count == 0)
				return Fallback();
			if (clip.TrailFrom < 0 || clip.TrailTo <= clip.TrailFrom) {
				clip.TrailFrom = clip.HitFrom - 1;
				clip.TrailTo = clip.HitTo + 1;
			}
			clip.keys.Sort((a, b) => a.T.CompareTo(b.T));
			return clip;
		}

		static SlashClip Fallback() {
			var clip = new SlashClip { Pivot = filePivot };
			{
				clip.keys.Add(new Key { T = 0, P = new Pose { X = 6, Y = -4, Rot = -100, Sx = 0.8f, Sy = 0.8f, Alpha = 1 } });
				clip.keys.Add(new Key { T = 20, P = new Pose { X = 6, Y = -4, Rot = 75, Sx = 0.8f, Sy = 0.8f, Alpha = 1 } });
				clip.Length = 24;
				clip.HitFrom = 4;
				clip.HitTo = 16;
				clip.TrailFrom = 3;
				clip.TrailTo = 17;
			}
			return clip;
		}

		static float F(JsonElement e, string name, float def) =>
			e.TryGetProperty(name, out var v) && v.ValueKind == JsonValueKind.Number ? v.GetSingle() : def;

		public bool Hits(float tick) => tick >= HitFrom && tick <= HitTo;

		public Pose At(float t) {
			if (t <= keys[0].T)
				return keys[0].P;
			for (int i = 1; i < keys.Count; i++) {
				var a = keys[i - 1];
				var b = keys[i];
				if (t <= b.T) {
					float u = Ease(b.Ease, (t - a.T) / Math.Max(1e-6f, b.T - a.T));
					return new Pose {
						X = MathHelper.Lerp(a.P.X, b.P.X, u), Y = MathHelper.Lerp(a.P.Y, b.P.Y, u), Rot = MathHelper.Lerp(a.P.Rot, b.P.Rot, u),
						Sx = MathHelper.Lerp(a.P.Sx, b.P.Sx, u), Sy = MathHelper.Lerp(a.P.Sy, b.P.Sy, u), Alpha = MathHelper.Lerp(a.P.Alpha, b.P.Alpha, u),
					};
				}
			}
			return keys[^1].P;
		}

		/// <summary>The same curves as the animator (shared with other animators: <see cref="Core.Visuals.Easing"/>).</summary>
		static float Ease(string name, float t) => Core.Visuals.Easing.Get(name, t);
	}

	internal class SlashClipSystem : ModSystem
	{
		public override void Unload() => SlashClip.Unload();
	}
}
