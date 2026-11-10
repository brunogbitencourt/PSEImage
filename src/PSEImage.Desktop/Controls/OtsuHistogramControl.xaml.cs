using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;

namespace PSEImage.Desktop.Controls;

/// <summary>
/// Visualiza o histograma (256 intensidades) e a linha do limiar de Otsu.
/// Não executa qualquer processamento de imagem.
/// </summary>
public partial class OtsuHistogramControl : UserControl
{
    private int[]? _histogram;
    private int _threshold;
    private bool _hasValidThreshold;

    public OtsuHistogramControl()
    {
        InitializeComponent();
    }

    public void SetHistogram(
        IReadOnlyList<int> histogram,
        int threshold,
        bool hasValidThreshold)
    {
        ArgumentNullException.ThrowIfNull(histogram);

        if (histogram.Count != 256)
            throw new ArgumentException(
                "O histograma deve conter 256 intensidades.", nameof(histogram));

        if (threshold is < 0 or > 255)
            throw new ArgumentOutOfRangeException(nameof(threshold));

        _histogram = histogram.ToArray();
        _threshold = threshold;
        _hasValidThreshold = hasValidThreshold;

        DrawHistogram();
    }

    public void Clear()
    {
        _histogram = null;
        HistogramCanvas.Children.Clear();
    }

    private void HistogramCanvas_SizeChanged(
        object sender, SizeChangedEventArgs e) => DrawHistogram();

    private void DrawHistogram()
    {
        HistogramCanvas.Children.Clear();

        if (_histogram is null)
            return;

        double width = HistogramCanvas.ActualWidth;
        double height = HistogramCanvas.ActualHeight;

        if (width <= 0 || height <= 0)
            return;

        int maxFrequency = _histogram.Max();
        double binWidth = width / 256.0;
        double usableHeight = Math.Max(0, height - 5);

        for (int intensity = 0; intensity < 256; intensity++)
        {
            int frequency = _histogram[intensity];
            if (frequency == 0)
                continue;

            double barHeight = maxFrequency > 0
                ? usableHeight * frequency / maxFrequency
                : 0;

            var bar = new Rectangle
            {
                Width = Math.Max(0.5, binWidth),
                Height = barHeight,
                Fill = Brushes.SlateGray,
                IsHitTestVisible = false
            };

            Canvas.SetLeft(bar, intensity * binWidth);
            Canvas.SetBottom(bar, 0);
            HistogramCanvas.Children.Add(bar);
        }

        if (_hasValidThreshold)
        {
            // Centraliza a linha na intensidade escolhida.
            double x = (_threshold + 0.5) * binWidth;

            var thresholdLine = new Line
            {
                X1 = x,
                X2 = x,
                Y1 = 0,
                Y2 = height,
                Stroke = Brushes.Red,
                StrokeThickness = 2.5,
                IsHitTestVisible = false
            };

            HistogramCanvas.Children.Add(thresholdLine);
        }
    }
}
