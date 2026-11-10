using PSEImage.Engine.Graph;
using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Tests;

public class OtsuBlockIntegrationTests
{
    [Fact]
    public void DeveExibirImagemBinariaEManterHistogramaComoDiagnostico()
    {
        var graph = new BlockGraph();

        var source = new BlockNode(BlockType.ImageInput, 0, 0);
        var otsu = new BlockNode(BlockType.Otsu, 100, 0);
        var display = new BlockNode(BlockType.Display, 200, 0);

        graph.AddNode(source);
        graph.AddNode(otsu);
        graph.AddNode(display);

        Assert.True(graph.TryConnect(
            source.Id, "output", otsu.Id, "input", out _));
        Assert.True(graph.TryConnect(
            otsu.Id, "output", display.Id, "input", out _));

        var image = new ImageData(2, 1);
        image.SetPixel(0, 0, 20);
        image.SetPixel(1, 0, 180);

        var results = new GraphExecutor().Execute(
            graph,
            new Dictionary<Guid, ImageData> { [source.Id] = image });

        Assert.Equal(0, results.GetOutput(otsu.Id, "output").GetPixel(0, 0));
        Assert.Equal(255, results.NodePreviews[display.Id].GetPixel(1, 0));

        Assert.True(results.TryGetDiagnostic<OtsuResult>(
            otsu.Id, out var diagnostics));

        Assert.NotNull(diagnostics);
        Assert.Equal(20, diagnostics.Threshold);
        Assert.True(diagnostics.HasValidThreshold);
        Assert.Equal(1, diagnostics.Histogram[20]);
        Assert.Equal(1, diagnostics.Histogram[180]);

        Assert.False(results.TryGetDiagnostic<OtsuResult>(
            display.Id, out _));
    }
}
