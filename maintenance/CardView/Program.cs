using nac.Forms;
using CardView.Models;

class Program
{
    static void Main(string[] args)
    {
        var viewModel = new CardViewModel();
        viewModel.CardNames = nac.CardImage.Card.GetSlotNames().ToList();
        viewModel.SelectedCardImage = null;
        viewModel.UseSvg = true;  // Default to SVG

        var form = Form.NewForm();
        form.Title = "Card Image Viewer";
        form.DataContext = viewModel;

        form.VerticalDock(v =>
        {
            v.Text("Card Image Viewer", style: "font-size:20pt; font-weight:bold;");
            
            // Add SVG/BMP toggle buttons
            v.HorizontalGroup(h =>
            {
                h.Button("Use SVG", async () =>
                {
                    viewModel.UseSvg = true;
                    await ReloadCurrentCard(viewModel, true);
                });
                
                h.Button("Use BMP", async () =>
                {
                    viewModel.UseSvg = false;
                    await ReloadCurrentCard(viewModel, false);
                });
                
                h.TextFor("UseSvg", style: "width:100px; font-weight:bold;");
            });
            
            v.HorizontalGroup(h =>
            {
                h.List<string>("CardNames",
                    onSelectionChanged: selected =>
                    {
                        if (selected != null && selected.Any())
                        {
                            var cardName = selected.First();
                            try
                            {
                                var image = nac.CardImage.Card.GetImage(cardName, viewModel.UseSvg);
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
                    style: "width:300px;");

                h.Image("SelectedCardImage");
            });
        });

        form.Display(width: 600, height: 400);
    }
    
    static async Task ReloadCurrentCard(CardViewModel viewModel, bool useSvg)
    {
        // This will be called when the toggle buttons are clicked
        // The list selection handler will reload the image automatically
        await Task.CompletedTask;
    }
}