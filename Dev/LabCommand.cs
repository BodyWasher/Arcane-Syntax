using ArcaneSyntax.Spellbooks.Tier1;
using System.Collections.Generic;
using System.Linq;
using ArcaneSyntax.Core.Glyphs;
using ArcaneSyntax.Core.Spells;
using ArcaneSyntax.Players;
using Microsoft.Xna.Framework;
using Terraria;
using Terraria.ID;
using Terraria.ModLoader;

namespace ArcaneSyntax.Dev
{
	/// <summary>
	/// Lab and debug commands: <c>/as help</c>. Development only; nothing in gameplay depends on them. The one place
	/// allowed to touch every folder.
	/// </summary>
	public class LabCommand : ModCommand
	{
		public override string Command => "as";
		public override CommandType Type => CommandType.Chat;
		public override string Usage => "/as help";

		const string Help =
			"/as book — выдать Книгу новичка и взять её в руку\n" +
			"/as editor — открыть редактор (для книги в руке или новичка)\n" +
			"/as spell <стр> <глиф...> — записать цепочку (имена классов без суффикса: projectile harm amplify)\n" +
			"/as name <стр> <имя> · /as select <стр> · /as clear <стр>\n" +
			"/as hold <сек> [dx dy] [размах] — держать каст без мыши; курсор в игрок+(dx,dy), размах — качать по горизонтали\n" +
			"/as glyphs — список глифов (+ изучен ли) · /as item <глиф> — предмет-глиф · /as learn <глиф|all> · /as forget <глиф|all>\n" +
			"/as mana <макс> · /as dummy · /as mob <id> [N] · /as nospawn · /as day · /as heal · /as god · /as keys\n" +
			"/as seal <1|2|3|4|clear> — Печать книги тира (или снять все)\n" +
			"/as scroll [N] — активное заклинание книги → N свитков (бесплатно) · /as paper — бумага и добавки\n" +
			"/as found [место] — найденные свитки места (или все) · /as found fill — разложить по сундукам этого мира\n" +
			"/as gallery <форма|all> [stress] [сек] — галерея VFX: форма бьёт манекен в 12 тайлах во всех 10 материалах по очереди (стр. 1 книги V); stress — с Разделением II и Разделением (×8)\n" +
			"/as slash [RRGGBB] [материал] — пробный взмах клинка тира 5 к курсору (без урона; удары по очереди; по умолчанию жёлтый, Arcane; материалы: Arcane Fire Frost Water Nature Blood Shadow Holy Wind Earth)";

		/// <summary>An NPC at a world point: directly in single player, by the server in multiplayer (a client cannot create one).</summary>
		static void Spawn(float x, float y, int type) {
			if (Main.netMode == Terraria.ID.NetmodeID.MultiplayerClient) {
				Core.Net.SpellNet.Send("LabSpawn", w => {
					w.Write(x);
					w.Write(y);
					w.Write(type);
				});
				return;
			}
			NPC.NewNPC(new Terraria.DataStructures.EntitySource_WorldEvent("lab"), (int)x, (int)y, type);
		}

		public override void Load() => Core.Net.SpellNet.Register("LabSpawn", r => {
			float x = r.ReadSingle(), y = r.ReadSingle();
			int type = r.ReadInt32();
			if (Main.netMode == Terraria.ID.NetmodeID.Server && LabConfig.Enabled)
				NPC.NewNPC(new Terraria.DataStructures.EntitySource_WorldEvent("lab"), (int)x, (int)y, type);
		});

