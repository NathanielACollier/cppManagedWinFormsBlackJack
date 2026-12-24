using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using nac.CardGame;
using nac.CardGame.Blackjack;
using nac.Forms;
using nac.Forms.model;

namespace repos;

/*
 * The main Blackjack window: a thin shell over the shared BlackjackGame
 * engine (nac.CardGame.Blackjack). ALL game rules and state live in the
 * engine; this class only:
 *   - builds the UI with nac.Forms relative stacks (no fixed positions),
 *   - forwards user actions to the engine (Hit / Stay / Undo / ...),
 *   - pushes engine state into the bound model (RenderFromGame),
 *   - maps Card.Index -> nac.CardImage slot name -> PNG bytes,
 *   - opens the High Score / About / Exit-confirm child windows.
 *
 * Layout vs the WinForms/C++ app (mirrors blackjack Form1's arrangement):
 *   - Top row: game stats as a grid of (label, value) pairs on the left
 *     (Computer Score / Computer Wins, Player Score / Player Wins, Card
 *     Count / None Wins) and the hand text on the right.
 *   - Middle row: the card table on the left - two rows of six (the card just
 *     drawn + card1..card5, then card6..card11) - and the bonus cards in a
 *     2x2 grid on the right.
 *   - Bottom row: Hit / Stay buttons (centered) and Number Games (right).
 *   - The WinForms StatusStrip becomes a bound TextBlock at the bottom,
 *     styled bold red on black.
 *   - nac.Forms 12.2 percent sizing (lib/PercentSizing.cs): a top-level
 *     child's heightPercent makes its host row a proportional (star) share of
 *     the window height; a child of a HorizontalGroup whose Style sets
 *     widthPercent makes that grid column a proportional share of the width.
 *     Percent values are proportional shares among siblings.
 *
 * NOTE: nac.CardImage.Card is referenced fully-qualified everywhere so the
 * unqualified name `Card` keeps resolving to the nac.CardGame.Card struct
 * (the two types would otherwise be ambiguous).
 */
