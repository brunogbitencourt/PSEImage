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
    public void DeveAjustarSegundaImagemAutomaticamenteComVizinhoMaisProximo()
    {
        var graph = new BlockGraph();
        var sourceA = new BlockNode(BlockType.ImageInput, 0, 0);
        var sourceB = new BlockNode(BlockType.ImageInput, 0, 100);
        var difference = new BlockNode(BlockType.ImageDifference, 200, 0);
        var displayB = new BlockNode(BlockType.Display, 200, 100);

        // As conexões são feitas em ordem inversa: a referência continua
        // sendo inputA por definição, e não a primeira conexão criada.
        foreach (var node in new[] { difference, displayB, sourceB, sourceA })
            graph.AddNode(node);

        Assert.True(graph.TryConnect(
            sourceB.Id, "output", difference.Id, "inputB", out _));
        Assert.True(graph.TryConnect(
            sourceA.Id, "output", difference.Id, "inputA", out _));
        Assert.True(graph.TryConnect(
            sourceB.Id, "output", displayB.Id, "input", out _));

        // A: 4x2, com todos os pixels iguais a 100.
        var imageA = new ImageData(4, 2);
        for (int y = 0; y < 2; y++)
            for (int x = 0; x < 4; x++)
                imageA.SetPixel(x, y, 100);

        // B: 2x1. Vizinho mais próximo aumenta para
        // [20, 20, 200, 200] em ambas as linhas.
        var imageB = new ImageData(2, 1);
        imageB.SetPixel(0, 0, 20);
        imageB.SetPixel(1, 0, 200);

        var inputs = new Dictionary<Guid, ImageData>
        {
            [sourceA.Id] = imageA,
            [sourceB.Id] = imageB
        };

        var executor = new GraphExecutor();

        var absolute = executor.Execute(graph, inputs);
        ImageData result = absolute.GetOutput(difference.Id, "output");

        Assert.Equal(4, result.Width);
        Assert.Equal(2, result.Height);

        // Resultado da diferença absoluta: |A - B|.
        for (int y = 0; y < 2; y++)
        {
            Assert.Equal(80, result.GetPixel(0, y));
            Assert.Equal(80, result.GetPixel(1, y));
            Assert.Equal(100, result.GetPixel(2, y));
            Assert.Equal(100, result.GetPixel(3, y));
        }

        difference.GetParameters<DifferenceParameters>().Mode = DifferenceMode.Saturated;
        var saturated = executor.Execute(graph, inputs);
        ImageData saturatedImage = saturated.GetOutput(difference.Id, "output");

        // A - B: valores negativos passam a zero.
        Assert.Equal(80, saturatedImage.GetPixel(0, 0));
        Assert.Equal(80, saturatedImage.GetPixel(1, 0));
        Assert.Equal(0, saturatedImage.GetPixel(2, 0));
        Assert.Equal(0, saturatedImage.GetPixel(3, 0));

        // A outra saída ligada à imagem B preserva dimensões originais.
        Assert.Same(imageB, saturated.NodePreviews[displayB.Id]);
        Assert.Equal(2, imageB.Width);
        Assert.Equal(1, imageB.Height);
        Assert.Equal(20, imageB.GetPixel(0, 0));
        Assert.Equal(200, imageB.GetPixel(1, 0));
        Assert.Equal(4, imageA.Width);
        Assert.Equal(2, imageA.Height);
    }

}
