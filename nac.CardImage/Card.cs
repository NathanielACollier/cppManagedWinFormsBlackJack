using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Reflection;

namespace nac.CardImage;

public static class Card
{
    public const int SlotCount = 65;
    public const int BackSlot = 54;
    public const string BackSlotName = "back_bj";

    private static readonly string[] ValueOrder =
    {
        "ace", "two", "three", "four", "five", "six", "seven",
        "eight", "nine", "ten", "jack", "queen", "king"
    };

    private static readonly string[] SuitOrder = { "heart", "diamond", "spade", "club" };

    private static readonly string[] BonusNames =
    {
        "plus_one", "minus_one", "plus_two", "minus_two",
        "plus_three", "minus_three", "plus_four", "minus_four",
        "plus_five", "minus_five"
    };

    private static Assembly Assembly => typeof(Card).Assembly;

    public static List<string> GetCardList()
    {
        Assembly asm = typeof(Card).Assembly;

        var cardFiles = asm.GetManifestResourceNames()
                  .Where(name =>
                         name.EndsWith(".bmp", StringComparison.OrdinalIgnoreCase))
                  .ToList();

        return cardFiles;
    }

    public static IReadOnlyList<string> GetSlotNames()
    {
        var names = new string[SlotCount];

        int slot = 0;
        foreach (string value in ValueOrder)
        {
            foreach (string suit in SuitOrder)
            {
                names[slot++] = $"{value}_{suit}";
            }
        }

        names[slot++] = "joker_one";
        names[slot++] = "joker_two";

        for (; slot < BackSlot; slot++)
        {
            names[slot] = BackSlotName;
        }

        names[slot] = BackSlotName;
        slot++;

        for (; slot < SlotCount; slot++)
        {
            names[slot] = BonusNames[slot - BackSlot - 1];
        }

        return names;
    }

    public static System.Drawing.Image GetImage(string slotName)
    {
        // Try SVG first (higher quality), fall back to BMP
        string resourceName = GetCardList()
            .FirstOrDefault(name =>
                name.EndsWith("." + slotName + ".svg", StringComparison.OrdinalIgnoreCase));

        if (resourceName == null)
        {
            // Fall back to BMP
            resourceName = GetCardList()
                .FirstOrDefault(name =>
                    name.EndsWith("." + slotName + ".bmp", StringComparison.OrdinalIgnoreCase));
        }

        if (resourceName == null)
        {
            throw new ArgumentException(
                $"Card image [{slotName}] not found in {Assembly.GetName().Name}",
                nameof(slotName));
        }

        using var stream = Assembly.GetManifestResourceStream(resourceName);
        if (stream == null)
        {
            throw new InvalidOperationException(
                $"Resource [{resourceName}] could not be opened");
        }

        using var raw = new MemoryStream();
        stream.CopyTo(raw);

        byte[] bytes = raw.ToArray();
        var tempStream = new MemoryStream(bytes);
        
        // SVG files need special handling - they're XML, not raster images
        if (resourceName.EndsWith(".svg", StringComparison.OrdinalIgnoreCase))
        {
            // For SVG, we need to render it to a bitmap
            // For now, return a placeholder or use a SVG renderer
            // TODO: Add proper SVG rendering support
            throw new NotSupportedException(
                $"SVG rendering not yet implemented for [{resourceName}]");
        }
        
        var image = System.Drawing.Image.FromStream(tempStream);
        var result = new System.Drawing.Bitmap(image);
        image.Dispose();
        tempStream.Dispose();
        return result;
    }
}