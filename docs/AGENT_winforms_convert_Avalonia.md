# Converting the Blackjack UI to Avalonia with `nac.Forms` — as built

**Status: DONE (2026-12-23).** `Blackjack_csharp_Avalonia` is implemented, builds with
**0 errors** (2 benign `NU1904` warnings), and mirrors the WinForms `Form1` arrangement
using `nac.Forms` **percent/star sizing**. The card images **scale with the window**.

**Goal:** Render a Blackjack window in `Blackjack_csharp_Avalonia` that matches the layout
of `blackjack_csharp_winforms\Form1.cs` (itself a port of `Blackjack_managed_cpp\Form1.h`),
built with the **`nac.Forms`** NuGet package. Unlike the WinForms original — which pins
every control at a fixed `Point` on a 728×473 client area — the Avalonia layout uses
**relative percent/star sizing**, so the whole UI, including the card images, grows and
shrinks when the window is resized.

**Reference UI being matched:** `blackjack_csharp_winforms\Form1.cs` (`ClientSize` 728×473):
a `Game`/`Help` menu, a stats block (score/wins/count label+value pairs), a card table in two
rows, up to four clickable bonus cards in a 2×2 grid, `Hit`/`Stay` buttons, a `Number Games`
stat, the hand text, and a status line (bold red on black since 2026-12-22) — all on a
forest-green background.

