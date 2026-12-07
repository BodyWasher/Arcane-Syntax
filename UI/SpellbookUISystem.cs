using System.Collections.Generic;
using System.Linq;
using ArcaneSyntax.Players;
using ArcaneSyntax.UI.Common;
using ArcaneSyntax.UI.Editor;
using ArcaneSyntax.UI.RadialWheel;
using Terraria;
using Terraria.GameInput;
using Terraria.ModLoader;
using Terraria.UI;

namespace ArcaneSyntax.UI
{
	/// <summary>Keys, interface layers and shared state of the book UI.</summary>
	public class SpellbookUISystem : ModSystem
	{
		public static ModKeybind EditorKey { get; private set; }
		public static ModKeybind WheelKey { get; private set; }

		public static SpellbookEditor Editor { get; private set; }
		public static SpellWheel Wheel { get; private set; }

		/// <summary>Defaults: X opens the editor (C is taken by the Journey menu), V opens the wheel.</summary>
		public const Microsoft.Xna.Framework.Input.Keys EditorDefault = Microsoft.Xna.Framework.Input.Keys.X;
		public const Microsoft.Xna.Framework.Input.Keys WheelDefault = Microsoft.Xna.Framework.Input.Keys.V;

		public override void Load() {
			EditorKey = KeybindLoader.RegisterKeybind(Mod, "OpenEditor", EditorDefault);
			WheelKey = KeybindLoader.RegisterKeybind(Mod, "SpellWheel", WheelDefault);
			Editor = new SpellbookEditor();
			Wheel = new SpellWheel();
		}

		public override void Unload() {
			EditorKey = null;
			WheelKey = null;
			Editor = null;
			Wheel = null;
			BookStyle.Unload();
			Handbook.HandbookView.Unload();
		}

		public override void UpdateUI(Microsoft.Xna.Framework.GameTime gameTime) {
			if (Main.gameMenu) {
				Editor.Hide();
				Wheel.Cancel();
				return;
			}
			var books = Main.LocalPlayer.GetModPlayer<SpellbookPlayer>();
			if (books.EditorRequest is { } request) {
				books.EditorRequest = null;
				Wheel.Cancel();
				Editor.Show(request, books.SelectedFor(request));
			}
			if (books.ScribeRequest is { } scribeBook) {
				books.ScribeRequest = null;
				Wheel.Cancel();
				Editor.ShowScribe(scribeBook);
			}
			books.EditorOpen = Editor.Open;
		}

		/// <summary>
		/// While a name is typed, all game keys (except the mouse) are suppressed: digits do not flip the hotbar and
		/// the like.
		/// </summary>
		public override void PostUpdateInput() {
			if (Editor == null)
				return;
			// Esc closes the editor and does not open the inventory.
			if (Editor.Open && !Editor.Typing && PlayerInput.Triggers.JustPressed.Inventory) {
				Editor.Hide();
				PlayerInput.Triggers.JustPressed.Inventory = false;
				PlayerInput.Triggers.Current.Inventory = false;
			}
			if (!Editor.Typing)
				return;
			foreach (var set in new[] { PlayerInput.Triggers.Current, PlayerInput.Triggers.JustPressed }) {
				foreach (var key in set.KeyStatus.Keys.ToList())
					if (key != "MouseLeft" && key != "MouseRight")
						set.KeyStatus[key] = false;
			}
		}

