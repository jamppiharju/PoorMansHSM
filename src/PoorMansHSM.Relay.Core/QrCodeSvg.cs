using System.Text;
using ZXing;
using ZXing.QrCode;

namespace PoorMansHSM.Relay;

/// <summary>
/// Draws a QR code as an SVG path with one unit per module
/// </summary>
public sealed record QrCodeSvg(int Size, string Path)
{
    // Scanners need an empty border of four modules
    private const int Margin = 4;

    public static QrCodeSvg Create(string text)
    {
        var options = new QrCodeEncodingOptions { Margin = Margin };
        if (!text.All(char.IsAscii))
            options.CharacterSet = "UTF-8";

        // Asking for the smallest size gives one pixel per module
        var modules = new QRCodeWriter().encode(text, BarcodeFormat.QR_CODE, 0, 0, options.Hints);

        var path = new StringBuilder();
        for (var y = 0; y < modules.Height; y++)
        {
            for (var x = 0; x < modules.Width; x++)
            {
                if (!modules[x, y])
                    continue;

                var start = x;
                while (x < modules.Width && modules[x, y])
                    x++;
                path.Append($"M{start} {y}h{x - start}v1H{start}z");
            }
        }

        return new QrCodeSvg(modules.Width, path.ToString());
    }
}
