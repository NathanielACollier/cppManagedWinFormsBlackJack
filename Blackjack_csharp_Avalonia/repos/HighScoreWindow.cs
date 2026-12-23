using System.Text;
using nac.CardGame.Blackjack;
using nac.Forms;
using nac.Forms.model;

namespace repos;

/*
 * The High Score child window (Game -> High Score List). Formatting only -
 * parsing lives in the engine (BlackjackGame.LoadHighScoreEntries), shared
 * by every high-score view.
 */
internal sealed class HighScoreWindow
{
    public void BuildUi(Form scores)
    {
        scores.Model["highscore_text"] = LoadHighScoreText();
        scores.Text("High Score List");
        scores.TextBoxFor("highscore_text",
            multiline: true,
            isReadOnly: true,
            style: new Style { height = 380 });
    }

    // Formats the engine's high-score entries like the WinForms
    // HighScoreForm.WriteScoreTable.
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