		public override void ModifyInterfaceLayers(List<GameInterfaceLayer> layers) {
			int index = layers.FindIndex(l => l.Name == "Vanilla: Mouse Text");
			if (index < 0)
				index = layers.Count;
			// The wheel uses the game's UI scale; the editor does not: the book picks a whole-number scale itself.
			layers.Insert(index, new LegacyGameInterfaceLayer("ArcaneSyntax: Spell Wheel", () => {
				if (!Editor.Open && Wheel.Open)
					Wheel.Draw(Main.spriteBatch);
				return true;
			}, InterfaceScaleType.UI));
			layers.Insert(index, new LegacyGameInterfaceLayer("ArcaneSyntax: Spellbook", () => {
				if (Editor.Open)
					Editor.Draw(Main.spriteBatch);
				return true;
			}, InterfaceScaleType.None));
			// Vanilla UI (inventory, hotbar, chests) handles clicks while it draws, before the book: under the book it
			// gets no mouse buttons or wheel, the book gets them back right before it draws.
			layers.Insert(index, new LegacyGameInterfaceLayer("ArcaneSyntax: Unmute Mouse", () => {
				UnmuteMouse();
				return true;
			}, InterfaceScaleType.None));
			layers.Insert(0, new LegacyGameInterfaceLayer("ArcaneSyntax: Mute Mouse", () => {
				MuteMouse();
				return true;
			}, InterfaceScaleType.None));
		}

		bool muted, left, right, leftRelease, rightRelease;
		int wheel;

		void MuteMouse() {
			muted = Editor != null && Editor.MouseOverBook;
			if (!muted)
				return;
			(left, right, leftRelease, rightRelease, wheel) = (Main.mouseLeft, Main.mouseRight, Main.mouseLeftRelease, Main.mouseRightRelease, PlayerInput.ScrollWheelDelta);
			Main.mouseLeft = Main.mouseRight = false;
			Main.mouseLeftRelease = Main.mouseRightRelease = false;
			PlayerInput.ScrollWheelDelta = 0;
		}

		void UnmuteMouse() {
			if (!muted)
				return;
			muted = false;
			(Main.mouseLeft, Main.mouseRight, Main.mouseLeftRelease, Main.mouseRightRelease, PlayerInput.ScrollWheelDelta) = (left, right, leftRelease, rightRelease, wheel);
		}
	}

	/// <summary>
	/// A mod key with a fallback: if the player (or an old control profile) has not bound the key, tML does not bind it
	/// itself, so the default key is read straight from the keyboard.
	/// </summary>
	public sealed class BookKey
	{
		readonly System.Func<ModKeybind> keybind;
		readonly Microsoft.Xna.Framework.Input.Keys fallback;
		bool wasDown;

		public BookKey(System.Func<ModKeybind> keybind, Microsoft.Xna.Framework.Input.Keys fallback) {
			this.keybind = keybind;
			this.fallback = fallback;
		}

		public bool Current { get; private set; }
		public bool JustPressed { get; private set; }

		public void Update() {
			var kb = keybind();
			bool down;
			if (kb != null && kb.GetAssignedKeys().Count > 0)
				down = kb.Current;
			else
				down = Main.hasFocus && !Main.drawingPlayerChat && !Main.editSign && !Main.editChest && !Main.blockInput
					&& Main.keyState.IsKeyDown(fallback);
			JustPressed = down && !wasDown;
			Current = down;
			wasDown = down;
		}
	}

	/// <summary>Book key presses. Lives in UI: it only reads the player and opens windows.</summary>
	public class SpellbookInputPlayer : ModPlayer
	{
		static readonly BookKey editorKey = new(() => SpellbookUISystem.EditorKey, SpellbookUISystem.EditorDefault);
		static readonly BookKey wheelKey = new(() => SpellbookUISystem.WheelKey, SpellbookUISystem.WheelDefault);

		public override void ProcessTriggers(TriggersSet triggersSet) {
			var editor = SpellbookUISystem.Editor;
			var wheel = SpellbookUISystem.Wheel;
			editorKey.Update();
			wheelKey.Update();
			if (editor.Typing)
				return;
			var books = Player.GetModPlayer<SpellbookPlayer>();

			if (editorKey.JustPressed) {
				var book = books.HeldBook ?? books.BestBook;
				if (editor.Open)
					editor.Hide();
				else if (book is { } b) {
					wheel.Cancel();
					editor.Show(b, books.SelectedFor(b));
				}
			}

			if (!editor.Open && books.HeldBook is { } held) {
				if (wheelKey.JustPressed)
					wheel.Show(held);
			}
			if (wheel.Open && !wheelKey.Current)
				wheel.Release();
		}
	}
}
