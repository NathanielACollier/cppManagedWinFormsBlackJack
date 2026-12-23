using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using nac.CardGame;

namespace nac.CardGame.Blackjack
{
    /// <summary>
    /// UI-independent blackjack game engine. Holds ALL game state and rules,
    /// ported verbatim from the WinForms Form1 game flow (Shuffle / Hit / Stay /
    /// Undo / bonus cards / winner + score calculation / high-score save+load).
    ///
    /// UI layers (WinForms, Avalonia/nac.Forms) are thin shells: they call the
    /// action methods (NewGame / Hit / Stay / Undo / ClaimBonus / SaveGame) and
    /// then read the read-only state properties (StatusMessage, HandText, the
    /// stat getters, DrawnCard, HandCards, BonusCards) to render. The engine has
    /// no dependency on any UI framework or on nac.CardImage - it exposes Card
    /// objects and the UI maps Card.Index to an image slot name.
    /// </summary>
    public class BlackjackGame
    {
        /// <summary>Length of the shuffled dealing deck (standard cards only).</summary>
        public const int DeckLength = 52;

        /// <summary>Number of hand card slots the UI shows (card1..card11).</summary>
        public const int HandSlotCount = 11;

        /// <summary>Number of bonus card slots (bonus_card1..bonus_card4).</summary>
        public const int BonusSlotCount = 4;

        private const string SaveGameFile = "save_game.txt";

        private enum PlayerType
        {
            PC = 0,
            COMPUTER = 1
        }

        private readonly Card[] sdeck;
        private readonly Player pc;
        private readonly Player computer;
        private readonly StringBuilder buffer = new StringBuilder();
        private readonly HighScoreEntry current_game;
        private readonly int[] bv;
        private readonly bool[] bonus_shown;
        private bool new_game_flag;

        // ---------------------------------------------------------- UI state

        /// <summary>The bottom status-bar message (empty when nothing to say).</summary>
        public string StatusMessage { get; private set; } = "";

        /// <summary>
        /// What the hand panel shows: the abbreviated card list while a hand is
        /// in progress, or the winner summary after a hand is decided.
        /// </summary>
        public string HandText { get; private set; } = "";

        public int PlayerScore => pc.GetTotalScore();
        public int PlayerWins => pc.GetGamesWon();
        public int ComputerScore => computer.GetTotalScore();
        public int ComputerWins => computer.GetGamesWon();
        public int NoneWins => pc.GetDrawCount();
        public int NumberGames => pc.GetGamesWon() + computer.GetGamesWon() + pc.GetDrawCount();

        /// <summary>Running total of the cards in the human hand.</summary>
        public int CardCount => pc.CountCards();

        /// <summary>
        /// The most recently drawn card (the "card drawn" box), or null when no
        /// card has been drawn yet - the UI then shows the card back.
        /// </summary>
        public Card? DrawnCard
        {
            get
            {
                return pc.GetNumCards() >= 1
                    ? (Card?)pc.GetCurrentCard()
                    : (Card?)null;
            }
        }

        /// <summary>
        /// The cards to show in the hand row (card1..card11). Mirrors the
        /// original DisplayCards(): slot i is shown once there are at least i+2
        /// cards, because the newest card is the "card drawn" one.
        /// </summary>
        public IReadOnlyList<Card> HandCards
        {
            get
            {
                var result = new List<Card>();
                int x = pc.GetNumCards();
                int count = Math.Max(0, Math.Min(HandSlotCount, x - 1));
                for (int i = 0; i < count; ++i)
                    result.Add(pc.GetHandCard(i));
                return result;
            }
        }

        /// <summary>
        /// The four bonus slots. Each entry is the bonus Card when that slot is
        /// currently offered, or null when it is hidden (not yet earned or
        /// already claimed). The UI maps Card.Index to the image slot name.
        /// </summary>
        public IReadOnlyList<Card?> BonusCards
        {
            get
            {
                var result = new List<Card?>();
                for (int i = 0; i < BonusSlotCount; ++i)
                {
                    if (bonus_shown[i])
                        result.Add(CardDeck.DeckCards[bv[i] - 1]);
                    else
                        result.Add((Card?)null);
                }
                return result;
            }
        }

