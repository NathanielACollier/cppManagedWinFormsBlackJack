# Converting the Blackjack UI to Avalonia with `nac.Forms`

**Goal:** Render a Blackjack window in `Blackjack_csharp_Avalonia` that looks like
`blackjack_managed_cpp` (the C++/CLI WinForms app), built with the **`nac.Forms`** NuGet
package — but **without fixed control positions**: everything is laid out with
horizontal/vertical relative containers, so cards and labels flow and pack automatically.

**Reference UI being matched:** `blackjack_csharp_winforms\Form1.cs` (itself a port of
`Blackjack_managed_cpp\Form1.h`). Both show the same window: a `Game`/`Help` menu, a stats
block (scores/wins), a card-count row, the card-drawn box, the player's hand of card
images, up to four clickable bonus cards, `Hit`/`Stay` buttons, a hand-text list, and a
status line (bold red on black since 2026-12-22) — all on a forest-green background.

**Architecture (changed 2026-12-22):** the game no longer lives inside either UI. The
shared code was extracted into two new projects — `nac.CardGame` (generic card types) and
`nac.CardGame.Blackjack` (blackjack rules engine) — and **both** UIs are now thin shells
over the same `BlackjackGame` engine. The WinForms app has already been rewired to consume
them; the Avalonia app references the same engine (no file copies).

---

## 0. Status (what is already done)

| Step | Status |
|---|---|
| Move `Blackjack_csharp_Avalonia` to .NET 10 so the latest `nac.Forms` can be used | **Done** — csproj is now `net10.0-windows` + `nac.Forms 12.1.2.2`; builds with 0 warnings / 0 errors |
| Verify the full dependency stack restores & compiles on .NET 10 | **Done** — throwaway harness compiled the entire sample below with 0 errors |
| Verify the card-image pipeline (`nac.CardImage` → PNG bytes) at runtime on .NET 10 | **Done** — all 65 slots render (`ok=65 fail=0`), card back is 71×96 |
| Extract shared game code into `nac.CardGame` + `nac.CardGame.Blackjack` | **Done** — both `netstandard2.0`, 0 warnings / 0 errors; see §2 Step 2 |
| Port the `Form1.cs` game flow into a UI-independent `BlackjackGame` engine | **Done** — behavioral harness: **39/39 checks pass** across repeated random runs (hit/stay/undo-both-branches/bonus/save-load/menu-new-game); see §6 |
| Rewire `blackjack_csharp_winforms` to consume the shared projects | **Done** — `Form1.cs`/`HighScoreForm.cs` are thin shells; local `Card.cs`/`Player.cs`/`HighScoreEntry.cs` deleted; rebuild: 0 errors, warning profile identical to the original baseline |
| Compile-verify the new Avalonia shell against the engine | **Done** — throwaway harness (`avalonia_shell_check`) with the exact §2 Step 4 code + engine reference: **0 errors** |
| High-visibility status bar (black background, bold red text) | **Done (2026-12-22)** — C# `Form1.cs`: `StatusStrip` + styled `ToolStripStatusLabel`; C++ `Form1.h`: legacy `StatusBar` (whose `BackColor` setter is a no-op on .NET FX) swapped for `StatusStrip` + `ToolStripStatusLabel`. Avalonia equivalent: §2 Step 4 |
| Implement the UI in the repo project | **Not started** — this document is the plan; all code below is compile-verified |

---

## 1. Why these package choices

- **`nac.Forms 12.1.2.2`** — the latest version. It is `net10.0`-only (older versions:
  `12.0.3` is the last `net8.0` one), so the project **must** move to .NET 10 to use it.
  Dependencies (all present in the local NuGet cache): `Avalonia.Desktop 12.1.2`,
  `Avalonia.Controls.DataGrid 12.1.2`, `Avalonia.Themes.Simple 12.1.2`,
  `nac.CSSParsing 1.0.2`, `nac.Logging 1.0.10`, `nac.utilities 1.0.5`.
- **`net10.0-windows`** (not plain `net10.0`) — the app renders card images through
  `nac.CardImage`, whose API returns `System.Drawing.Image`. The `-windows` TFM declares
  the Windows platform so the `System.Drawing.Common` usage produces no
  `CA1416`-style platform warnings. Avalonia itself is platform-agnostic and is happy
  with this TFM.
