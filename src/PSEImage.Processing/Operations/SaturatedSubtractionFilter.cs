using PSEImage.Processing.Imaging;
using System;
using System.Collections.Generic;
using System.Diagnostics.Metrics;
using System.Text;

namespace PSEImage.Processing.Operations;

public sealed class SaturatedSubtractionFilter
{

    public ImageData Apply(ImageData img1, ImageData img2)
    {

        ArgumentNullException.ThrowIfNull(img1);
        ArgumentNullException.ThrowIfNull(img2);
        
        if (img1.Height != img2.Height || img1.Width != img2.Width)
            throw new ArgumentException("Subtração de imagens de tamanho diferentes.");

        var output = new ImageData(
           img1.Width,
           img1.Height
       );

        for (int y = 0; y < img1.Height; y++)
        {
            for (int x = 0; x < img1.Width; x++)
            {
                var saida = (img1.GetPixel(x, y) - img2.GetPixel(x, y));
                saida = Math.Clamp(saida, 0, 255);
                output.SetPixel(x, y, (byte) saida);
            }
        }

        return output;
    }

}