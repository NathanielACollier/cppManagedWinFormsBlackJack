using nac.Forms;

namespace repos;

/*
 * The About child window (Help -> About). Self-contained: no game state.
 */
internal sealed class AboutWindow
{
    public void BuildUi(Form about)
    {
        about.Text("Blackjack");
        about.Text("Avalonia port using nac.Forms, nac.CardImage and the " +
                   "nac.CardGame.Blackjack engine.");
        about.Button("Close", onClick: async () => { about.Close(); });
    }
}