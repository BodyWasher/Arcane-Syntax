using System.Collections.Generic;
using Terraria;
using Terraria.ModLoader;

namespace ArcaneSyntax.Spellbooks.Tier1
{
	/// <summary>Gives the Novice Spellbook to a new character.</summary>
	public class StarterBookPlayer : ModPlayer
	{
		public override IEnumerable<Item> AddStartingItems(bool mediumCoreDeath) {
			if (mediumCoreDeath)
				return [];
			return [new Item(ModContent.ItemType<NoviceSpellbook>())];
		}
	}
}