		public override void Action(CommandCaller caller, string input, string[] args) {
			var player = caller.Player;
			var books = player.GetModPlayer<SpellbookPlayer>();
			var novice = ModContent.GetInstance<NoviceSpellbook>().LimitsFor(player);
			string sub = args.Length > 0 ? args[0] : "help";
			if (!LabConfig.Enabled) {
				caller.Reply(Terraria.Localization.Language.GetTextValue("Mods.ArcaneSyntax.Lab.Off"));
				return;
			}

			switch (sub) {
				case "book": {
					// /as book [tier 1-5]: give and hold the book of that tier (default Novice)
					int tier = args.Length > 1 && int.TryParse(args[1], out int bt) ? System.Math.Clamp(bt, 1, 5) : 1;
					int type = tier switch {
						2 => ModContent.ItemType<Spellbooks.Tier2.ApprenticeSpellbook>(),
						3 => ModContent.ItemType<Spellbooks.Tier3.MageSpellbook>(),
						4 => ModContent.ItemType<Spellbooks.Tier4.ArchmageSpellbook>(),
						5 => ModContent.ItemType<Spellbooks.Tier5.GreatestWizardSpellbook>(),
						_ => ModContent.ItemType<NoviceSpellbook>(),
					};
					int slot = System.Array.FindIndex(player.inventory, i => i.type == type);
					if (slot < 0) {
						player.QuickSpawnItem(player.GetSource_Misc("lab"), type);
						caller.Reply("книга выдана (возьми её в руку: /as book ещё раз)");
						return;
					}
					player.selectedItem = slot < 10 ? slot : player.selectedItem;
					if (slot >= 10) {
						(player.inventory[0], player.inventory[slot]) = (player.inventory[slot], player.inventory[0]);
						player.selectedItem = 0;
					}
					caller.Reply("книга в руке");
					return;
				}
				case "kit": {
					var src = player.GetSource_Misc("lab");
					player.QuickSpawnItem(src, ModContent.ItemType<Items.Forge.GlyphForge>());
					player.QuickSpawnItem(src, ModContent.ItemType<Items.Forge.BlankGlyphI>(), 10);
					player.QuickSpawnItem(src, ModContent.ItemType<Items.Forge.BlankGlyphII>(), 10);
					player.QuickSpawnItem(src, ModContent.ItemType<Items.Forge.BlankGlyphIII>(), 10);
					player.QuickSpawnItem(src, ModContent.ItemType<Spellbooks.Tier2.ApprenticeSpellbook>());
					player.QuickSpawnItem(src, ModContent.ItemType<Spellbooks.Tier3.MageSpellbook>());
					player.QuickSpawnItem(src, ModContent.ItemType<Items.Forge.BlankGlyphIV>(), 10);
					player.QuickSpawnItem(src, ModContent.ItemType<Spellbooks.Tier4.ArchmageSpellbook>());
					player.QuickSpawnItem(src, ModContent.ItemType<Items.Forge.BlankGlyphV>(), 10);
					player.QuickSpawnItem(src, ModContent.ItemType<Spellbooks.Tier5.GreatestWizardSpellbook>());
					caller.Reply("Кузница, пустые глифы I–V, книги ученика, мага, архимага и величайшего волшебника выданы");
					return;
				}
				case "editor":
					books.EditorRequest = books.HeldBook ?? books.BestBook ?? novice;
					return;
				case "hold": {
					// hold the cast from inside the game (no OS mouse): /as hold <sec> [dx dy] [sweep]; the cursor
					// sits at player + (dx, dy), with sweep it swings back and forth horizontally (to check that a
					// beam follows the cursor)
					var lab = caller.Player.GetModPlayer<LabPlayer>();
					lab.HoldTicks = args.Length > 1 && float.TryParse(args[1], System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float sec) ? (int)(sec * 60) : 300;
					lab.HoldAim = args.Length > 3 && int.TryParse(args[2], out int dx) && int.TryParse(args[3], out int dy) ? new Vector2(dx, dy) : (Vector2?)null;
					lab.HoldSweep = args.Length > 4 && int.TryParse(args[4], out int sw) ? sw : 0;
					lab.HoldAge = 0;
					caller.Reply($"держу каст {lab.HoldTicks} тиков");
					return;
				}
				case "spell": {
					if (args.Length < 3 || !int.TryParse(args[1], out int page)) {
						caller.Reply("/as spell <стр> <глиф...>");
						return;
					}
					var chain = new List<Glyph>();
					foreach (var word in args.Skip(2)) {
						var g = Find(word);
						if (g == null) {
							caller.Reply("нет глифа: " + word);
							return;
						}
						chain.Add(g);
					}
					var spell = books.PagesOf(books.HeldBook ?? novice)[Page(page)];
					spell.SetGlyphs(chain);
					var check = SpellRules.Check(chain, books.HeldBook ?? novice, books.Knows, complete: true);
					caller.Reply($"стр {page}: {string.Join(" → ", chain.Select(g => g.DisplayName.Value))} — {(check.Ok ? "ок" : check.Text())}");
					return;
				}
				case "name":
					if (args.Length >= 3 && int.TryParse(args[1], out int np))
						books.PagesOf(books.HeldBook ?? novice)[Page(np)].SetName(string.Join(" ", args.Skip(2)));
					return;
				case "select":
					if (args.Length >= 2 && int.TryParse(args[1], out int sp))
						books.Select(Page(sp), books.HeldBook ?? novice);
					return;
				case "clear":
					if (args.Length >= 2 && int.TryParse(args[1], out int cp))
						books.PagesOf(books.HeldBook ?? novice)[Page(cp)].Clear();
					return;
				case "glyphs": {
					var know = player.GetModPlayer<GlyphKnowledgePlayer>();
					caller.Reply(string.Join(", ", GlyphRegistry.All.Select(g =>
						$"{Short(g)} ({g.DisplayName.Value}, т{g.Tier}, {g.Source}{(know.Knows(g) ? ", изучен" : "")})")));
					return;
				}
				case "item": {
					var g = args.Length > 1 ? Find(args[1]) : null;
					if (g == null || !Items.GlyphItem.TypeOf.TryGetValue(g.FullName, out int itemType)) {
						caller.Reply("нет предмета для глифа (стартовые глифы предметом не бывают)");
						return;
					}
					player.QuickSpawnItem(player.GetSource_Misc("lab"), itemType);
					return;
				}
				case "learn":
				case "forget": {
					var know = player.GetModPlayer<GlyphKnowledgePlayer>();
					var list = args.Length > 1 && args[1] == "all" ? GlyphRegistry.All.ToList()
						: args.Length > 1 && Find(args[1]) is { } one ? new List<Glyph> { one } : new List<Glyph>();
					foreach (var g in list) {
						if (sub == "learn")
							know.Learn(g, markFresh: false);
						else
							know.Forget(g);
					}
					caller.Reply($"{(sub == "learn" ? "изучено" : "забыто")}: {list.Count}");
					return;
				}
				case "seal": {
					var seals = player.GetModPlayer<BookSealPlayer>();
					if (args.Length > 1 && args[1] == "clear") {
						seals.Clear();
						caller.Reply("печати сняты");
					}
					else if (args.Length > 1 && int.TryParse(args[1], out int tier)) {
						seals.Apply(tier);
						caller.Reply($"печать тира {tier}: +1 слот, сила ×1,25");
					}
					else
						caller.Reply("/as seal <1|2|3|4|clear>");
					return;
				}
				case "mana":
					// base mana in the game is capped at 400; the rest is added on top every tick
					// (LabPlayer.ManaBonus)
					if (args.Length >= 2 && int.TryParse(args[1], out int mana)) {
						player.statManaMax = System.Math.Clamp(mana, 20, 400);
						player.GetModPlayer<LabPlayer>().ManaBonus = System.Math.Max(0, mana - player.statManaMax);
						player.statMana = mana;
						caller.Reply("мана: " + mana);
					}
					return;
				case "gallery": {
					if (books.HeldBook is not { Tier: >= 5 } gbook) {
						caller.Reply("возьми книгу V в руку: /as book 5 (дважды); глифы: /as learn all");
						return;
					}
					if (args.Length < 2) {
						caller.Reply("/as gallery <форма|all> [stress] [сек]");
						return;
					}
					var forms = new List<Glyph>();
					if (args[1] == "all")
						forms.AddRange(GlyphRegistry.All.Where(g => g is FormGlyph && Short(g) != "self"));
					else if (Find(args[1]) is FormGlyph f)
						forms.Add(f);
					else {
						caller.Reply("нет формы: " + args[1]);
						return;
					}
					bool stress = args.Skip(2).Contains("stress");
					float step = args.Skip(2).Select(a => float.TryParse(a, System.Globalization.NumberStyles.Float, System.Globalization.CultureInfo.InvariantCulture, out float v) ? v : 0f).FirstOrDefault(v => v > 0f);
					var lab = player.GetModPlayer<LabPlayer>();
					lab.StartGallery(forms, gbook, stress, (int)((step > 0f ? step : stress ? 3f : 1.5f) * 60));
					Spawn(player.Center.X + GalleryRange * player.direction, player.Bottom.Y, NPCID.TargetDummy);
					caller.Reply($"галерея: {forms.Count} форм × {GalleryMaterials.Length} материалов{(stress ? ", stress" : "")}");
					return;
				}
				case "dummy":
					Spawn(player.Center.X + 160 * player.direction, player.Bottom.Y, NPCID.TargetDummy);
					return;
				case "nospawn":
					// toggle: own mobs do not spawn, hostile ones around are removed (dummies, bosses and townspeople
					// stay)
					LabSpawns.Set(!LabSpawns.Off);
					caller.Reply("спавн мобов: " + (LabSpawns.Off ? "выключен (только /as mob и /as dummy)" : "обычный"));
					return;
				case "mob": {
					// /as mob <id> [N]: creatures in front of the player (the server creates them in multiplayer)
					if (args.Length < 2 || !int.TryParse(args[1], out int id) || id <= 0 || id >= NPCLoader.NPCCount) {
						caller.Reply("/as mob <id NPC> [N] (3 — зомби, 21 — скелет)");
						return;
					}
					int n = args.Length > 2 && int.TryParse(args[2], out int k) ? System.Math.Clamp(k, 1, 20) : 1;
					for (int i = 0; i < n; i++)
						Spawn(player.Center.X + (200 + 40 * i) * player.direction, player.Bottom.Y, id);
					caller.Reply($"существ: {n} × {id}");
					return;
				}
				case "day":
					Main.dayTime = true;
					Main.time = 27000;
					return;
				case "god":
					var dev = player.GetModPlayer<LabPlayer>();
					dev.God = !dev.God;
					caller.Reply("бессмертие и полная мана: " + (dev.God ? "вкл" : "выкл"));
					return;
				case "keys":
					caller.Reply("редактор: " + string.Join(",", UI.SpellbookUISystem.EditorKey.GetAssignedKeys()) +
						" · колесо: " + string.Join(",", UI.SpellbookUISystem.WheelKey.GetAssignedKeys()));
					return;
				case "state": {
					var held = books.HeldBook;
					string spellInfo = "нет книги в руке";
					if (held is { } hb) {
						var compiled = books.Compile(books.SelectedFor(hb), hb, out var chk);
						spellInfo = $"стр {books.SelectedFor(hb) + 1}: {(compiled != null ? "ок, мана " + compiled.ManaCost + ", форма " + compiled.Form.Name : chk.Text())}";
					}
					caller.Reply($"{spellInfo} · мана {player.statMana}/{player.statManaMax2} · item.mana {player.HeldItem.mana} · " +
						$"anim {player.itemAnimation} · useTime {player.HeldItem.useTime}/{player.HeldItem.useAnimation} · ударов столба/с {Glyphs.Tier5.Forms.Orbital.OrbitalStrike.PulsesLastSecond} · editor {books.EditorOpen} · снарядов {Main.projectile.Count(p => p.active)}");
					return;
				}
				case "heal":
					player.statLife = player.statLifeMax2;
					player.statMana = player.statManaMax2;
					return;
				case "scroll": {
					// the active spell of the book in hand (or the best one) -> N scrolls, free and without a desk
					var b = books.HeldBook ?? books.BestBook ?? novice;
					int n = args.Length > 1 && int.TryParse(args[1], out int c) ? System.Math.Max(1, c) : 5;
					var spell = books.PagesOf(b)[books.SelectedFor(b)];
					var limits = b.ForScroll;
					var check = SpellRules.Check(spell.Resolve(), limits, books.Knows, complete: true);
					if (!check.Ok) {
						caller.Reply("заклинание с ошибкой: " + check.Text());
						return;
					}
					Items.Scrolls.ScrollScribePlayer.Give(player, spell, limits, n);
					caller.Reply($"{n} свитков тира {b.Tier}: {spell.Name}");
					return;
				}
				case "found": {
					var src = player.GetSource_Misc("lab");
					if (args.Length > 1 && args[1] == "fill") {
						int n = Items.Scrolls.FoundScrolls.Fill(Main.rand);
						caller.Reply($"свитки разложены по {n} сундукам (повторный вызов положит ещё)");
						return;
					}
					string place = args.Length > 1 ? args[1] : null;
					if (place != null && !Items.Scrolls.FoundScrolls.PlaceIds.Contains(place)) {
						caller.Reply("места: " + string.Join(", ", Items.Scrolls.FoundScrolls.PlaceIds));
						return;
					}
					int given = 0;
					foreach (var item in Items.Scrolls.FoundScrolls.All(place)) {
						player.QuickSpawnItem(src, item, item.stack);
						given++;
					}
					caller.Reply($"выдано пресетов: {given}");
					return;
				}
				case "slash": {
					var color = Glyphs.Tier5.Forms.Slash.SlashSwing.DefaultInk;
					int attack = player.GetModPlayer<LabPlayer>().NextSlash++;
					if (args.Length > 1 && args[1].Length == 6 && int.TryParse(args[1], System.Globalization.NumberStyles.HexNumber, null, out int rgb))
						color = new Microsoft.Xna.Framework.Color(rgb >> 16 & 0xFF, rgb >> 8 & 0xFF, rgb & 0xFF);
					var style = Core.Visuals.InkStyle.Arcane;
					if (args.Length > 2 && System.Enum.TryParse(args[2], true, out Core.Visuals.InkStyle parsed))
						style = parsed;
					var aim = Main.MouseWorld - player.Center;
					int dir = aim.X >= 0 ? 1 : -1;
					Projectile.NewProjectile(player.GetSource_Misc("lab"), player.Center, Microsoft.Xna.Framework.Vector2.Zero,
						ModContent.ProjectileType<Glyphs.Tier5.Forms.Slash.SlashSwing>(), 0, 0f, player.whoAmI,
						Glyphs.Tier5.Forms.Slash.SlashSwing.Pack(color), Glyphs.Tier5.Forms.Slash.SlashSwing.PackAim(aim.ToRotation(), style),
						Glyphs.Tier5.Forms.Slash.SlashSwing.PackDir(dir, attack % Glyphs.Tier5.Forms.Slash.SlashClip.All.Count));
					return;
				}
				case "paper": {
					var src = player.GetSource_Misc("lab");
					player.QuickSpawnItem(src, ModContent.ItemType<Items.Scrolls.ScrollPaper>(), 50);
					player.QuickSpawnItem(src, ItemID.GlowingMushroom, 200);
					player.QuickSpawnItem(src, ItemID.Lens, 20);
					player.QuickSpawnItem(src, ItemID.SoulofLight, 20);
					player.QuickSpawnItem(src, ItemID.Ectoplasm, 20);
					player.QuickSpawnItem(src, ItemID.FragmentSolar, 20);
					caller.Reply("бумага и добавки для свитков всех тиров выданы");
					return;
				}
				default:
					foreach (var line in Help.Split('\n'))
						caller.Reply(line);
					return;
			}
		}

