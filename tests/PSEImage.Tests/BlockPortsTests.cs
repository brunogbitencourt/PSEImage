using PSEImage.Engine.Graph;
using PSEImage.Engine.Nodes;

namespace PSEImage.Tests;

public class BlockPortsTests
{
    [Fact]
    public void CatalogoDeveDeclararPortasEParametros()
    {
        var image = new BlockNode(BlockType.ImageInput, 0, 0);
        var brightness = new BlockNode(BlockType.Brightness, 0, 0);
        var display = new BlockNode(BlockType.Display, 0, 0);

        Assert.Empty(image.Definition.Inputs);
        Assert.Single(image.Definition.Outputs);
        Assert.Single(brightness.Definition.Inputs);
        Assert.Single(brightness.Definition.Outputs);
        Assert.Single(display.Definition.Inputs);
        Assert.Empty(display.Definition.Outputs);

        Assert.IsType<BrightnessParameters>(brightness.Parameters);
        Assert.IsType<EmptyParameters>(image.Parameters);
    }

    [Fact]
    public void CadaNoPossuiParametrosIndependentes()
    {
        var first = new BlockNode(BlockType.Brightness, 0, 0);
        var second = new BlockNode(BlockType.Brightness, 0, 0);

        first.GetParameters<BrightnessParameters>().Value = 80;

        Assert.Equal(80, first.GetParameters<BrightnessParameters>().Value);
        Assert.Equal(0, second.GetParameters<BrightnessParameters>().Value);
    }

    [Fact]
    public void DeveRejeitarPortasInexistentes()
    {
        var graph = new BlockGraph();
        var image = new BlockNode(BlockType.ImageInput, 0, 0);
        var brightness = new BlockNode(BlockType.Brightness, 100, 0);
        var display = new BlockNode(BlockType.Display, 200, 0);

        graph.AddNode(image);
        graph.AddNode(brightness);
        graph.AddNode(display);

        Assert.False(graph.TryConnect(
            image.Id, "invalid", brightness.Id, "input", out _));

        Assert.False(graph.TryConnect(
            image.Id, "output", brightness.Id, "invalid", out _));

        Assert.False(graph.TryConnect(
            display.Id, "output", brightness.Id, "input", out _));

        Assert.False(graph.TryConnect(
            image.Id, "output", image.Id, "input", out _));

        Assert.Empty(graph.Connections);
    }

    [Fact]
    public void UmaSaidaPodeAlimentarMultiplosBlocos()
    {
        var graph = new BlockGraph();
        var source = new BlockNode(BlockType.ImageInput, 0, 0);
        var a = new BlockNode(BlockType.Brightness, 100, 0);
        var b = new BlockNode(BlockType.Brightness, 100, 100);

        graph.AddNode(source);
        graph.AddNode(a);
        graph.AddNode(b);

        Assert.True(graph.TryConnect(
            source.Id, "output", a.Id, "input", out _));

        Assert.True(graph.TryConnect(
            source.Id, "output", b.Id, "input", out _));

        Assert.False(graph.TryConnect(
            source.Id, "output", a.Id, "input", out _));

        Assert.Equal(2, graph.Connections.Count);
    }
}
