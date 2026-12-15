using nac.Forms;
using CardView.Models;

class Program
{
    static void Main(string[] args)
    {
        var viewModel = new CardViewModel();
        viewModel.CardNames = nac.CardImage.Card.GetSlotNames().ToList();
        viewModel.SelectedCardImage = null;

        var form = Form.NewForm();
        form.Title = "Card Image Viewer";
        form.DataContext = viewModel;

        form.HorizontalGroup(h =>
        {
            h.List<string>("CardNames",
                onSelectionChanged: selected =>
                {
                    if (selected != null && selected.Any())
                    {
                        var cardName = selected.First();
                        try
                        {
                            var image = nac.CardImage.Card.GetImage(cardName);
                            using var stream = new MemoryStream();
                            image.Save(stream, System.Drawing.Imaging.ImageFormat.Png);
                            viewModel.SelectedCardImage = stream.ToArray();
                        }
                        catch
                        {
                            viewModel.SelectedCardImage = null;
                        }
                    }
                },
                style: "width:300px; height:350px;");

            h.Image("SelectedCardImage",
                style: "width:150px; height:200px;");
        });

        form.Display(width: 600, height: 400);
    }
}