		/// <summary>Gallery dummy position (px from the player in the facing direction).</summary>
		const int GalleryRange = 192;

		/// <summary>
		/// VFX gallery: material -> effect of that material (the first effect sets the colour and material of the whole
		/// spell), followed by Harm. The effects are harmless to the world: no liquids, no blocks, no 40 s light.
		/// </summary>
		static readonly (string material, string effect)[] GalleryMaterials = {
			("Arcane", null), ("Fire", "ignite"), ("Frost", "frostignite"), ("Water", "evaporate"), ("Nature", "poison"),
			("Blood", "bleed"), ("Shadow", "shadowflame"), ("Holy", "greed"), ("Wind", "push"), ("Earth", "crush"),
		};

		static int Page(int oneBased) => System.Math.Clamp(oneBased - 1, 0, SpellbookPlayer.MaxPages - 1);

		static string Short(Glyph g) {
			string n = g.Name;
			foreach (var suffix in new[] { "Form", "Effect", "Augment" })
				if (n.EndsWith(suffix))
					return n[..^suffix.Length].ToLowerInvariant();
			return n.ToLowerInvariant();
		}

		public class LabPlayer : ModPlayer
		{
			public bool God;
			/// <summary>Which Slash swing is next in /as slash (cycles).</summary>
			public int NextSlash;