        // --------------------------------------------------------- lifecycle

        public BlackjackGame()
        {
            sdeck = new Card[DeckLength];
            pc = new Player(false);
            computer = new Player(true);
            new_game_flag = false;
            bv = new int[BonusSlotCount];
            bonus_shown = new bool[BonusSlotCount];
            current_game = new HighScoreEntry();
            HandText = "";
            StatusMessage = "";
            Shuffle();
        }

        // ------------------------------------------------------------ actions

        /// <summary>Game menu -&gt; New Game: reset both seats and clear the table.</summary>
        public void NewGame()
        {
            SetupNewgame();
        }

        /// <summary>
        /// Hit button: start a new round if one just ended, otherwise deal a
        /// card (unless the hand must stay).
        /// </summary>
        public void Hit()
        {
            if (new_game_flag == true)
            {
                SetupNewgame();
                new_game_flag = false;
            }
            else
            {
                if (pc.CheckStay() == true)
                {
                    StatusMessage = "You cannot Draw anymore cards click stay";
                    return;
                }
            }
            StatusMessage = "";
            pc.Deal(sdeck, 1);
            HandText = pc.GetCardlist();
            DisplayBonus();
        }

        /// <summary>
        /// Stay button: finish the human hand, play out the computer's turn and
        /// decide the winner.
        /// </summary>
        public void Stay()
        {
            if (new_game_flag == true) return;
            pc.SetStay(true);
            while (computer.Turn() == false) computer.Deal(sdeck, 1);
            CalcWinner();
        }

        /// <summary>
        /// Game menu -&gt; Undo: remove the last card and deduct 10 points, when
        /// the rules allow it.
        /// </summary>
        public void Undo()
        {
            if (new_game_flag == true)
            {
                StatusMessage = "You cannot undo a move at this time";
                return;
            }
            if (pc.GetTotalScore() < 10)
            {
                StatusMessage = "Score is not high enough to undo last move";
                return;
            }
            if (pc.GetNumCards() <= 1)
            {
                StatusMessage = "Cannot Undo at this time to begin a new game Ctr-N";
                return;
            }
            StatusMessage = "Last Move Undone 10 points deducted from score";
            pc.Undo();
            HandText = pc.GetCardlist();
            ResetBonuses();
            DisplayBonus();
        }

        /// <summary>
        /// Click a bonus card: claim it (adds the bonus card to the hand and
        /// deducts 15 points), when the hand is not full.
        /// </summary>
        public void ClaimBonus(int which)
        {
            if (pc.GetNumCards() >= 12)
            {
                StatusMessage = "You cannot Draw anymore cards click stay";
                return;
            }
            pc.UpdateScore(-15);
            pc.AddCard(CardDeck.DeckCards[bv[which] - 1]);
            bonus_shown[which] = false;
            HandText = pc.GetCardlist();
        }

        /// <summary>Game menu -&gt; Exit: persist the current match to save_game.txt.</summary>
        public void SaveGame()
        {
            current_game.ComputerScore = computer.GetTotalScore();
            current_game.ComputerWin = computer.GetGamesWon();
            current_game.Date = "Day, Month 00, 0000";
            current_game.NoneWin = pc.GetDrawCount();
            current_game.PlayerName = "Player Name";
            current_game.PlayerScore = pc.GetTotalScore();
            current_game.PlayerWin = pc.GetGamesWon();

            WriteSaveGame();
        }

        // ---------------------------------------------------- high score load

