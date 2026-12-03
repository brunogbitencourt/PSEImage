using PSEImage.Processing.Imaging;

namespace PSEImage.Processing.Operations;

/// <summary>
/// Aplica uma máscara de convolução 2D a uma imagem em escala de cinza.
/// Todos os cálculos usam a imagem ORIGINAL, sem sobrescrever pixels já lidos.
/// </summary>
public sealed class ConvolutionFilter
{
    public ImageData Apply(ImageData image, double[,] kernel, bool useAbsoluteValue = false)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(kernel);

        int kernelHeight = kernel.GetLength(0);
        int kernelWidth = kernel.GetLength(1);

        // Máscaras de dimensões ímpares possuem um pixel central bem definido.
        if (kernelHeight == 0 || kernelWidth == 0 ||
            kernelHeight % 2 == 0 || kernelWidth % 2 == 0)
        {
            throw new ArgumentException(
                "A máscara deve possuir dimensões positivas e ímpares.", nameof(kernel));
        }

        // Impede NaN/Infinito de contaminar a imagem resultante.
        foreach (double weight in kernel)
        {
            if (!double.IsFinite(weight))
                throw new ArgumentException(
                    "Os pesos da máscara devem ser números finitos.", nameof(kernel));
        }

        var output = new ImageData(image.Width, image.Height);

        // Os dois laços externos percorrem CADA pixel da imagem.
        for (int y = 0; y < image.Height; y++)
        {
            for (int x = 0; x < image.Width; x++)
            {
                // A máscara fica centralizada sobre a posição (x, y).
                double value = CalculateWindow(image, kernel, x, y);

                // O Laplaciano pode retornar valores negativos. O modo absoluto
                // mostra bordas dos dois sinais; sem ele, negativos viram zero.
                if (useAbsoluteValue)
                    value = Math.Abs(value);

                // ImageData armazena byte: é necessário limitar a [0, 255].
                double clipped = Math.Clamp(value, 0.0, 255.0);
                byte result = (byte)Math.Round(clipped, MidpointRounding.AwayFromZero);

                // Escreve em OUTRA imagem para não alterar as próximas janelas.
                output.SetPixel(x, y, result);
            }
        }

        return output;
    }

    private static double CalculateWindow(
        ImageData image, double[,] kernel, int px, int py)
    {
        int kernelHeight = kernel.GetLength(0);
        int kernelWidth = kernel.GetLength(1);
        int middleY = kernelHeight / 2;
        int middleX = kernelWidth / 2;
        double sum = 0.0;

        // Os dois laços internos percorrem cada peso da máscara.
        for (int i = 0; i < kernelHeight; i++)
        {
            for (int j = 0; j < kernelWidth; j++)
            {
                // Desloca a janela em torno do pixel atual (px, py).
                // Clamp replica as bordas quando a posição sai da imagem.
                int imageX = Math.Clamp(px + j - middleX, 0, image.Width - 1);
                int imageY = Math.Clamp(py + i - middleY, 0, image.Height - 1);

                // Convolução matemática: inverte a máscara nos dois eixos.
                // Para máscaras simétricas (média, Gaussiano, Laplaciano),
                // essa inversão não altera o resultado.
                double weight = kernel[
                    kernelHeight - 1 - i,
                    kernelWidth - 1 - j];

                // Soma ponderada: peso da máscara * intensidade do pixel.
                sum += weight * image.GetPixel(imageX, imageY);
            }
        }

        // Retorna a soma real, inclusive valores negativos ou > 255.
        return sum;
    }
}