- **`System.Drawing.Common 8.0.0`** — needed explicitly because `nac.CardImage`'s
  dependency on it is `PrivateAssets="all"` (it does not flow to consumers). 8.0.0 is the
  newest version in the local NuGet cache and its `net8.0` assets run fine on `net10.0`.
  It is used **only** to convert a rendered card to PNG bytes; Avalonia never sees
  `System.Drawing` types.
- **`nac.CardImage`** referenced via `ProjectReference` — it is `netstandard2.0`, which
  `net10.0-windows` consumes directly (this is the same TFM the C++/CLI project uses).
- **`nac.CardGame.Blackjack`** referenced via `ProjectReference` — the shared blackjack
  engine (`netstandard2.0`; it pulls in `nac.CardGame` transitively). Both UI apps use
  the *same* engine, so game behavior is identical by construction.

---

## 2. Step-by-step

### Step 1 — Project file

`Blackjack_csharp_Avalonia\Blackjack_csharp_Avalonia.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">

  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <Nullable>disable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>

  <ItemGroup>
    <PackageReference Include="nac.Forms" Version="12.1.2.2" />
    <PackageReference Include="System.Drawing.Common" Version="8.0.0" />
    <ProjectReference Include="..\nac.CardImage\nac.CardImage.csproj" />
    <ProjectReference Include="..\nac.CardGame.Blackjack\nac.CardGame.Blackjack.csproj" />
  </ItemGroup>

</Project>
```

> The repo csproj currently has only the `nac.Forms` reference (the migration step).
> Adding `System.Drawing.Common`, the `nac.CardImage` and the `nac.CardGame.Blackjack`
> ProjectReferences is part of the implementation step below.

The project is already a member of `Blackjack.slnx`.

### Step 2 — The shared game projects (DONE — do not copy files)

The game code lives in two `netstandard2.0` class libraries that every UI references:

**`nac.CardGame`** — generic card-game primitives, namespace `nac.CardGame`:

- `Card` — the card struct (`Value`, `Type`, `Name`, `AbvName`, `Index`).
- `CardValue` — rank constants (`V_ACE` = 11, faces = 10, `V_JOKER` = 1, …).
- `CardDeck` — the full 64-card deck: 52 standard cards + 2 jokers + 10 bonus cards
  (+1…+5 / −1…−5). **Index semantics to preserve:** the bonuses sit at *array positions*
  54–63 while their `Card.Index` values are 55–64 (index 54 is skipped — no card, but the
  slot name exists). Image slot lookups use `Card.Index`; deck subscripts for bonuses use
  `Index − 1`.

**`nac.CardGame.Blackjack`** — blackjack rules, namespace `nac.CardGame.Blackjack`
(ProjectReference to `nac.CardGame`):

- `Player` — one seat (human or computer): hand, dealing, the ace-to-joker bust rule,
  undo, and the computer's hit/stay decision.
- `HighScoreEntry` — saved-game record (date, player name, five scores).
- `BlackjackGame` — the **UI-independent engine**, ported verbatim from the WinForms
  `Form1.cs` game flow (shuffle / hit / stay / undo / bonus cards / winner + score
  calculation / high-score save+load). It references no UI framework and no
  `nac.CardImage`.

Engine surface (what a UI shell uses):

| Member | Kind | Meaning |
|---|---|---|
| `NewGame()` | action | Game menu → New Game: reset both seats, clear the table |
| `Hit()` | action | Draw a card (or start a new round if one just ended) |
| `Stay()` | action | Finish the hand, play the computer's turn, decide the winner |
| `Undo()` | action | Remove the last card, deduct 10 points, when allowed |
| `ClaimBonus(int which)` | action | Claim bonus slot `which` (adds the card, −15 points) |
| `SaveGame()` | action | Persist the current match to `save_game.txt` |
| `StatusMessage` | state | Bottom status-bar text (`""` when nothing to say) |
| `HandText` | state | Card list while a hand is in progress, winner summary after |
| `PlayerScore` / `PlayerWins` / `ComputerScore` / `ComputerWins` / `NoneWins` / `NumberGames` | state | Match statistics |
| `CardCount` | state | Running total of the human hand |
| `DrawnCard` | state | `Card?` — the most recently drawn card; **`null` → show the card back** |
| `HandCards` | state | `IReadOnlyList<Card>` — the hand row (`num_cards − 1` cards, newest is `DrawnCard`) |
| `BonusCards` | state | `IReadOnlyList<Card?>` (4 slots) — `null` → slot hidden |
| `LoadHighScoreEntries()` | static | Parse `save_game.txt` into `List<HighScoreEntry>` (shared by every high-score view) |

