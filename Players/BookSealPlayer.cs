using System.Collections.Generic;
using System.Linq;
using Terraria.ModLoader;
using Terraria.ModLoader.IO;

namespace ArcaneSyntax.Players
{
	/// <summary>
	/// Book seals the character has used (by book tier). Stored on the character like spells: upgrading a book loses
	/// nothing. A tier N seal boosts only the tier N book: +1 chain slot and power x1.25.
	/// </summary>
	public class BookSealPlayer : ModPlayer
	{
		/// <summary>Seal: how many slots longer the chain is.</summary>
		public const int ExtraSlots = 1;

		/// <summary>Seal: multiplier of book power.</summary>
		public const float PowerMultiplier = 1.25f;

		HashSet<int> sealedTiers = new();

		public bool Has(int tier) => sealedTiers.Contains(tier);

		/// <summary>Apply the seal of a tier. False if it was already applied.</summary>
		public bool Apply(int tier) => sealedTiers.Add(tier);

		/// <summary>Lab: remove all seals.</summary>
		public void Clear() => sealedTiers.Clear();

		public override void Initialize() => sealedTiers = new HashSet<int>();

		public override void SaveData(TagCompound tag) => tag["sealedTiers"] = sealedTiers.ToList();

		public override void LoadData(TagCompound tag) =>
			sealedTiers = tag.ContainsKey("sealedTiers") ? new HashSet<int>(tag.GetList<int>("sealedTiers")) : new HashSet<int>();
	}
}
