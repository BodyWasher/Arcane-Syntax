# Interface

The interface is one book drawn in art pixels. The editor, the handbook and the scroll writing mode are all pages of
that book. The selection wheel is separate.

## Book drawing
Shared code is in `UI/Common`:

- **`BookLayout`** is the only source of coordinates. Everything is measured in art pixels of a 288 × 204 canvas: the
  book, the bookmarks on the right, the leather strip with the name field and buttons, every slot and section. The
  editor draws the canvas at a whole-number scale, so art pixels stay sharp.
- **`BookArt`** loads the parts in `Assets/UI/Book/`. Each part is optional. When a file is missing, the code draws a
  stand-in, so art can be replaced one file at a time.
- **`BookStyle`** holds the palette (leather, paper, ink) and draws slots, frames and glyph icons.
- **`PixelFont`** draws text in Press Start 2P, the 8 × 8 pixel font in `Assets/Fonts`. A client option switches it to
  Terraria's own font.

## Editor
`UI/Editor/SpellbookEditor.cs` is the editor. The left page holds forms and augments, the right page effects; the chain
sits at the bottom of the left page and the spell pages are bookmarks on the right. Input is handled during drawing,
the same way the vanilla inventory does it.

The editor never decides whether a chain is valid. It asks `SpellRules.CheckAppend` before adding a glyph and
`SpellRules.DoesNothing` to grey a glyph out, the same methods the cast uses.

It also has a scribe mode for writing scrolls. Right clicking the Scribe's Desk puts a request into `SpellbookPlayer`,
the editor opens with the scroll draft on the right page, and pressing "Inscribe" leaves another request that the
`Items` code carries out. The UI itself never creates items.

## Handbook
The "?" tab opens the handbook (`UI/Handbook`). Its content is data: `Assets/HandBook/HandBook.json` holds every
spread as columns of blocks (text, image, an example chain, a divider) with no coordinates. `HandbookView` lays the
blocks out top to bottom and shrinks text that does not fit. Texts may contain markup:

- `[effect:Harm]` and similar keys colour a word by glyph kind or by topic (spell, mana, weight).
- `[link:page-id:text]` makes an underlined link to another page.

The Russian file is the source. `HandBook.en-US.json` maps each Russian text to its English version and is used for
every non-Russian game language. A text with no translation is shown in Russian.

## Selection wheel
`UI/RadialWheel/SpellWheel.cs` draws the spell medallions around the cursor while the wheel key is held. Releasing
over a medallion selects that spell. The medallion shows the icon of the spell's first effect.

## Keys and layers
`UI/SpellbookUISystem.cs` registers the keys (editor `X`, wheel `V`), adds the interface layers and holds the shared
UI state. When a player's control profile has no key assigned to a mod key, it reads the default key from the keyboard
directly, so the book still opens.
Vanilla UI (inventory, hotbar, chests) handles clicks while it draws, before the book's layer. So two extra layers wrap
everything under the book: the first hides the mouse buttons and wheel while the cursor is over the book, the second gives
them back right before the book draws.
