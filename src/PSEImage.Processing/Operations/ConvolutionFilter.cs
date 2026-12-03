using PSEImage.Processing.Imaging;
using System;
using System.Collections.Generic;
using System.Net.WebSockets;
using System.Text;

namespace PSEImage.Processing.Operations;

public sealed class ConvolutionFilter
{

    public ImageData Apply(ImageData img, double[,] kernel)
    {

        var output = new ImageData(img.Width, img.Height);
        var middle = (int)kernel.GetLength(0) / 2;
        var pCX = 0;
        var pCY = 0;

        for (int y=0; y<img.Height; y++)
        {
            for(int x=0; x<img.Width; x++)
            {
                //var pixel = CalculateWindow(img, kernel, x, y);
               

               


            }
        }


        throw new NotImplementedException();
    }

    private double CalculateWindow(ImageData img, double[,] kernel, int Px, int Py)
    {
        var middle = (int)kernel.GetLength(0) / 2;
        double pixelSum = 0.0;

        for (int i = 0; i < kernel.GetLength(1); i++)
            for (int j = 0; j < kernel.GetLength(1); j++)
            {
                // Encontra Pixal Correspondente na Imagem
                int valX = Math.Clamp(
                    Px + (j - middle),
                    0,
                    img.Width - 1
                );

                int valY = Math.Clamp(
                    Py + (i - middle),
                    0,
                    img.Height - 1
                );

                pixelSum += kernel[i, j] * img.GetPixel(valX, valY);
               
            }

        return 3;
    }
}
