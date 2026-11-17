using PSEImage.Engine.Graph;
using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;
using static PSEImage.Engine.Nodes.ImageDifferenceoParameters;

namespace PSEImage.Tests;

public class ImageDifferenceBlockIntegrationTests
{
    [Fact]
    public void CatalogoDeveDeclararDuasEntradasUmaSaidaEParametrosIndependentes()
    {
        var primeiro = new BlockNode(BlockType.ImageDifference, 0, 0);
        var segundo = new BlockNode(BlockType.ImageDifference, 100, 0);

        Assert.Equal(
            new[] { "inputA", "inputB" },
            primeiro.Definition.Inputs.Select(port => port.Key).ToArray());
        Assert.Equal(
            new[] { "output" },
            primeiro.Definition.Outputs.Select(port => port.Key).ToArray());

        Assert.Equal(
            DifferenceMode.Absolute,
            primeiro.GetParameters<DifferenceParameters>().Mode);

        segundo.GetParameters<DifferenceParameters>().Mode = DifferenceMode.Saturated;

        Assert.Equal(
            DifferenceMode.Absolute,
            primeiro.GetParameters<DifferenceParameters>().Mode);
        Assert.Equal(
            DifferenceMode.Saturated,
            segundo.GetParameters<DifferenceParameters>().Mode);
    }

    [Fact]
    public void DeveExecutarDoisRamosEAtualizarPreviaAoAlterarModo()
    {
        // Ordem de inserção não é topológica: testa também a execução do grafo.
        var graph = new BlockGraph();
        var display = new BlockNode(BlockType.Display, 300, 0);
        var difference = new BlockNode(BlockType.ImageDifference, 200, 0);
        var sourceB = new BlockNode(BlockType.ImageInput, 0, 100);
        var sourceA = new BlockNode(BlockType.ImageInput, 0, 0);

        foreach (var node in new[] { display, difference, sourceB, sourceA })
            graph.AddNode(node);

        // Inverte intencionalmente a ordem de criação das conexões.
        Assert.True(graph.TryConnect(
            sourceB.Id, "output", difference.Id, "inputB", out _));
        Assert.True(graph.TryConnect(
            sourceA.Id, "output", difference.Id, "inputA", out _));
        Assert.True(graph.TryConnect(
            difference.Id, "output", display.Id, "input", out _));

        var imagemA = new ImageData(2, 1);
        var imagemB = new ImageData(2, 1);
        imagemA.SetPixel(0, 0, 50);
        imagemA.SetPixel(1, 0, 200);
        imagemB.SetPixel(0, 0, 200);
        imagemB.SetPixel(1, 0, 40);

        var inputs = new Dictionary<Guid, ImageData>
        {
            [sourceA.Id] = imagemA,
            [sourceB.Id] = imagemB
        };

        var executor = new GraphExecutor();
        Assert.True(executor.CanExecute(graph, inputs, out _));

        // O modo padrão usa diferença absoluta: |50-200|, |200-40|.
        var absoluto = executor.Execute(graph, inputs);
        var outputAbsoluto = absoluto.GetOutput(difference.Id, "output");

        Assert.Equal(150, outputAbsoluto.GetPixel(0, 0));
        Assert.Equal(160, outputAbsoluto.GetPixel(1, 0));
        Assert.Same(outputAbsoluto, absoluto.NodePreviews[difference.Id]);
        Assert.Same(outputAbsoluto, absoluto.NodePreviews[display.Id]);
        Assert.Empty(absoluto.Outputs[display.Id]);

        // Reexecutar o mesmo grafo deve respeitar a configuração atual do nó.
        difference.GetParameters<DifferenceParameters>().Mode = DifferenceMode.Saturated;
        var saturado = executor.Execute(graph, inputs);
        var outputSaturado = saturado.GetOutput(difference.Id, "output");

        Assert.Equal(0, outputSaturado.GetPixel(0, 0));
        Assert.Equal(160, outputSaturado.GetPixel(1, 0));
        Assert.Same(outputSaturado, saturado.NodePreviews[display.Id]);

        // A execução não modifica os dados de entrada.
        Assert.Equal(50, imagemA.GetPixel(0, 0));
        Assert.Equal(200, imagemA.GetPixel(1, 0));
        Assert.Equal(200, imagemB.GetPixel(0, 0));
        Assert.Equal(40, imagemB.GetPixel(1, 0));
    }

    [Fact]
    public void NaoDeveExecutarQuandoFaltarUmaDasEntradasDoBloco()
    {
        var graph = new BlockGraph();
        var sourceA = new BlockNode(BlockType.ImageInput, 0, 0);
        var sourceB = new BlockNode(BlockType.ImageInput, 0, 100);
        var difference = new BlockNode(BlockType.ImageDifference, 200, 0);

        graph.AddNode(sourceA);
        graph.AddNode(sourceB);
        graph.AddNode(difference);

        Assert.True(graph.TryConnect(
            sourceA.Id, "output", difference.Id, "inputA", out _));

        var images = new Dictionary<Guid, ImageData>
        {
            [sourceA.Id] = new ImageData(1, 1),
            [sourceB.Id] = new ImageData(1, 1)
        };

        var executor = new GraphExecutor();

        Assert.False(executor.CanExecute(graph, images, out string error));
        Assert.Contains("inputB", error);
        Assert.Throws<InvalidOperationException>(() => executor.Execute(graph, images));

        Assert.True(graph.TryConnect(
            sourceB.Id, "output", difference.Id, "inputB", out _));
        Assert.True(executor.CanExecute(graph, images, out _));
    }

    [Fact]
    public void DevePropagarErroQuandoDimensoesDasImagensSaoDiferentes()
    {
        var graph = new BlockGraph();
        var sourceA = new BlockNode(BlockType.ImageInput, 0, 0);
        var sourceB = new BlockNode(BlockType.ImageInput, 0, 100);
        var difference = new BlockNode(BlockType.ImageDifference, 200, 0);

        graph.AddNode(sourceA);
        graph.AddNode(sourceB);
        graph.AddNode(difference);

        Assert.True(graph.TryConnect(
            sourceA.Id, "output", difference.Id, "inputA", out _));
        Assert.True(graph.TryConnect(
            sourceB.Id, "output", difference.Id, "inputB", out _));

        var inputs = new Dictionary<Guid, ImageData>
        {
            [sourceA.Id] = new ImageData(3, 2),
            [sourceB.Id] = new ImageData(2, 3)
        };

        Assert.Throws<ArgumentException>(() => new GraphExecutor().Execute(graph, inputs));
    }
}