        /// <summary>
        /// Reads the saved games from save_game.txt. Each record is three
        /// lines: the date, the player name, then five space separated numbers
        /// (player score, computer score, player wins, computer wins, none
        /// wins). On a read/parse error the entries parsed so far are returned.
        /// Shared by every UI's high-score view.
        /// </summary>
        public static List<HighScoreEntry> LoadHighScoreEntries()
        {
            var saveGameList = new List<HighScoreEntry>();
            try
            {
                if (File.Exists(SaveGameFile))
                {
                    using (StreamReader fin = new StreamReader(SaveGameFile))
                    {
                        string line;
                        while ((line = fin.ReadLine()) != null)
                        {
                            HighScoreEntry entry = new HighScoreEntry();
                            entry.Date = line;
                            entry.PlayerName = fin.ReadLine() ?? "";

                            string scores = fin.ReadLine();
                            if (scores == null)
                            {
                                break; // Incomplete record.
                            }

                            // netstandard2.0 only has the char[] overload of
                            // Split(char, StringSplitOptions).
                            string[] parts = scores.Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                            if (parts.Length < 5)
                            {
                                break; // Incomplete record.
                            }

                            entry.PlayerScore = int.Parse(parts[0]);
                            entry.ComputerScore = int.Parse(parts[1]);
                            entry.PlayerWin = int.Parse(parts[2]);
                            entry.ComputerWin = int.Parse(parts[3]);
                            entry.NoneWin = int.Parse(parts[4]);

                            saveGameList.Add(entry);
                        }
                    }
                }
            }
            catch
            {
                // If the file cannot be read, show whatever was parsed so far.
            }
            return saveGameList;
        }

        // -------------------------------------------------- private plumbing

        private void SetupNewgame()
        {
            pc.NewGame();
            computer.NewGame();
            ResetBonuses();
        }

        private void ResetBonuses()
        {
            for (int i = 0; i < BonusSlotCount; ++i)
                bonus_shown[i] = false;
        }

        private void DisplayBonus()
        {
            int pscore = pc.CountCards();
            if (pscore >= 15)
            {
                bonus_shown[0] = true;
                bv[0] = RNUM(55, 64);
            }
            if (pscore >= 30)
            {
                bonus_shown[1] = true;
                bv[1] = RNUM(55, 64);
            }
            if (pscore >= 45)
            {
                bonus_shown[2] = true;
                bv[2] = RNUM(55, 64);
            }
            if (pscore >= 60)
            {
                bonus_shown[3] = true;
                bv[3] = RNUM(55, 64);
            }
        }

        private void CalcWinner()
        {
            int player_score = pc.CountCards();
            int computer_score = computer.CountCards();
            int winner = 0;

            if (player_score <= 21 && computer_score <= 21)
            {
                if (player_score == 21 && computer_score == 21) winner = 0;
                else if (player_score == 21 && computer_score < 21) winner = 1;
                else if (player_score < 21 && computer_score == 21) winner = 2;
                else if (player_score < 21 && computer_score < 21)
                {
                    if (player_score > computer_score) winner = 1;
                    else if (player_score == computer_score) winner = 0;
                    else winner = 2;
                }
            }
            else
            {
                if (player_score > 21 && computer_score == 21) winner = 2;
                else if (player_score == 21 && computer_score > 21) winner = 1;
                else if (player_score < 21 && computer_score > 21) winner = 1;
                else if (player_score > 21 && computer_score < 21) winner = 2;
                else winner = 0;
            }

            if (winner == 1) pc.SetGamesWon(pc.GetGamesWon() + 1);
            if (winner == 2) computer.SetGamesWon(computer.GetGamesWon() + 1);
            if (winner == 0) pc.SetDrawCount(pc.GetDrawCount() + 1);

            CalcScore(winner);

            switch (winner) { case 1: OutWinner(1); break; case 2: OutWinner(2); break; case 0: OutWinner(3); break; }

            new_game_flag = true;
            Shuffle();
        }

