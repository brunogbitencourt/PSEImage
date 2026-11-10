using PSEImage.Processing.Imaging;

namespace PSEImage.Processing.Operations;

/// <summary>
/// Segmentação global de Otsu, implementada sem bibliotecas de processamento.
/// Em caso de imagem uniforme, adota-se a saída totalmente preta.
/// </summary>
public sealed class OtsuMethod
{
    public ImageData Apply(ImageData input) => Analyze(input).Image;

    public OtsuResult Analyze(ImageData input)
    {
        ArgumentNullException.ThrowIfNull(input);

        int[] histogram = new int[256];

        for (int y = 0; y < input.Height; y++)
        {
            for (int x = 0; x < input.Width; x++)
                histogram[input.GetPixel(x, y)]++;
        }

        long totalPixels = (long)input.Width * input.Height;
        long totalSum = 0;

        for (int intensity = 0; intensity < 256; intensity++)
            totalSum += (long)intensity * histogram[intensity];

        long class0Count = 0;
        long class0Sum = 0;
        double maxVariance = -1;
        int bestThreshold = 0;
        bool hasValidThreshold = false;

        // Tentar t = 255 deixaria a segunda classe vazia.
        for (int threshold = 0; threshold < 255; threshold++)
        {
            class0Count += histogram[threshold];
            class0Sum += (long)threshold * histogram[threshold];

            long class1Count = totalPixels - class0Count;
            if (class0Count == 0 || class1Count == 0)
                continue;

            double omega0 = (double)class0Count / totalPixels;
            double omega1 = (double)class1Count / totalPixels;

            double mean0 = (double)class0Sum / class0Count;
            double mean1 = (double)(totalSum - class0Sum) / class1Count;

            double difference = mean0 - mean1;
            double variance = omega0 * omega1 * difference * difference;

            // '>' mantém o primeiro limiar em caso de empate.
            if (variance > maxVariance)
            {
                maxVariance = variance;
                bestThreshold = threshold;
                hasValidThreshold = true;
            }
        }

        var output = new ImageData(input.Width, input.Height);

        for (int y = 0; y < input.Height; y++)
        {
            for (int x = 0; x < input.Width; x++)
            {
                byte pixel = input.GetPixel(x, y);
                byte result = hasValidThreshold && pixel > bestThreshold
                    ? (byte)255
                    : (byte)0;

                output.SetPixel(x, y, result);
            }
        }

        return new OtsuResult(
            output, bestThreshold, histogram, hasValidThreshold);
    }
}