**Architecture:** the game lives in two shared `netstandard2.0` projects — `nac.CardGame`
(generic card primitives) and `nac.CardGame.Blackjack` (the blackjack rules engine). All
three UIs (C# WinForms, C++/CLI, and Avalonia) are thin shells over the same `BlackjackGame`
engine, so game behavior is identical by construction. Nothing is copied between projects —
each UI consumes the engine via `ProjectReference`.

---

## 0. Status

| Work item | Status |
|---|---|
| Move `Blackjack_csharp_Avalonia` to .NET 10 + `nac.Forms 12.2.2.2` | **Done** — `net10.0-windows`; builds 0 errors |
| Extract shared game code into `nac.CardGame` + `nac.CardGame.Blackjack` | **Done** — both `netstandard2.0` |
| Port the `Form1.cs` game flow into a UI-independent `BlackjackGame` engine | **Done** — behavioral harness **39/39 checks pass** |
| Rewire `blackjack_csharp_winforms` + `blackjack_managed_cpp` to the shared engine | **Done** — thin shells; local card/player/highscore files deleted |
| Implement the Avalonia UI in the repo project (`repos/` split) | **Done** — see §2 |
| Percent/star layout mirroring the WinForms `Form1` arrangement | **Done** — see §4 |
| Card images scale with the window | **Done** — proven, see §4.3 and §7 |
| High-visibility status bar (black bg, bold red text) in all three UIs | **Done** (2026-12-22) |
| Build + smoke test of the Avalonia app | **Done** — 0 errors; window alive after launch |

---

## 1. Why these package choices

- **`nac.Forms 12.2.2.2`** — the version that adds **percent sizing** (`Style.widthPercent` /
  `Style.heightPercent`, `lib/PercentSizing.cs`, and star-sized `HorizontalGroup` /
  `VerticalGroup` / host-grid rows). It is `net10.0`-only, so the project must be on .NET 10.
  Transitive dependencies (from `nac.Forms.csproj`): `Avalonia.Desktop 12.2.2`,
  `Avalonia.Themes.Simple 12.2.2`, `Avalonia.Controls.DataGrid 12.1.2`, `nac.Logging 1.0.10`,
  `nac.utilities 1.0.5`, `nac.CSSParsing 1.0.2`.
- **`net10.0-windows`** (not plain `net10.0`) — the app renders card images through
  `nac.CardImage`, whose API returns `System.Drawing.Image`. The `-windows` TFM declares the
  Windows platform so the `System.Drawing.Common` usage produces no `CA1416`-style platform
  warnings. Avalonia itself is platform-agnostic and is happy with this TFM.
- **`System.Drawing.Common 8.0.0`** — referenced explicitly because `nac.CardImage`'s
  dependency on it is `PrivateAssets="all"` (it does not flow to consumers). It is used
  **only** to convert a rendered card to PNG bytes; Avalonia never sees `System.Drawing`
  types.
- **`nac.CardImage`** and **`nac.CardGame.Blackjack`** referenced via `ProjectReference` —
  both are `netstandard2.0`, which `net10.0-windows` consumes directly. `nac.CardGame.Blackjack`
  pulls in `nac.CardGame` transitively.

The current `Blackjack_csharp_Avalonia.csproj`:

```xml
<Project Sdk="Microsoft.NET.Sdk">
  <PropertyGroup>
    <OutputType>WinExe</OutputType>
    <TargetFramework>net10.0-windows</TargetFramework>
    <Nullable>disable</Nullable>
    <ImplicitUsings>enable</ImplicitUsings>
  </PropertyGroup>
  <ItemGroup>
    <PackageReference Include="nac.Forms" Version="12.2.2.2" />
    <PackageReference Include="System.Drawing.Common" Version="8.0.0" />
    <ProjectReference Include="..\nac.CardImage\nac.CardImage.csproj" />
    <ProjectReference Include="..\nac.CardGame.Blackjack\nac.CardGame.Blackjack.csproj" />
  </ItemGroup>
</Project>
```

---

## 2. Project structure

The app is split so that **every class lives in its own file**, window classes live in a
`repos/` folder under the **`repos`** namespace, and `Program.cs` stays minimal.

```
Blackjack_csharp_Avalonia\
  Program.cs                      <- bootstrap only (~25 lines)
  Blackjack_csharp_Avalonia.csproj
  repos\
    BlackjackWindow.cs            <- main window (BuildUi + engine shell)
    HighScoreWindow.cs            <- Game -> High Score List child window
    AboutWindow.cs                <- Help -> About child window
    ExitConfirmWindow.cs          <- Game -> Exit confirmation child window
```

- **`Program.cs`** (`namespace BlackjackAvalonia`): `Form.NewForm()` boots the Avalonia app
  (SimpleTheme) and creates the main form + its `BindableDynamicDictionary` model; it then
  calls `new BlackjackWindow().BuildUi(form)`, sets `form.Title = "Blackjack"`, and calls
  `form.Display(height: 640, width: 960)`. Sizes are in **device-independent pixels (DIPs)** —
  Avalonia scales for DPI natively, so the WinForms `AutoScaleMode`/DPI gymnastics are not
  needed. `[STAThread]` matches the WinForms threading model.
- **`repos\*.cs`** (`namespace repos`): one `internal sealed class` per window, each with a
  `BuildUi(Form)` method. `BlackjackWindow` is the main window; the other three are child
  windows opened via `form.DisplayChildForm(...)`.

### Shell conventions (all windows)

- **Every game action is two lines:** call the engine, then `RenderFromGame()`. There is no
  game logic in the shell classes.
- The engine constructor shuffles the deck, so the shell never touches deck plumbing.
- The model is initialized **before** the UI is built — nac.Forms bindings push the model's
  current value into a control at subscription time, so the initial screen (card back shown,
  hand empty, stats zeroed) is guaranteed.
- `nac.CardImage.Card` is referenced **fully qualified** everywhere so the unqualified name
  `Card` keeps resolving to the `nac.CardGame.Card` struct (the two types would otherwise be
  ambiguous). Do **not** add `using nac.CardImage;`.

---

## 3. The shared game engine

`nac.CardGame` — generic card-game primitives, namespace `nac.CardGame`:

- `Card` — the card struct (`Value`, `Type`, `Name`, `AbvName`, `Index`).
- `CardValue` — rank constants (`V_ACE` = 11, faces = 10, `V_JOKER` = 1, …).
- `CardDeck` — the full 64-card deck: 52 standard + 2 jokers + 10 bonus cards (+1…+5 / −1…−5).
  **Index semantics to preserve:** bonuses sit at *array positions* 54–63 while their
  `Card.Index` values are 55–64 (index 54 is skipped — no card, but the slot name exists).
  Image slot lookups use `Card.Index`; deck subscripts for bonuses use `Index − 1`.

`nac.CardGame.Blackjack` — blackjack rules, namespace `nac.CardGame.Blackjack`:

- `Player` — one seat (human or computer): hand, dealing, the ace-to-joker bust rule, undo,
  and the computer's hit/stay decision.
- `HighScoreEntry` — saved-game record (date, player name, five scores).
- `BlackjackGame` — the **UI-independent engine**, ported verbatim from the WinForms `Form1.cs`
  game flow (shuffle / hit / stay / undo / bonus cards / winner + score calculation /
  high-score save+load). It references no UI framework and no `nac.CardImage`.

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
never touches images. `save_game.txt` is read/written relative to the **working directory**
(same behavior as the WinForms app).

---

## 4. Layout: percent/star sizing mirroring WinForms

### 4.1 How nac.Forms percent sizing works (12.2.x)

- The form's `Host` is an Avalonia **`Grid`**. Each top-level call (`Menu`, `HorizontalGroup`,
  `TextFor`, …) adds one host row.