        private void OutWinner(int x)
        {
            buffer.Clear();
            switch (x)
            {
                case 1:
                    buffer.Append("Winner:           Player\n");
                    buffer.Append("Computers Cards:  " + computer.GetCardlist() + "\n");
                    buffer.Append("Computers Points: " + computer.CountCards() + "\n");
                    buffer.Append("Computers Score:  " + computer.GetTotalScore() + "\n");
                    buffer.Append("Computer Wins:    " + computer.GetGamesWon() + "\n");
                    break;
                case 2:
                    buffer.Append("Winner:           Computer\n");
                    buffer.Append("Computers Cards:  " + computer.GetCardlist() + "\n");
                    buffer.Append("Computers Points: " + computer.CountCards() + "\n");
                    buffer.Append("Computers Score:  " + computer.GetTotalScore() + "\n");
                    buffer.Append("Computer Wins:    " + computer.GetGamesWon() + "\n");
                    break;
                case 3:
                    buffer.Append("Winner:           None\n");
                    buffer.Append("Computers Cards:  " + computer.GetCardlist() + "\n");
                    buffer.Append("Computers Points: " + computer.CountCards() + "\n");
                    buffer.Append("Computers Score:  " + computer.GetTotalScore() + "\n");
                    buffer.Append("Computer Wins:    " + computer.GetGamesWon() + "\n");
                    break;
            }
            StatusMessage = " Press Hit to start new game ";
            HandText = buffer.ToString();
            buffer.Clear();
        }

        private int CurrentGameScore(PlayerType id)
        {
            int score = 0;
            switch (id)
            {
                case PlayerType.PC:
                    score = (pc.GetGamesWon() - computer.GetGamesWon());
                    if (score <= 0)
                    {
                        score = 21;
                    }
                    else
                    {
                        score *= 21;
                    }
                    break;
                case PlayerType.COMPUTER:
                    score = (computer.GetGamesWon() - pc.GetGamesWon());
                    if (score <= 0)
                    {
                        score = 21;
                    }
                    else
                    {
                        score *= 21;
                    }
                    break;
                default:
                    return 0;
            }
            return score;
        }

        private void CalcScore(int winner)
        {
            int pcs = pc.GetTotalScore();
            int ccs = computer.GetTotalScore();
            int pcc = pc.CountCards();
            int ccc = computer.CountCards();

            if (winner == 1) pc.SetTotalScore(pcs + CurrentGameScore(PlayerType.PC));
            if (winner == 2) computer.SetTotalScore(ccs + CurrentGameScore(PlayerType.COMPUTER));
            if (winner == 0)
            {
                pc.SetTotalScore(pcs - ((pcc > 21) ? (21 - pcc) : 0));
                computer.SetTotalScore(ccs - ((ccc > 21) ? (21 - ccc) : 0));
            }
        }

        private void Shuffle()
        {
            int cur_card = 0;
            int prev_card = 0;

            for (int i = RNUM(1, 50); i < 50; ++i)
            {
                for (int j = 0; j < DeckLength; ++j)
                {
                    while (cur_card == prev_card)
                    {
                        cur_card = RNUM(0, DeckLength - 1);
                    }
                    sdeck[j] = CardDeck.DeckCards[cur_card];
                    prev_card = cur_card;
                }
            }
        }

        private void WriteSaveGame()
        {
            try
            {
                using (StreamWriter fout = new StreamWriter(SaveGameFile, true))
                {
                    fout.WriteLine(current_game.Date);
                    fout.WriteLine(current_game.PlayerName);
                    fout.WriteLine($"{current_game.PlayerScore} {current_game.ComputerScore} {current_game.PlayerWin} {current_game.ComputerWin} {current_game.NoneWin}");
                }
            }
            catch
            {
                // The file should open but if it doesn't, usually some kind of hardware problem do something here
            }
        }

        // A single shared Random. Allocating a new Random() per call is slow,
        // and on .NET Framework consecutive instances created within the same
        // clock tick get the same seed and return the same value - which made
        // Shuffle()'s "redraw until different" loop spin and froze the UI for
        // about a second on Stay. One well-seeded instance is fast and correct
        // on every runtime.
        private static readonly Random rng = new Random();

        private static int RNUM(int min, int max)
        {
            return rng.Next(min, max + 1);
        }
    }
}