The UI maps `Card.Index` → `nac.CardImage.Card.GetSlotNames()[Index]` → image. The engine
never touches images.

> **Do not copy** `Card.cs` / `Player.cs` / `HighScoreEntry.cs` anywhere. They were moved
> into these projects (the WinForms copies are deleted) — reference the projects instead.

### Step 3 — `Program.cs` (bootstrap)

Replace the current `Hello, World!` with:

```csharp
using System;

namespace BlackjackAvalonia;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        // Form.NewForm() boots the Avalonia application (SimpleTheme) and creates
        // the main form with its BindableDynamicDictionary model.
        var form = nac.Forms.Form.NewForm();

        // Thin shell: all game rules/state live in the shared
        // nac.CardGame.Blackjack.BlackjackGame engine.
        var blackjack = new BlackjackForm();
        blackjack.BuildUi(form);

        form.Title = "Blackjack";
        form.Display(height: 640, width: 960);
    }
}
```

Notes:
- `Form.NewForm()` → `nac.Forms.Form.SetupAvaloniaApp()` → `AppBuilder.Configure<nac.Forms.App>()`
  with `UsePlatformDetect()`; `nac.Forms.App` uses the **SimpleTheme** (see the package's
  `App.xaml`).
- `form.Display(height, width)` shows the window and runs the app. Sizes are in
  **device-independent pixels (DIPs)** — Avalonia scales for DPI natively, so the
  WinForms `AutoScaleMode`/DPI gymnastics are not needed here. 640×960 is a starting
  point; tune after first run.
- `[STAThread]` matches the WinForms app's threading model.

### Step 4 — `BlackjackForm.cs` (thin shell over the engine)

One class builds the UI and forwards actions to the engine. **Key layout principle:** the
WinForms app positions every control at fixed `Point` coordinates; here every row is a
`HorizontalStack` inside one `VerticalStack`, and each card slot is hidden/shown through
**model-driven visibility** (`Style.isVisibleModelName`). Avalonia's `StackPanel` skips
invisible children, so dealt cards **pack together from the left** instead of sitting at
fixed coordinates — the "relative" behavior requested.

**Card images** go through the model: `nac.Forms`' `Image(modelFieldName)` control binds
to a `byte[]` model field and decodes it into an Avalonia `Bitmap` (`null` → an empty
transparent bitmap). `nac.CardImage` renders the slot (SVG preferred via Svg.Skia/Skia,
BMP fallback) to a `System.Drawing.Image`; we save it as PNG bytes and cache per slot.
The model is initialized **before** the UI is built — nac.Forms bindings push the model's
current value to the control at subscription time, so the initial state (all cards hidden,
card back shown, stats zeroed) is guaranteed.

**Every game action is two lines:** call the engine, then `RenderFromGame()`. There is no
game logic in this class at all.

Complete verified code (compile-checked against `nac.CardGame.Blackjack` +
`nac.Forms 12.1.2.2`, 0 errors):

