using PSEImage.Processing.Imaging;

namespace PSEImage.Processing.Operations;

/// <summary>
/// Resultado completo do Otsu: imagem binária, histograma original
/// e limiar escolhido. Para imagens uniformes, HasValidThreshold é false.
/// </summary>
public sealed class OtsuResult
{
    public ImageData Image { get; }
    public int Threshold { get; }
    public bool HasValidThreshold { get; }
    public IReadOnlyList<int> Histogram { get; }

    public OtsuResult(
        ImageData image,
        int threshold,
        int[] histogram,
        bool hasValidThreshold)
    {
        ArgumentNullException.ThrowIfNull(image);
        ArgumentNullException.ThrowIfNull(histogram);

        if (histogram.Length != 256)
            throw new ArgumentException("O histograma deve ter 256 posições.", nameof(histogram));

        if (threshold is < 0 or > 255)
            throw new ArgumentOutOfRangeException(nameof(threshold));

        Image = image;
        Threshold = threshold;
        HasValidThreshold = hasValidThreshold;

        // Uma cópia impede que o histograma seja modificado após a execução.
        Histogram = Array.AsReadOnly((int[])histogram.Clone());
    }
}
