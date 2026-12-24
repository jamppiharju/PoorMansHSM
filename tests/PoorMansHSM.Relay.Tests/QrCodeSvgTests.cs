using System.Text.RegularExpressions;
using ZXing;
using ZXing.Common;
using ZXing.QrCode;

namespace PoorMansHSM.Relay.Tests;

public class QrCodeSvgTests
{
    [Theory]
    [InlineData("Ben")]
    [InlineData("Åsa 🔑")]
    public void Create_CanBeScanned(string alias)
    {
        var text = TestMessages.Encrypted(alias);

        Assert.Equal(text, Scan(QrCodeSvg.Create(text)));
    }

    private static string? Scan(QrCodeSvg qrCode)
    {
        const int scale = 4;
        var width = qrCode.Size * scale;
        var pixels = new byte[width * width];
        Array.Fill(pixels, (byte)255);

        foreach (Match run in Regex.Matches(qrCode.Path, @"M(\d+) (\d+)h(\d+)v1H(\d+)z"))
        {
            var x = int.Parse(run.Groups[1].Value) * scale;
            var y = int.Parse(run.Groups[2].Value) * scale;
            var length = int.Parse(run.Groups[3].Value) * scale;
            for (var row = y; row < y + scale; row++)
                Array.Fill(pixels, (byte)0, row * width + x, length);
        }

        var source = new RGBLuminanceSource(pixels, width, width, RGBLuminanceSource.BitmapFormat.Gray8);
        return new QRCodeReader().decode(new BinaryBitmap(new HybridBinarizer(source)))?.Text;
    }
}