			/// <summary>Mana above vanilla's cap of 400 (/as mana N).</summary>
			public int ManaBonus;

			/// <summary>
			/// /as hold: ticks left to hold the cast, where to aim (from the player) and the horizontal sweep.
			/// </summary>
			public int HoldTicks, HoldAge, HoldSweep;
			public Vector2? HoldAim;

			public override void SetControls() {
				if (HoldTicks <= 0 || Player.whoAmI != Main.myPlayer)
					return;
				HoldTicks--;
				HoldAge++;
				// a click-only form (Great Cursor) does not repeat while held: the gallery clicks 7-8 times a second
				Player.controlUseItem = galleryLeft <= 0 || galleryForm is not FormGlyph { ClickOnly: true } || HoldAge % 8 < 4;
				if (HoldAim is Vector2 aim) {
					var world = Player.Center + aim + new Vector2(HoldSweep * System.MathF.Sin(HoldAge * 0.03f), 0f);
					var screen = Vector2.Transform(world - Main.screenPosition, Main.GameViewMatrix.ZoomMatrix);
					Main.mouseX = (int)screen.X;
					Main.mouseY = (int)screen.Y;
				}
			}

			// --- /as gallery: queue of (form, material); each step writes the chain on page 1 and holds the cast on
			// the dummy ---
			readonly Queue<(Glyph form, int material)> gallery = new();
			BookLimits galleryBook;
			bool galleryStress;
			int galleryStep, galleryLeft;
			Glyph galleryForm;

