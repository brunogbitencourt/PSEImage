
using PSEImage.Engine.Graph;
using PSEImage.Engine.Nodes;

namespace PSEImage.Tests;

public class BlockGraphRemovalTests
{
    [Fact]
    public void DeveRemoverNoEConexoesAssociadas()
    {
        var graph = new BlockGraph();

        var image = new BlockNode(
            BlockType.ImageInput, 0, 0);

        var brightness = new BlockNode(
            BlockType.Brightness, 200, 0);

        var display = new BlockNode(
            BlockType.Display, 400, 0);

        graph.AddNode(image);
        graph.AddNode(brightness);
        graph.AddNode(display);

        graph.TryConnect(
            image.Id, "output",
            brightness.Id, "input", out _);

        graph.TryConnect(
            brightness.Id, "output",
            display.Id, "input", out _);

        Assert.Equal(3, graph.Nodes.Count);
        Assert.Equal(2, graph.Connections.Count);

        // Remove o bloco intermediário.
        bool removed = graph.RemoveNode(brightness.Id);

        Assert.True(removed);

        // Os outros blocos permanecem.
        Assert.Equal(2, graph.Nodes.Count);
        Assert.Contains(image, graph.Nodes);
        Assert.Contains(display, graph.Nodes);

        // As conexões do bloco excluído desaparecem.
        Assert.Empty(graph.Connections);

        // Não é possível remover o mesmo nó duas vezes.
        Assert.False(graph.RemoveNode(brightness.Id));
    }
}
