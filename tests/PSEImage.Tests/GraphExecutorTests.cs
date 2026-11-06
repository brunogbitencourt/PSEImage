
using PSEImage.Engine.Graph;
using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;

namespace PSEImage.Tests;

public class GraphExecutorTests
{
    [Fact]
    public void DeveExecutarFluxoDeProcessamento()
    {
        var graph = new BlockGraph();

        // Criamos os blocos fora da ordem de execução,
        // para testar a ordenação topológica.
        var display = new BlockNode(
            BlockType.Display, 400, 0);

        var brightness = new BlockNode(BlockType.Brightness, 200, 0);
        brightness.GetParameters<BrightnessParameters>().Value = 40;

        var imageNode = new BlockNode(
            BlockType.ImageInput, 0, 0);

        graph.AddNode(display);
        graph.AddNode(brightness);
        graph.AddNode(imageNode);

        // Imagem -> Brilho
        Assert.True(graph.TryConnect(
            imageNode.Id,
            "output",
            brightness.Id,
            "input",
            out _));

        // Brilho -> Exibição
        Assert.True(graph.TryConnect(
            brightness.Id,
            "output",
            display.Id,
            "input",
            out _));

        // Imagem de teste com um único pixel.
        var image = new ImageData(1, 1);
        image.SetPixel(0, 0, 100);

        var inputImages = new Dictionary<Guid, ImageData>
        {
            [imageNode.Id] = image
        };

        var executor = new GraphExecutor();

        var results = executor.Execute(
            graph, inputImages);

        // 100 + 40 = 140
        Assert.Equal(
            140,
            results.NodePreviews[display.Id].GetPixel(0, 0)
        );

        // O resultado pode ser consultado pela porta ou pela previa.
        Assert.Equal(140, results.GetOutput(brightness.Id, "output").GetPixel(0, 0));

        // A imagem original deve permanecer intacta.
        Assert.Equal(100, image.GetPixel(0, 0));
    }
}
