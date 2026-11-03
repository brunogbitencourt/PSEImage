
using System.IO;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Desktop.Imaging;

public static class WpfImageAdapter
{
    public static ImageData LoadPng(string path)
    {
        using var stream = File.OpenRead(path);

        var decoder = new PngBitmapDecoder(
            stream,
            BitmapCreateOptions.PreservePixelFormat,
            BitmapCacheOption.OnLoad
        );

        BitmapSource source = decoder.Frames[0];

        // Padroniza os bytes recebidos em BGRA.
        // Isso NÃO realiza a conversão para cinza.
        var bitmap = new FormatConvertedBitmap(
            source,
            PixelFormats.Bgra32,
            null,
            0
        );

        int width = bitmap.PixelWidth;
        int height = bitmap.PixelHeight;

        int stride = checked(width * 4);
        byte[] pixels = new byte[checked(stride * height)];

        bitmap.CopyPixels(pixels, stride, 0);

        var result = new ImageData(width, height);
        var converter = new GrayscaleConverter();

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int index = y * stride + x * 4;

                byte blue = pixels[index];
                byte green = pixels[index + 1];
                byte red = pixels[index + 2];
                byte alpha = pixels[index + 3];

                // Conversão matemática implementada
                byte gray = converter.ConvertPixel(
                    red, green, blue
                );

                // Composição sobre fundo branco para PNG
                // que contenha transparência.
                byte finalGray = (byte)(
                    (gray * alpha +
                     255 * (255 - alpha) + 127) / 255
                );

                result.SetPixel(x, y, finalGray);
            }
        }

        return result;
    }

    public static BitmapSource ToBitmapSource(ImageData image)
    {
        int stride = image.Width;

        byte[] pixels = new byte[
            checked(stride * image.Height)
        ];

        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                pixels[y * stride + x] =
                    image.GetPixel(x, y);
            }
        }

        return BitmapSource.Create(
            image.Width,
            image.Height,
            96,
            96,
            PixelFormats.Gray8,
            null,
            pixels,
            stride
        );
    }

    public static void SavePng(string path, ImageData image)
    {
        BitmapSource bitmap = ToBitmapSource(image);

        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(bitmap));

        using var stream = File.Create(path);
        encoder.Save(stream);
    }
}
