using System.IO;
using Terraria.ModLoader;

namespace ArcaneSyntax
{
	public class ArcaneSyntax : Mod
	{
		/// <summary>Glyph items are created after autoload, once every glyph is in the registry.</summary>
		public override void Load() => Items.GlyphItem.AddAll(this);

		public override void Unload() => Items.GlyphItem.TypeOf.Clear();

		public override void HandlePacket(BinaryReader reader, int whoAmI) => Core.Net.SpellNet.Handle(reader, whoAmI);
	}
}
