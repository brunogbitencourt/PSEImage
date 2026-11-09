
using PSEImage.Engine.Graph;
using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;

namespace PSEImage.Tests;

public class ComplementBlockIntegrationTests
{
    [Fact]
    public void DeveExecutarComplementoNoGrafo()
    {
        var graph = new BlockGraph();

        var imageNode = new BlockNode(
            BlockType.ImageInput, 0, 0);

        var complement = new BlockNode(
            BlockType.Complement, 100, 0);

        var display = new BlockNode(
            BlockType.Display, 200, 0);

        graph.AddNode(imageNode);
        graph.AddNode(complement);
        graph.AddNode(display);

        Assert.True(graph.TryConnect(
            imageNode.Id, "output",
            complement.Id, "input", out _));

        Assert.True(graph.TryConnect(
            complement.Id, "output",
            display.Id, "input", out _));

        var image = new ImageData(2, 1);

        image.SetPixel(0, 0, 0);
        image.SetPixel(1, 0, 100);

        var images = new Dictionary<Guid, ImageData>
        {
            [imageNode.Id] = image
        };

        var executor = new GraphExecutor();

        var results = executor.Execute(graph, images);

        ImageData output = results.NodePreviews[display.Id];

        Assert.Equal(255, output.GetPixel(0, 0));
        Assert.Equal(155, output.GetPixel(1, 0));

        // A imagem original continua intacta.
        Assert.Equal(0, image.GetPixel(0, 0));
        Assert.Equal(100, image.GetPixel(1, 0));
    }
}