- A child's `Style.heightPercent` makes its host row a **proportional (star) share** of the
  host's height; a child of a `HorizontalGroup` whose `Style` sets `widthPercent` makes that
  grid **column** a proportional share of the width. (See `lib/PercentSizing.cs` and
  `Form.HostManagement.cs` / `Form.Layout.cs`.)
- **Percents are proportional star shares among siblings, not strict CSS percentages.** Four
  children at 25 each get 25% each; three at 30/42/10 split the space in a 30:42:10 ratio.
- **Percents only work through the Grid-based containers** — `HorizontalGroup`,
  `VerticalGroup`, and the host grid. The Stack-based `HorizontalStack` / `VerticalStack`
  (Avalonia `StackPanel`) **ignore** `widthPercent`/`heightPercent`.
- Avalonia's `RowDefinition`/`ColumnDefinition` **default to a `1*` star share** (unlike WPF,
  which defaults to `Auto`). This is what makes an unsized child stretch to fill its cell.

### 4.2 The window arrangement

`BlackjackWindow.BuildUi` mirrors the WinForms `Form1` arrangement. Host rows (top → bottom):

| Host row | heightPercent | Contents |
|---|---|---|
| Menu (`Game`/`Help`) | auto | `form.Menu(...)` |
| Stats + hand text | **30** | `HorizontalGroup`: stats (widthPercent **62**) + hand text (**38**) |
| Card table + bonus | **42** | `HorizontalGroup`: cards (**72**) + bonus (**28**) |
| Buttons + Number Games | **10** | `HorizontalGroup`: spacer (**38**) + Hit/Stay (**26**) + Number Games (**36**) |
| Status line | auto | `form.TextFor("status_text", …)` — bold red on black; auto-height so the bar hugs the text |

```
+--------------------------------------------------------------+
| menu: Game | Help                                             |
| Computer Score [n]  Computer Wins [n]  |  hand text           |
| Player Score   [n]  Player Wins   [n]  |  (read-only,        |
| Card Count     [n]  None Wins     [n]  |   multiline)        |
+--------------------------------------------------------------+
| [drawn][c1][c2][c3][c4][c5]   |  [b1][b2]                    |
| [c6] [c7][c8][c9][c10][c11]   |  [b3][b4]                    |
+--------------------------------------------------------------+
|                [Hit] [Stay]        Number Games [n]          |
+--------------------------------------------------------------+
| status bar (bold red on black)                               |
+--------------------------------------------------------------+
```

The whole window sits on a forest-green background, set through the escape hatch:
`form._Extend_AccessHost(host => host.Background = new SolidColorBrush(Colors.ForestGreen))`.

### 4.3 The card table scales with the window

The card table is a `VerticalGroup` (widthPercent 72) holding two `HorizontalGroup`s
(heightPercent 50 each) — row 1 = the card just drawn + `card_0..4`, row 2 = `card_5..10`.
Each card is a plain `Image` with **no fixed width/height**:

```csharp
mid.VerticalGroup(cards =>
{
    cards.HorizontalGroup(row1 =>
    {
        row1.Image("card_drawn");
        for (int i = 0; i < 5; i++)
            row1.Image("card_" + i);
    }, style: new Style { heightPercent = 50 });
    cards.HorizontalGroup(row2 =>
    {
        for (int i = 5; i < HAND_SLOTS; i++)
            row2.Image("card_" + i);
    }, style: new Style { heightPercent = 50 });
}, style: new Style { widthPercent = 72 });
```

