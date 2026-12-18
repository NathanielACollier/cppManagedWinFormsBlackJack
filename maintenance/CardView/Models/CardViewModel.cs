using nac.ViewModelBase;

namespace CardView.Models;

public class CardViewModel : ViewModelBase
{
    public List<string> CardNames
    {
        get => GetValue(() => CardNames);
        set => SetValue(() => CardNames, value);
    }

    public byte[] SelectedCardImage
    {
        get => GetValue(() => SelectedCardImage);
        set => SetValue(() => SelectedCardImage, value);
    }

    public bool UseSvg
    {
        get => GetValue(() => UseSvg);
        set => SetValue(() => UseSvg, value);
    }
}