			public void StartGallery(List<Glyph> forms, BookLimits book, bool stress, int stepTicks) {
				gallery.Clear();
				foreach (var f in forms)
					for (int m = 0; m < GalleryMaterials.Length; m++)
						gallery.Enqueue((f, m));
				galleryBook = book;
				galleryStress = stress;
				galleryStep = stepTicks;
				galleryLeft = 0;
				HoldTicks = 0;
			}

			public override void PreUpdate() {
				if (Player.whoAmI != Main.myPlayer || (gallery.Count == 0 && galleryLeft <= 0))
					return;
				if (galleryLeft > 0) {
					galleryLeft--;
					return;
				}
				var (form, m) = gallery.Dequeue();
				var chain = new List<Glyph> { form };
				if (galleryStress) {
					chain.Add(Find("splitii"));
					chain.Add(Find("split"));
				}
				var (material, effect) = GalleryMaterials[m];
				if (effect != null)
					chain.Add(Find(effect));
				chain.Add(Find("harm"));
				var books = Player.GetModPlayer<SpellbookPlayer>();
				books.PagesOf(galleryBook)[0].SetGlyphs(chain);
				books.Select(0, galleryBook);
				galleryForm = form;
				galleryLeft = galleryStep;
				HoldTicks = galleryStep;
				HoldAge = 0;
				HoldSweep = 0;
				HoldAim = new Vector2(GalleryRange * Player.direction, -8f);
				Main.NewText($"[{form.DisplayName.Value}] {material}: {string.Join(" → ", chain.Select(g => g.DisplayName.Value))}", 200, 200, 255);
			}

			public override bool FreeDodge(Player.HurtInfo info) => God;

			public override void PostUpdateEquips() => Player.statManaMax2 += ManaBonus;

			/// <summary>God mode in the lab also keeps mana full, to test spells without counting mana.</summary>
			public override void PostUpdate() {
				if (God)
					Player.statMana = Player.statManaMax2;
			}
		}

		static Glyph Find(string word) => GlyphRegistry.All.FirstOrDefault(g => Short(g) == word.ToLowerInvariant() || g.Name.ToLowerInvariant() == word.ToLowerInvariant());
	}
}
