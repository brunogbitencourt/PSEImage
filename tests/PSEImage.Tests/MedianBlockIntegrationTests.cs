using PSEImage.Engine.Graph;
using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;

namespace PSEImage.Tests;

public class MedianBlockIntegrationTests
{
    [Fact]
    public void DeveExecutarFluxoImagemMedianaExibicao()
    {
        var graph = new BlockGraph();
        var inputNode = new BlockNode(BlockType.ImageInput, 0, 0);
        var filterNode = new BlockNode(BlockType.Convolution, 160, 0);
        var displayNode = new BlockNode(BlockType.Display, 320, 0);

        // Verifica que o seletor existente usa outro algoritmo sem alterar
        // o motor do grafo nem criar novas portas.
        var parameters = filterNode.GetParameters<ConvolutionParameters>();
        parameters.ApplyPreset(ConvolutionPreset.Median);

        graph.AddNode(displayNode);
        graph.AddNode(filterNode);
        graph.AddNode(inputNode);

        Assert.True(graph.TryConnect(
            inputNode.Id, "output", filterNode.Id, "input", out _));
        Assert.True(graph.TryConnect(
            filterNode.Id, "output", displayNode.Id, "input", out _));

        var image = new ImageData(3, 3);
        for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
                image.SetPixel(x, y, 50);

        image.SetPixel(1, 1, 255);

        var images = new Dictionary<Guid, ImageData> { [inputNode.Id] = image };
        var executor = new GraphExecutor();

        // Mediana substitui o ruído isolado pelo valor dos vizinhos.
        var medianResult = executor.Execute(graph, images);
        ImageData medianImage = medianResult.GetOutput(filterNode.Id, "output");

        Assert.Equal(50, medianImage.GetPixel(1, 1));
        Assert.Same(medianImage, medianResult.NodePreviews[displayNode.Id]);

        // Mesmo bloco, outra operação: média de (8*50+255)/9 = 72,78 -> 73.
        parameters.ApplyPreset(ConvolutionPreset.Mean);

        var meanResult = executor.Execute(graph, images);
        Assert.Equal(73, meanResult.GetOutput(filterNode.Id, "output").GetPixel(1, 1));

        // Fonte não foi alterada pela mediana nem pela convolução.
        Assert.Equal(255, image.GetPixel(1, 1));
    }

    [Fact]
    public void MedianaDeveAceitarTamanhosDeJanelaESerIndependentePorNo()
    {
        var nodeA = new BlockNode(BlockType.Convolution, 0, 0);
        var nodeB = new BlockNode(BlockType.Convolution, 100, 0);
        var a = nodeA.GetParameters<ConvolutionParameters>();
        var b = nodeB.GetParameters<ConvolutionParameters>();

        a.ApplyPreset(ConvolutionPreset.Laplacian);
        Assert.True(a.UseAbsoluteValue);

        a.ApplyPreset(ConvolutionPreset.Median);
        Assert.False(a.UseAbsoluteValue);
        Assert.Equal(3, a.Size);

        // Mediana usa apenas o tamanho da janela, não os pesos.
        foreach (int size in new[] { 5, 7, 9, 11 })
        {
            a.Resize(size);
            Assert.Equal(ConvolutionPreset.Median, a.Preset);
            Assert.Equal(size, a.Size);
        }

        Assert.Equal(ConvolutionPreset.Custom, b.Preset);
        Assert.Equal(3, b.Size);
        Assert.Equal(1.0, b.Kernel[1, 1]);

        // Voltando para Gaussiano, gera os pesos correspondentes ao tamanho.
        a.ApplyPreset(ConvolutionPreset.Gaussian);
        Assert.Equal(ConvolutionPreset.Gaussian, a.Preset);
        Assert.Equal(11, a.Size);
        Assert.InRange(Math.Abs(a.Kernel.Cast<double>().Sum() - 1), 0, 1e-10);
    }

    [Fact]
    public void MedianaDeveIgnorarOsPesosDoKernelArmazenado()
    {
        var node = new BlockNode(BlockType.Convolution, 0, 0);
        var parameters = node.GetParameters<ConvolutionParameters>();

        // Uma máscara toda zero, se usada como convolução, produziria preto.
        parameters.ApplyPreset(ConvolutionPreset.Custom);
        for (int y = 0; y < parameters.Size; y++)
            for (int x = 0; x < parameters.Size; x++)
                parameters.SetWeight(y, x, 0);

        parameters.ApplyPreset(ConvolutionPreset.Median);

        var source = new ImageData(1, 1);
        source.SetPixel(0, 0, 211);

        var result = new ConvolutionBlockProcessor().Process(
            node,
            new Dictionary<string, ImageData> { ["input"] = source });

        // Se a convolução com kernel zero tivesse sido executada, seria 0.
        Assert.Equal(211, result["output"].GetPixel(0, 0));
    }
}
