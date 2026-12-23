using nac.CardGame.Blackjack;
using nac.Forms;

namespace repos;

/*
 * The Exit-confirmation child window (Game -> Exit). Needs the engine to save
 * the match and the parent form to close it when the user confirms.
 */
internal sealed class ExitConfirmWindow
{
    private readonly BlackjackGame game;
    private readonly Form parentForm;

    public ExitConfirmWindow(BlackjackGame game, Form parentForm)
    {
        this.game = game;
        this.parentForm = parentForm;
    }

    public void BuildUi(Form confirm)
    {
        confirm.Text("Exit Blackjack ?");
        confirm.HorizontalStack(buttons =>
        {
            buttons.Button("Yes", onClick: async () =>
            {
                game.SaveGame();
                confirm.Close();
                parentForm.Close();
            });
            buttons.Button("No", onClick: async () => { confirm.Close(); });
        });
    }
}