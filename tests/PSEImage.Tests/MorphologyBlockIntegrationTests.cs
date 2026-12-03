using PSEImage.Engine.Graph;
using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Tests;

public class MorphologyBlockIntegrationTests
{
    [Fact]
    public void CatalogoDeveCriarDoisBlocosComPortasEParametrosIndependentes()
    {
        var erosion = new BlockNode(BlockType.Erosion, 0, 0);
        var dilation = new BlockNode(BlockType.Dilation, 100, 0);

        foreach (var node in new[] { erosion, dilation })
        {
            Assert.Equal("input", Assert.Single(node.Definition.Inputs).Key);
            Assert.Equal("output", Assert.Single(node.Definition.Outputs).Key);
            Assert.Equal(3, node.GetParameters<MorphologyParameters>().Size);
            Assert.Equal(StructuringElementShape.Square,
                node.GetParameters<MorphologyParameters>().Shape);
        }

        erosion.GetParameters<MorphologyParameters>().SetSize(5);
        erosion.GetParameters<MorphologyParameters>()
            .SetShape(StructuringElementShape.Cross);

        Assert.Equal(5, erosion.GetParameters<MorphologyParameters>().Size);
        Assert.Equal(StructuringElementShape.Cross,
            erosion.GetParameters<MorphologyParameters>().Shape);
        Assert.Equal(3, dilation.GetParameters<MorphologyParameters>().Size);
        Assert.Equal(StructuringElementShape.Square,
            dilation.GetParameters<MorphologyParameters>().Shape);
    }

    [Fact]
    public void DeveExecutarImagemOtsuEDoisRamosMorfológicos()
    {
        var graph = new BlockGraph();
        var source = new BlockNode(BlockType.ImageInput, 0, 0);
        var otsu = new BlockNode(BlockType.Otsu, 100, 0);
        var erosion = new BlockNode(BlockType.Erosion, 200, 0);
        var dilation = new BlockNode(BlockType.Dilation, 200, 100);
        var displayErosion = new BlockNode(BlockType.Display, 300, 0);
        var displayDilation = new BlockNode(BlockType.Display, 300, 100);

        // Adiciona os nós fora da ordem de execução para validar o grafo.
        foreach (var node in new[]
            { displayDilation, erosion, otsu, displayErosion, dilation, source })
            graph.AddNode(node);

        Assert.True(graph.TryConnect(
            source.Id, "output", otsu.Id, "input", out _));
        Assert.True(graph.TryConnect(
            otsu.Id, "output", erosion.Id, "input", out _));
        Assert.True(graph.TryConnect(
            otsu.Id, "output", dilation.Id, "input", out _));
        Assert.True(graph.TryConnect(
            erosion.Id, "output", displayErosion.Id, "input", out _));
        Assert.True(graph.TryConnect(
            dilation.Id, "output", displayDilation.Id, "input", out _));

        var original = new ImageData(5, 5);
        original.SetPixel(2, 2, 200);

        var executor = new GraphExecutor();
        var results = executor.Execute(
            graph,
            new Dictionary<Guid, ImageData> { [source.Id] = original });

        ImageData binary = results.GetOutput(otsu.Id, "output");
        Assert.Equal(255, binary.GetPixel(2, 2));
        Assert.Equal(0, binary.GetPixel(0, 0));

        // Um pixel branco desaparece na erosão quadrada 3x3,
        // mas se transforma em uma região 3x3 na dilatação.
        ImageData eroded = results.GetOutput(erosion.Id, "output");
        ImageData dilated = results.GetOutput(dilation.Id, "output");

        Assert.Equal(0, eroded.GetPixel(2, 2));
        Assert.Equal(255, dilated.GetPixel(1, 1));
        Assert.Equal(255, dilated.GetPixel(2, 2));
        Assert.Equal(0, dilated.GetPixel(0, 0));

        Assert.Same(eroded, results.NodePreviews[displayErosion.Id]);
        Assert.Same(dilated, results.NodePreviews[displayDilation.Id]);
        Assert.Equal(200, original.GetPixel(2, 2));
    }

    [Fact]
    public void AlterarElementoEstruturanteDeveAtualizarResultadoDoBloco()
    {
        var node = new BlockNode(BlockType.Dilation, 0, 0);
        var settings = node.GetParameters<MorphologyParameters>();

        var image = new ImageData(5, 5);
        image.SetPixel(2, 2, 255);

        var processor = new DilationBlockProcessor();
        var inputs = new Dictionary<string, ImageData> { ["input"] = image };

        var square = processor.Process(node, inputs)["output"];
        Assert.Equal(255, square.GetPixel(1, 1));

        settings.SetShape(StructuringElementShape.Cross);
        var cross = processor.Process(node, inputs)["output"];

        Assert.Equal(0, cross.GetPixel(1, 1));
        Assert.Equal(255, cross.GetPixel(2, 1));

        settings.SetSize(5);
        var largeCross = processor.Process(node, inputs)["output"];
        Assert.Equal(255, largeCross.GetPixel(2, 0));
    }

    [Fact]
    public void BlocoSemEntradaNaoDeveExecutar()
    {
        var graph = new BlockGraph();
        var erosion = new BlockNode(BlockType.Erosion, 0, 0);
        graph.AddNode(erosion);

        var executor = new GraphExecutor();
        var inputs = new Dictionary<Guid, ImageData>();

        Assert.False(executor.CanExecute(graph, inputs, out string error));
        Assert.Contains("input", error);
        Assert.Throws<InvalidOperationException>(() =>
            executor.Execute(graph, inputs));
    }
}
