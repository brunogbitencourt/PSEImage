using PSEImage.Engine.Graph;
using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;

namespace PSEImage.Tests;

public class GraphExecutionValidationTests
{
    [Fact]
    public void NaoExecutaEnquantoFaltarImagemOuConexao()
    {
        var graph = new BlockGraph();
        var imageNode = new BlockNode(BlockType.ImageInput, 0, 0);
        var filterNode = new BlockNode(BlockType.Brightness, 100, 0);
        graph.AddNode(imageNode);
        graph.AddNode(filterNode);

        var executor = new GraphExecutor();
        var images = new Dictionary<Guid, ImageData>();

        Assert.False(executor.CanExecute(graph, images, out _));

        images[imageNode.Id] = new ImageData(1, 1);
        Assert.False(executor.CanExecute(graph, images, out _));

        Assert.True(graph.TryConnect(
            imageNode.Id, "output", filterNode.Id, "input", out _));
        Assert.True(executor.CanExecute(graph, images, out _));
    }

    [Fact]
    public void DevePreservarRamificacoesEPreviaDeBlocosSemSaida()
    {
        var graph = new BlockGraph();
        var imageNode = new BlockNode(BlockType.ImageInput, 0, 0);
        var a = new BlockNode(BlockType.Brightness, 100, 0);
        var b = new BlockNode(BlockType.Brightness, 100, 100);
        var displayA = new BlockNode(BlockType.Display, 200, 0);
        var displayB = new BlockNode(BlockType.Display, 200, 100);

        a.GetParameters<BrightnessParameters>().Value = 40;
        b.GetParameters<BrightnessParameters>().Value = -20;

        foreach (var node in new[] { displayB, a, imageNode, displayA, b })
            graph.AddNode(node);

        Assert.True(graph.TryConnect(imageNode.Id, "output", a.Id, "input", out _));
        Assert.True(graph.TryConnect(imageNode.Id, "output", b.Id, "input", out _));
        Assert.True(graph.TryConnect(a.Id, "output", displayA.Id, "input", out _));
        Assert.True(graph.TryConnect(b.Id, "output", displayB.Id, "input", out _));

        var image = new ImageData(1, 1);
        image.SetPixel(0, 0, 100);

        var result = new GraphExecutor().Execute(
            graph, new Dictionary<Guid, ImageData> { [imageNode.Id] = image });

        Assert.Equal(140, result.NodePreviews[displayA.Id].GetPixel(0, 0));
        Assert.Equal(80, result.NodePreviews[displayB.Id].GetPixel(0, 0));
        Assert.Empty(result.Outputs[displayA.Id]);
        Assert.Equal(100, image.GetPixel(0, 0));
    }
}