Because the cells are star-sized (Avalonia's default `1*` row/column) and the images carry no
fixed size, each card **stretches to fill its cell and scales when the window is resized**.
`Image()` sets `Stretch = Uniform`, and `Image.Render` scales the bitmap to fit the cell while
preserving the 71:96 aspect (the WinForms `PictureBox` size). Measured with a headless layout
probe (§7): the drawn card is ~12% of the window width at every size (77×104 @ 640×480,
115×156 @ 960×640, 154×208 @ 1280×854).

> **Why no fixed `width = 71, height = 96` on the cards:** a fixed size would pin the cards and
> stop them scaling. An earlier draft kept an *empty* `CardImageStyle` variable for
> documentation, but an empty `Style` is behaviorally identical to passing no style at all
> (`styleUtil` guards every branch with `style?.X.IsSet`), so the variable and the style
> argument were removed — the cards are now plain `Image(name)` calls.

**Undrawn slots stay visible but empty** (the engine sets the model to `null`, which renders a
transparent image), exactly like the WinForms `PictureBox`es whose `Image` is left `null`.
Only the **bonus** cards use model-driven visibility (`Style.isVisibleModelName`), matching the
WinForms app's `Hide()`/`Show()` of `bonus_card1..4`.

---

## 5. WinForms → Avalonia (nac.Forms) control mapping

| WinForms (winforms / managed_cpp) | Avalonia + nac.Forms | Notes |
|---|---|---|
| `Form` (728×473, fixed `Point`s) | `nac.Forms.Form` via `Form.NewForm()` + `Display(height, width)` | Sizes in DIPs; DPI scaling is native |
| `MainMenu` / `MenuStrip` (Game, Help) | `form.Menu(new MenuItem[] { Header, Action, Items })` | `Action` is wired to `Click`; **no keyboard-shortcut support** (§6) |
| `Label` captions (`Computer Score`, …) | `form.Text("…", StatLabelStyle)` | fixed width 125 + bold so values line up |
| `Label` values (`playerscore_textbox`, …) | `form.TextFor("model_field", StatValueStyle)` | one-way bound `TextBlock`; update = set `form.Model["field"]` |
| `hand_textbox` (multi-line card list) | `form.TextBoxFor("hand_text", multiline: true, isReadOnly: true)` | read-only multi-line; explicit `height = 150` |
| `PictureBox` card slots (fixed `Point`s, 71×96) | `form.Image("card_N")` in `HorizontalGroup`s | **no fixed size** — star-sized cells, scales with the window; undrawn slots visible-but-empty |
| `card_drawn` `PictureBox` | `form.Image("card_drawn")` | initialized to `Card.BackSlotName` PNG |
| `bonus_card1..4` `PictureBox` + `Click` | `form.Button(populateButtonContent: c => c.Image("bonus_N"), onClick: …)` | button content binds through the parent model; visibility via `Style.isVisibleModelName` (fixed 81×106 around the 71×96 image) |
| `hit_button` / `stay_button` | `form.Button("Hit"/"Stay", onClick: …)` | `Style { width = 110, height = 42, fontSize = 19 }` |
| `StatusStrip` + `ToolStripStatusLabel` (black bg, bold red) | `form.TextFor("status_text", style: …)` at the bottom | Avalonia has no StatusStrip; a bound `TextBlock` (auto-height) is the equivalent |
| `ImageList` of 65 preloaded `Image`s | `Dictionary<string, byte[]>` PNG cache + per-slot model fields | lazy: a slot is rendered the first time it is needed |
| `MessageBox.Show(Yes/No)` on Exit | `ExitConfirmWindow` via `form.DisplayChildForm(…, isDialog: true)` | modal child window |
| `AboutBox` form | `AboutWindow` via `form.DisplayChildForm(…, useIsolatedModelForThisChildForm: true)` | |
| `HighScoreForm` (table from `save_game.txt`) | `HighScoreWindow` child form with `TextBoxFor` | parsing shared via `BlackjackGame.LoadHighScoreEntries()` |
| `BackColor = ForestGreen` | `form._Extend_AccessHost(host => host.Background = …)` | escape-hatch API for raw Avalonia controls |
| `blackjack.ico` window icon | **not exposed** by `nac.Forms.Form` | known gap (§6) |
| Game flow (`Form1.cs` methods) | `nac.CardGame.Blackjack.BlackjackGame` engine | **shared by all three UIs** — the shell only forwards actions + renders state |

---

## 6. Known gaps / cleanup notes

1. **Keyboard shortcuts** — the WinForms menu has `Ctrl+N` (New Game), `Ctrl+U` (Undo),
   `Ctrl+E` (Exit). `nac.Forms.model.MenuItem` has only `Header`/`Action`/`Items` — no
   shortcut/gesture support. Workaround if needed later: extend `MenuItem` handling in
   `nac.Forms` (source repo `dotnetCoreAvaloniaNCForms`) or add a key handler via
   `_Extend_AccessHost`.
2. **Window icon** — `nac.Forms.Form` does not expose the Avalonia `Window.Icon`, so
   `blackjack.ico` cannot be set through the public API. Would need an `nac.Forms` enhancement
   or `_Extend_`-style access to the `Window`.
3. **NU1904 warning** — `nac.CardImage` references `System.Drawing.Common 4.7.0`
   (`PrivateAssets="all"`), which trips the known GHSA-rxg9-xrhp-64gj advisory at restore.
   Benign for this local app; the project's own `System.Drawing.Common 8.0.0` reference is what
   actually runs. These are the **2 baseline warnings** on every build.
4. **`Card` name collision** — `nac.CardGame.Card` (the struct) and `nac.CardImage.Card` (the
   image API) collide if both namespaces are imported. The code keeps `nac.CardImage.Card`
   **fully qualified** everywhere; do not add `using nac.CardImage;`.
5. **Initial-value ordering** — model fields must be set **before** the UI is built (bindings
   push the current model value at subscription time). `BuildUi` calls `RenderFromGame()` first.
6. **Percents need Grid containers** — `widthPercent`/`heightPercent` are only honored by
   `HorizontalGroup` / `VerticalGroup` / the host grid. The Stack variants silently ignore them.
7. **Vestigial `card_N_visible` model fields** — `RenderFromGame` still writes
   `form.Model["card_" + i + "_visible"]`, but the current card layout no longer reads them
   (cards are always visible, empty when undrawn; only the bonus cards use `isVisibleModelName`).
   These writes are harmless leftovers from the earlier "pack-left" design and can be deleted in
   a future cleanup. (`bonus_N_visible` **is** still used.)

---

## 7. Verification performed

- `Blackjack_csharp_Avalonia.csproj` on `net10.0-windows` + `nac.Forms 12.2.2.2` →
  **builds 0 errors** (2 benign NU1904 warnings).
- `nac.CardGame` + `nac.CardGame.Blackjack` → **build 0 warnings / 0 errors**.
- Engine behavioral harness (`engine_check`, headless, isolated temp dir) driving the real
  engine through the full flow → **39/39 checks pass**, repeated over random runs covering:
  initial state, hit/deal/stuck-at-21, stay → winner summary + stats, new-hand stats
  preservation, undo (both the score-too-low and the successful branches), bonus
  display/claim (−15 points, slot hides, card joins hand, index 55–64), save → load round-trip
  of all seven fields, and menu New Game.
- Card-image pipeline (`nac.CardImage` → PNG bytes) on .NET 10 → **all 65 slots render
  (`ok=65 fail=0`)**; `Card.BackSlotName` = `back_bj`, 71×96.
- WinForms + C++/CLI apps rewired to the shared engine → rebuild 0 errors; status bars restyled
  (black bg, bold red text) in both.
- **Card scaling proven** with a headless layout probe that mirrors the real 3-row structure and
  gives each card a realistic 71×96 PNG source: the drawn card is drawn at **12% of the window
  width at every size** (77×104 @ 640×480, 115×156 @ 960×640, 154×208 @ 1280×854), preserving
  the 71:96 aspect (`H=V=Stretch`, `Stretch.Uniform`). Bonus cards correctly stay fixed at
  71×96.
- **Smoke test**: launching the built exe and leaving it running for 8 s → window alive (no
  startup exception).