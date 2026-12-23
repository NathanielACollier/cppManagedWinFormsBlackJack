using System;
using repos;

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
        // nac.CardGame.Blackjack.BlackjackGame engine. BlackjackWindow (in the
        // repos namespace) is the main window; the High Score / About / Exit
        // child windows are separate classes in repos/ as well.
        var blackjack = new BlackjackWindow();
        blackjack.BuildUi(form);

        form.Title = "Blackjack";
        form.Display(height: 640, width: 960);
    }
}