```csharp
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Text;
using nac.CardGame;
using nac.CardGame.Blackjack;
using nac.Forms;
using nac.Forms.model;

namespace BlackjackAvalonia;

/*
 * Thin Avalonia shell over the shared BlackjackGame engine
 * (nac.CardGame.Blackjack). ALL game rules and state live in the engine;
 * this class only:
 *   - builds the UI with nac.Forms relative stacks (no fixed positions),
 *   - forwards user actions to the engine (Hit / Stay / Undo / ...),
 *   - pushes engine state into the bound model (RenderFromGame),
 *   - maps Card.Index -> nac.CardImage slot name -> PNG bytes.
 *
 * Layout differences vs the WinForms/C++ app:
 *   - No fixed positions. Everything is laid out with nac.Forms relative
 *     containers: one VerticalStack for the window, HorizontalStacks for rows.
 *   - The hand is ONE flowing horizontal row of Image controls. Slots that have
 *     not been dealt yet are hidden through model-driven visibility
 *     (Style.isVisibleModelName), so dealt cards pack together from the left.
 *   - The WinForms StatusStrip becomes a bound TextBlock at the bottom,
 *     styled bold red on black.
 *
 * NOTE: nac.CardImage.Card is referenced fully-qualified everywhere so the
 * unqualified name `Card` keeps resolving to the nac.CardGame.Card struct
 * (the two types would otherwise be ambiguous).
 */
internal sealed class BlackjackForm
{
    private const int HAND_SLOTS = 11; // card1..card11 in the WinForms app
    private const int BONUS_SLOTS = 4; // bonus_card1..bonus_card4

    // The shared game engine. Its constructor shuffles the deck, so this
    // shell never touches deck plumbing itself.
    private readonly BlackjackGame game = new BlackjackGame();

    private Form form;

    // slotName -> PNG bytes, cached so each card is rendered only once.
    private readonly Dictionary<string, byte[]> cardPngCache = new Dictionary<string, byte[]>();

    // nac.CardImage slot names, indexed by Card.Index (cached at build time).
    private IReadOnlyList<string> slotNames = Array.Empty<string>();

    // ------------------------------------------------------------------ UI

    public void BuildUi(Form form)
    {
        this.form = form;

        // Cache the nac.CardImage slot names once (index == Card.Index).
        slotNames = nac.CardImage.Card.GetSlotNames();

        // 1. Initialize the model FIRST, before any control exists. nac.Forms
        //    bindings push the model's current value to the control when the
        //    binding is set up, so rendering the engine's initial state here
        //    guarantees the correct starting screen (card back shown, hand
        //    empty, stats zeroed).
        RenderFromGame();

        // 2. Menu bar (Game / Help) - mirrors the WinForms MenuStrip.
        form.Menu(new MenuItem[]
        {
            new MenuItem
            {
                Header = "Game",
                Items = new MenuItem[]
                {
                    new MenuItem { Header = "New Game",        Action = OnNewGame },
                    new MenuItem { Header = "Undo",            Action = OnUndo },
                    new MenuItem { Header = "High Score List", Action = OnShowHighScores },
                    new MenuItem { Header = "Exit",            Action = OnExit },
                },
            },
            new MenuItem
            {
                Header = "Help",
                Items = new MenuItem[]
                {
                    new MenuItem { Header = "About", Action = OnShowAbout },
                },
            },
        });

        // 3. Main content: one vertical stack; each row is a horizontal stack.
        form.VerticalStack(main =>
        {
            // Stats block (label/value pairs) - mirrors the WinForms stats grid.
            main.HorizontalStack(stats =>
            {
                stats.Text("Computer Score", new Style { width = 130 });
                stats.TextFor("computer_score");
                stats.Text("Player Score", new Style { width = 130 });
                stats.TextFor("player_score");
            });
            main.HorizontalStack(stats2 =>
            {
                stats2.Text("Computer Wins", new Style { width = 130 });
                stats2.TextFor("computer_wins");
                stats2.Text("Player Wins", new Style { width = 130 });
                stats2.TextFor("player_wins");
            });

            // Card count / no-wins / number-of-games row.
            main.HorizontalStack(counts =>
            {
                counts.Text("Card Count", new Style
                {
                    width = 130,
                    backgroundColor = Avalonia.Media.Colors.ForestGreen,
                });
                counts.TextFor("card_count");
                counts.Text("None Wins", new Style { width = 130 });
                counts.TextFor("none_wins");
                counts.Text("Number Games", new Style { width = 130 });
                counts.TextFor("number_games");
            });

            // The most recently drawn card ("card_drawn" in the WinForms app).
            main.HorizontalStack(drawn =>
            {
                drawn.Text("Card Drawn", new Style { width = 130 });
                drawn.Image("card_drawn", new Style { width = 71, height = 96 });
            });

            // Player hand: one flowing horizontal row. Undrawn slots are hidden
            // via model-driven visibility, so dealt cards pack from the left
            // instead of sitting at fixed positions.
            main.HorizontalStack(hand =>
            {
                for (int i = 0; i < HAND_SLOTS; i++)
                {
                    hand.Image("card_" + i, new Style
                    {
                        width = 71,
                        height = 96,
                        isVisibleModelName = "card_" + i + "_visible",
                    });
                }
            });

            // Bonus cards (click to claim). Hidden until the score threshold
            // is reached. Each is a Button whose content is the bound image,
            // so the public API gives us the click handler.
            main.HorizontalStack(bonus =>
            {
                for (int i = 0; i < BONUS_SLOTS; i++)
                {
                    int which = i;
                    bonus.Button(
                        populateButtonContent: content => content.Image("bonus_" + which,
                            new Style { width = 71, height = 96 }),
                        onClick: async () => { OnBonusClicked(which); },
                        style: new Style
                        {
                            width = 81,
                            height = 106,
                            isVisibleModelName = "bonus_" + which + "_visible",
                        });
                }
            });

            // Hit / Stay - mirrors the bottom button row.
            main.HorizontalStack(buttons =>
            {
                buttons.Button("Hit",
                    onClick: async () => { OnHit(); },
                    style: new Style { width = 104, height = 40, fontSize = 19 });
                buttons.Button("Stay",
                    onClick: async () => { OnStay(); },
                    style: new Style { width = 104, height = 40, fontSize = 19 });
            });

            // Hand list (the abbreviated card names) - the WinForms hand_textbox.
            main.TextBoxFor("hand_text",
                multiline: true,
                isReadOnly: true,
                style: new Style { height = 90 });

            // Status line - the WinForms StatusStrip label, styled bold red
            // on black (both WinForms apps got this styling 2026-12-22 so
            // status messages are easy to spot).
            main.TextFor("status_text",
                style: new Style
                {
                    foregroundColor = Avalonia.Media.Colors.Red,
                    backgroundColor = Avalonia.Media.Colors.Black,
                    fontWeight = Avalonia.Media.FontWeight.Bold,
                });
        });

        // 4. Forest-green table background, like the WinForms form.
        form._Extend_AccessHost(host =>
            host.Background =
                new Avalonia.Media.SolidColorBrush(Avalonia.Media.Colors.ForestGreen));
    }

    // ------------------------------------------------------- card images

    /*
     * Renders one card slot to PNG bytes (SVG preferred, BMP fallback inside
     * nac.CardImage) and caches the result. nac.Forms' Image() control binds
     * to a byte[] model field and decodes it into an Avalonia Bitmap, so this
     * is the bridge between nac.CardImage (System.Drawing) and Avalonia.
     */
    private byte[] GetCardPng(string slotName)
    {
        if (!cardPngCache.TryGetValue(slotName, out byte[] png))
        {
            using Image img = nac.CardImage.Card.GetImage(slotName);
            using var ms = new MemoryStream();
            img.Save(ms, ImageFormat.Png);
            png = ms.ToArray();
            cardPngCache[slotName] = png;
        }
        return png;
    }

    // ------------------------------------------------- engine -> model

    /*
     * Pushes the ENTIRE engine state into the bound model. Called once before
     * the UI is built (initial screen) and after every game action, so the UI
     * stays a pure function of the engine state.
     */
    private void RenderFromGame()
    {
        form.Model["player_score"] = game.PlayerScore.ToString();
        form.Model["player_wins"] = game.PlayerWins.ToString();
        form.Model["computer_score"] = game.ComputerScore.ToString();
        form.Model["computer_wins"] = game.ComputerWins.ToString();
        form.Model["none_wins"] = game.NoneWins.ToString();
        form.Model["number_games"] = game.NumberGames.ToString();
        form.Model["card_count"] = game.CardCount.ToString();
        form.Model["status_text"] = game.StatusMessage;
        form.Model["hand_text"] = game.HandText;

        // Card drawn: null -> the card back.
        Card? drawn = game.DrawnCard;
        form.Model["card_drawn"] = drawn.HasValue
            ? GetCardPng(slotNames[drawn.Value.Index])
            : GetCardPng(nac.CardImage.Card.BackSlotName);

        // Hand row: slots beyond the dealt cards are hidden (model-driven
        // visibility), so visible cards pack from the left.
        IReadOnlyList<Card> hand = game.HandCards;
        for (int i = 0; i < HAND_SLOTS; i++)
        {
            if (i < hand.Count)
            {
                form.Model["card_" + i] = GetCardPng(slotNames[hand[i].Index]);
                form.Model["card_" + i + "_visible"] = true;
            }
            else
            {
                form.Model["card_" + i] = null;
                form.Model["card_" + i + "_visible"] = false;
            }
        }

        // Bonus row: a null slot is hidden until earned / not yet claimed.
        IReadOnlyList<Card?> bonuses = game.BonusCards;
        for (int i = 0; i < BONUS_SLOTS; i++)
        {
            if (bonuses[i].HasValue)
            {
                form.Model["bonus_" + i] = GetCardPng(slotNames[bonuses[i].Value.Index]);
                form.Model["bonus_" + i + "_visible"] = true;
            }
            else
            {
                form.Model["bonus_" + i] = null;
                form.Model["bonus_" + i + "_visible"] = false;
            }
        }
    }

    // ------------------------------------------------------ game handlers

    private void OnHit()
    {
        game.Hit();
        RenderFromGame();
    }

    private void OnStay()
    {
        game.Stay();
        RenderFromGame();
    }

    private void OnNewGame()
    {
        game.NewGame();
        RenderFromGame();
    }

    private void OnUndo()
    {
        game.Undo();
        RenderFromGame();
    }

    private void OnBonusClicked(int which)
    {
        game.ClaimBonus(which);
        RenderFromGame();
    }

    // ---------------------------------------------------- menu dialogs

    private void OnExit()
    {
        // WinForms shows a MessageBox Yes/No here; the nac.Forms equivalent is
        // a modal child form.
        form.DisplayChildForm(
            setupChildForm: confirm =>
            {
                confirm.Text("Exit Blackjack ?");
                confirm.HorizontalStack(buttons =>
                {
                    buttons.Button("Yes", onClick: async () =>
                    {
                        game.SaveGame();
                        confirm.Close();
                        form.Close();
                    });
                    buttons.Button("No", onClick: async () => { confirm.Close(); });
                });
            },
            height: 220,
            width: 340,
            isDialog: true);
    }

    private void OnShowAbout()
    {
        form.DisplayChildForm(
            setupChildForm: about =>
            {
                about.Text("Blackjack");
                about.Text("Avalonia port using nac.Forms, nac.CardImage and the " +
                           "nac.CardGame.Blackjack engine.");
                about.Button("Close", onClick: async () => { about.Close(); });
            },
            height: 260,
            width: 420,
            useIsolatedModelForThisChildForm: true);
    }

    private void OnShowHighScores()
    {
        form.DisplayChildForm(
            setupChildForm: scores =>
            {
                scores.Model["highscore_text"] = LoadHighScoreText();
                scores.Text("High Score List");
                scores.TextBoxFor("highscore_text",
                    multiline: true,
                    isReadOnly: true,
                    style: new Style { height = 380 });
            },
            height: 520,
            width: 560,
            useIsolatedModelForThisChildForm: true);
    }

    // Formats the engine's high-score entries like the WinForms
    // HighScoreForm.WriteScoreTable (parsing lives in the engine).
    private static string LoadHighScoreText()
    {
        var sb = new StringBuilder();
        foreach (HighScoreEntry entry in BlackjackGame.LoadHighScoreEntries())
        {
            sb.Append(' ').Append(entry.Date)
              .Append(' ').Append(entry.PlayerName)
              .Append(' ').Append(entry.PlayerScore)
              .Append(' ').Append(entry.ComputerScore)
              .Append("\n\n\n");
        }
        return sb.ToString();
    }
}
```

