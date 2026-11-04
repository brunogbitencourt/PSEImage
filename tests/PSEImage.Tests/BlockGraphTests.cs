
using PSEImage.Engine.Graph;
using PSEImage.Engine.Nodes;

namespace PSEImage.Tests;

public class BlockGraphTests
{
    [Fact]
    public void NaoDevePermitirConexaoCircular()
    {
        var graph = new BlockGraph();

        var a = new BlockNode(BlockType.Brightness, 0, 0);
        var b = new BlockNode(BlockType.Brightness, 100, 0);

        graph.AddNode(a);
        graph.AddNode(b);

        bool first = graph.TryConnect(
            a.Id, "output", b.Id, "input", out _);

        bool second = graph.TryConnect(
            b.Id, "output", a.Id, "input", out _);

        Assert.True(first);
        Assert.False(second);
        Assert.Single(graph.Connections);
    }
}