internal sealed class BlackjackWindow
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

    // Fixed width + bold for the stat labels (the WinForms labels use
    // "Arial Black") so their values line up in a column.
    private static readonly Style StatLabelStyle = new Style
    {
        width = 125,
        fontWeight = Avalonia.Media.FontWeight.Bold,
    };

    // Fixed width for the bound stat values so the two label/value pairs in
    // each row line up in columns (WinForms positions them at fixed x).
    private static readonly Style StatValueStyle = new Style { width = 60 };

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

        // 3. Main content - mirrors the WinForms Form1 arrangement:
        //
        //        menu
        //   +----------------------------------------------+
        //   | Computer Score [n]  Computer Wins [n] | hand |
        //   | Player Score   [n]  Player Wins   [n] | text |
        //   | Card Count     [n]  None Wins     [n] |      |
        //   +----------------------------------------------+
        //   | [drawn][c1][c2][c3][c4][c5]  [b1][b2]        |
        //   | [c6] [c7][c8][c9][c10][c11]  [b3][b4]        |
        //   +----------------------------------------------+
        //   |          [Hit] [Stay]   Number Games [n]     |
        //   +----------------------------------------------+
        //   | status bar (bold red on black)               |
        //   +----------------------------------------------+
        //
        // The form's Host is a Grid, so each top-level call below adds one host
        // row. nac.Forms 12.2 percent sizing (lib/PercentSizing.cs): a child's
        // heightPercent makes its host row a proportional (star) share of the
        // window height, and a child of a HorizontalGroup whose Style sets
        // widthPercent makes that grid column a proportional share of the
        // width. NOTE: percents only work through the Grid-based containers
        // (HorizontalGroup / VerticalGroup / the host grid) - the Stack-based
        // HorizontalStack / VerticalStack ignore them.
        //
        //   rows    (heightPercent): stats/hand 30 | cards/bonus 42 | buttons 10
        //   columns (widthPercent):  stats 62 | hand 38          (top row)
        //                            cards 72 | bonus 28         (middle row)
        //                            spacer 38 | buttons 26 | games 36 (bottom)

        // ---- Top row: game stats (left) + hand text (right) -----------
        form.HorizontalGroup(top =>
        {
            // Stats: three rows of two (label, value) pairs, mirroring the
            // WinForms ComputerScore/ComputerWins/PlayerScore/PlayerWins/
            // CardCount/NoneWins label+value grid.
            top.VerticalStack(stats =>
            {
                stats.HorizontalStack(row =>
                {
                    row.Text("Computer Score", StatLabelStyle);
                    row.TextFor("computer_score", style: StatValueStyle);
                    row.Text("Computer Wins", StatLabelStyle);
                    row.TextFor("computer_wins", style: StatValueStyle);
                });
                stats.HorizontalStack(row =>
                {
                    row.Text("Player Score", StatLabelStyle);
                    row.TextFor("player_score", style: StatValueStyle);
                    row.Text("Player Wins", StatLabelStyle);
                    row.TextFor("player_wins", style: StatValueStyle);
                });
                stats.HorizontalStack(row =>
                {
                    row.Text("Card Count", StatLabelStyle);
                    row.TextFor("card_count", style: StatValueStyle);
                    row.Text("None Wins", StatLabelStyle);
                    row.TextFor("none_wins", style: StatValueStyle);
                });
            }, new Style { widthPercent = 62 });

            // Hand text (the WinForms hand_textbox), top right.
            top.VerticalStack(hand =>
            {
                hand.TextBoxFor("hand_text",
                    multiline: true,
                    isReadOnly: true,
                    style: new Style { height = 150 });
            }, new Style { widthPercent = 38 });
        }, style: new Style { heightPercent = 30 });

        // ---- Middle row: card table (left) + bonus cards (right) ------
        form.HorizontalGroup(mid =>
        {
            // Cards: two rows of six. Row 1 = the card just drawn + card1..5;
            // row 2 = card6..11. Undrawn slots stay visible but empty (the
            // engine sets the model to null -> a transparent image), exactly
            // like the WinForms PictureBoxes whose Image is left null.
            //
            // Grid-based (VerticalGroup/HorizontalGroup, NOT the Stack
            // variants) so the cells are star-sized and the cards scale with
            // the window: the two rows split the table's height (heightPercent
            // 50 each) and the six columns split each row's width (Avalonia's
            // Row/ColumnDefinition default to a 1* star share). The card
            // images carry no fixed width/height, so they stretch to fill
            // their cell - keeping the 71:96 aspect via Stretch.Uniform.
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

            // Bonus cards (click to claim) in a 2x2 grid, mirroring the
            // WinForms bonus_card1..4. Hidden until earned.
            mid.VerticalStack(bonus =>
            {
                for (int r = 0; r < 2; r++)
                {
                    int rowIndex = r;
                    bonus.HorizontalStack(row =>
                    {
                        for (int c = 0; c < 2; c++)
                        {
                            int which = rowIndex * 2 + c;
                            row.Button(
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
                }
            }, new Style { widthPercent = 28 });
        }, style: new Style { heightPercent = 42 });

        // ---- Bottom row: Hit/Stay (centered) + Number Games (right) ---
        form.HorizontalGroup(bottom =>
        {
            // Empty spacer column to push the buttons toward the center,
            // mirroring the WinForms positions (Hit ~40%, Stay ~57%).
            bottom.VerticalStack(spacer => { }, new Style { widthPercent = 38 });
            bottom.VerticalStack(buttons =>
            {
                buttons.HorizontalStack(row =>
                {
                    row.Button("Hit",
                        onClick: async () => { OnHit(); },
                        style: new Style { width = 110, height = 42, fontSize = 19 });
                    row.Button("Stay",
                        onClick: async () => { OnStay(); },
                        style: new Style { width = 110, height = 42, fontSize = 19 });
                });
            }, new Style { widthPercent = 26 });
            bottom.VerticalStack(games =>
            {
                games.HorizontalStack(row =>
                {
                    row.Text("Number Games", StatLabelStyle);
                    row.TextFor("number_games", style: StatValueStyle);
                });
            }, new Style { widthPercent = 36 });
        }, style: new Style { heightPercent = 10 });

        // Status line - the WinForms StatusStrip label, styled bold red on
        // black (both WinForms apps got this styling 2026-12-22 so status
        // messages are easy to spot). Auto-height so the black bar hugs the
        // single line of text exactly.
        form.TextFor("status_text",
            style: new Style
            {
                foregroundColor = Avalonia.Media.Colors.Red,
                backgroundColor = Avalonia.Media.Colors.Black,
                fontWeight = Avalonia.Media.FontWeight.Bold,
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
            setupChildForm: confirm => new ExitConfirmWindow(game, form).BuildUi(confirm),
            height: 220,
            width: 340,
            isDialog: true);
    }

    private void OnShowAbout()
    {
        form.DisplayChildForm(
            setupChildForm: about => new AboutWindow().BuildUi(about),
            height: 260,
            width: 420,
            useIsolatedModelForThisChildForm: true);
    }

    private void OnShowHighScores()
    {
        form.DisplayChildForm(
            setupChildForm: scores => new HighScoreWindow().BuildUi(scores),
            height: 520,
            width: 560,
            useIsolatedModelForThisChildForm: true);
    }
}