### Step 5 — Build and run

```
dotnet build Blackjack_csharp_Avalonia\Blackjack_csharp_Avalonia.csproj
dotnet run --project Blackjack_csharp_Avalonia\Blackjack_csharp_Avalonia.csproj
```

Exe lands in `Blackjack_csharp_Avalonia\bin\Debug\net10.0-windows\`.
`save_game.txt` is read/written relative to the **working directory** (same behavior as
the WinForms app).

---

## 3. WinForms → Avalonia (nac.Forms) control mapping

| WinForms (managed_cpp / winforms) | Avalonia + nac.Forms | Notes |
|---|---|---|
| `Form` (728×473, fixed positions) | `nac.Forms.Form` via `Form.NewForm()` + `Display(height, width)` | Sizes in DIPs; DPI scaling is native |
| `MainMenu` / `MenuStrip` (Game, Help) | `form.Menu(new MenuItem[] { Header, Action, Items })` | `Action` is wired to `Click`; **no keyboard-shortcut support** in the model (Ctrl+N/U/E gap, see §5) |
| `Label` captions (`Computer Score`, …) | `form.Text("…", style)` | `Style` accepts `width`, `backgroundColor`, … or a CSS string |
| `Label` values (`playerscore_textbox`, …) | `form.TextFor("model_field")` | one-way bound `TextBlock`; update = set `form.Model["field"]` |
| `hand_textbox` (multi-line card list) | `form.TextBoxFor("hand_text", multiline: true, isReadOnly: true)` | closest match to a read-only multi-line label |
| `PictureBox` card slots (fixed `Point`s) | `form.Image("card_N", style)` in a `HorizontalStack` | bound to `byte[]` (PNG) in the model; **hidden slots collapse** so cards pack left |
| `card_drawn` `PictureBox` | `form.Image("card_drawn", …)` | initialized to `Card.BackSlotName` PNG |
| `bonus_card1..4` `PictureBox` + `Click` | `form.Button(populateButtonContent: c => c.Image("bonus_N"), onClick: …)` | button content binds through the parent model; visibility via `Style.isVisibleModelName` |
| `hit_button` / `stay_button` | `form.Button("Hit"/"Stay", onClick: …)` | `Style { width, height, fontSize }` |
| `StatusStrip` + `ToolStripStatusLabel` (black bg, bold red text) | `form.TextFor("status_text", style: new Style { foregroundColor, backgroundColor, fontWeight })` at the bottom of the stack | Avalonia has no StatusStrip; a bound `TextBlock` is the equivalent |
| `ImageList` of 65 preloaded `Image`s | `Dictionary<string, byte[]>` PNG cache + per-slot model fields | lazy: a slot is rendered the first time it is needed |
| `MessageBox.Show(Yes/No)` on Exit | `form.DisplayChildForm(…, isDialog: true)` with Yes/No buttons | modal child window |
| `AboutBox` form | `form.DisplayChildForm(…, useIsolatedModelForThisChildForm: true)` | |
| `HighScoreForm` (table from `save_game.txt`) | child form with `TextBoxFor` (simple) — or `form.Table<T>()` DataGrid (fancier) | parsing shared via `BlackjackGame.LoadHighScoreEntries()` |
| `BackColor = ForestGreen` | `form._Extend_AccessHost(host => host.Background = …)` | escape-hatch API for raw Avalonia controls |
| `blackjack.ico` window icon | **not exposed** by `nac.Forms.Form` | known gap (§5) |
| Game flow (`Form1.cs` methods) | `nac.CardGame.Blackjack.BlackjackGame` engine | **shared by both UIs** — the shell only forwards actions + renders state |

## 4. Layout: fixed positions → relative stacks

WinForms/C++ (absolute coordinates, 728×473):

```
+--------------------------------------------------------------+
| menu: Game | Help                                             |
| Computer Score [0]   Player Score [0]   Computer Wins [0]    |
| Player Score  [0]    Player Wins [0]        hand list [...]  |
| Card Count [0]       None Wins [0]                            |
| [drawn][c1 ][c2 ][c3 ][c4 ][c5 ]        [b1 ][b2 ]           |
| [c6 ][c7 ][c8 ][c9 ][c10][c11]        [b3 ][b4 ]             |
|                 [Hit] [Stay]   Number Games [0]              |
| status bar                                                    |
+--------------------------------------------------------------+
```

Avalonia (relative — every row flows; hidden cards take no space):

```
+--------------------------------------------------------------+
| menu: Game | Help                                             |
| [Computer Score 0] [Player Score 0]                           |
| [Computer Wins 0] [Player Wins 0]                             |
| [Card Count 0] [None Wins 0] [Number Games 0]                 |
| Card Drawn [back]                                             |
| [c1][c2][c3]...            <- dealt cards pack from the left  |
| [b1][b2][b3][b4]           <- bonus cards, hidden till earned |
| [Hit] [Stay]                                                  |
| hand list (read-only, multiline)                              |
| status text                                                   |
+--------------------------------------------------------------+
```

The hand is a single `HorizontalStack` of 11 `Image` controls. Each has
`isVisibleModelName = "card_N_visible"`; when the model bool is `false` the control is
`IsVisible = false` and Avalonia's `StackPanel` gives it **no space**, so the visible
cards sit adjacent. This replaces the two fixed 5/6-card rows of the WinForms layout —
with 11 × 71 px the row fits a ~960 px-wide window; if the window is narrower, cards
would overflow the row (a `WrapPanel` via `_Extend_` would be the fallback).

## 5. Known gaps / risks (deliberate, for now)

1. **Keyboard shortcuts** — the WinForms menu has `Ctrl+N` (New Game), `Ctrl+U` (Undo),
   `Ctrl+E` (Exit). `nac.Forms.model.MenuItem` has only `Header`/`Action`/`Items` — no
   shortcut/gesture support. Workaround if needed later: extend `MenuItem` handling in
   `nac.Forms` (source repo `dotnetCoreAvaloniaNCForms`) or add a key handler via
   `_Extend_AccessHost`.
2. **Window icon** — `nac.Forms.Form` does not expose the Avalonia `Window.Icon`, so
   `blackjack.ico` cannot be set through the public API. Would need an `nac.Forms`
   enhancement or `_Extend_`-style access to the `Window`.
3. **NU1904 warning** — `nac.CardImage` references `System.Drawing.Common 4.7.0`
   (`PrivateAssets="all"`), which trips the known GHSA-rxg9-xrhp-64gj advisory at
   restore. Benign for this local app; the Avalonia project's own
   `System.Drawing.Common 8.0.0` reference is what actually runs.
4. **`Card` name collision** — `nac.CardGame.Card` (the struct) and `nac.CardImage.Card`
   (the image API) collide if both namespaces are imported. The sample keeps
   `nac.CardImage.Card` **fully qualified** everywhere; do not add `using nac.CardImage;`.
5. **Initial-value ordering** — model fields must be set **before** the UI is built
   (bindings push the current model value at subscription time; verified in
   `nac.Forms\Form.DataContext.cs`). The sample calls `RenderFromGame()` first.
6. **Bonus-card click targets** — bonus cards are `Button`s wrapping an `Image`, so the
   clickable area includes the button chrome (sample sizes it 81×106 around the 71×96
   image). Tune after first run.
7. **Run-to-run card rendering** — `GetCardPng` renders SVG→bitmap through
   Svg.Skia/SkiaSharp on first use per slot (cached afterwards). Verified working on
   .NET 10 (all 65 slots, `ok=65 fail=0`).

## 6. Verification performed (2026-12-22)

- `Blackjack_csharp_Avalonia.csproj` migrated to `net10.0-windows` + `nac.Forms 12.1.2.2`
  → **builds 0 warnings / 0 errors**.
- Throwaway harness (`avalonia_doc_check`) containing the §2 Step 4 UI code plus local
  copies of the game files → **compiles 0 errors**, proving every nac.Forms API call
  exists with the right signatures on 12.1.2.2. (Superseded by the next two items, which
  use the shared engine instead of copies.)
- Throwaway console check (`avalonia_cardcheck`) on `net10.0-windows` with
  `System.Drawing.Common 8.0.0` → rendered **all 65 card slots to PNG bytes
  (`ok=65 fail=0`)**; `Card.BackSlotName` = `back_bj`, 71×96.
- `nac.CardGame` + `nac.CardGame.Blackjack` → **build 0 warnings / 0 errors**.
- Engine behavioral harness (`engine_check`, headless, isolated temp dir) driving the
  real engine through the full flow → **39/39 checks pass**, repeated over 5 random runs
  covering: initial state, hit/deal/stuck-at-21, stay → winner summary + stats, new-hand
  stats preservation, undo (both the score-too-low and the successful branches), bonus
  display/claim (−15 points, slot hides, card joins hand, index 55–64), save →
  load round-trip of all seven fields, and menu New Game (table cleared, stats and
  hand/status text preserved — matching the original `SetupNewgame`).
- WinForms app rewired to the shared projects → **rebuild 0 errors**; every remaining
  warning is pre-existing (CS8618 for fields assigned in `InitializeComponent`, CS8622
  for `object sender` handler signatures, NU1904, NETSDK1137) — no new warnings.
- New Avalonia shell (`avalonia_shell_check`) compiled against the **real**
  `nac.CardGame.Blackjack` + `nac.Forms 12.1.2.2` → **0 errors** (only the benign
  NU1904), proving the §2 Step 4 code works with the shared engine.
- Not yet done: actually launching the GUI (first run of the implemented app is the
  remaining check — watch window size, card packing, and the Exit dialog).

## 7. Implementation checklist (for the agent doing the work)

1. [ ] Edit `Blackjack_csharp_Avalonia.csproj`: add `System.Drawing.Common 8.0.0`
        PackageReference + `..\nac.CardImage\nac.CardImage.csproj` +
        `..\nac.CardGame.Blackjack\nac.CardGame.Blackjack.csproj` ProjectReferences
        (nac.Forms 12.1.2.2 + `net10.0-windows` are already in place).
2. [ ] ~~Copy `Card.cs`, `Player.cs`, `HighScoreEntry.cs`~~ — **do not copy anything**;
        reference `nac.CardGame.Blackjack` instead (it pulls in `nac.CardGame`).
3. [ ] Replace `Program.cs` with the bootstrap from §2 Step 3.
4. [ ] Add `BlackjackForm.cs` from §2 Step 4 (thin shell over the engine).
5. [ ] `dotnet build` → expect 0 errors.
6. [ ] `dotnet run` → verify: menu works, card back shows at start, Hit deals cards
        that pack left, Stay ends the hand, bonus cards appear at 15/30/45/60 and are
        clickable, stats update, status line is bold red on black, High Score + About
        + Exit-confirmation dialogs open, window background is forest green.
7. [ ] Tune `Display(height, width)` and row widths after first visual run.