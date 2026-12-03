using PSEImage.Engine.Graph;
using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;

namespace PSEImage.Tests;

public class ConvolutionBlockIntegrationTests
{
    [Fact]
    public void DeveExecutarImagemConvolucaoEExibicaoComResultadoCorreto()
    {
        var graph = new BlockGraph();
        var source = new BlockNode(BlockType.ImageInput, 0, 0);
        var convolution = new BlockNode(BlockType.Convolution, 100, 0);
        var display = new BlockNode(BlockType.Display, 200, 0);

        // Adiciona fora da ordem topológica de propósito.
        graph.AddNode(display);
        graph.AddNode(convolution);
        graph.AddNode(source);

        Assert.True(graph.TryConnect(
            source.Id, "output", convolution.Id, "input", out _));
        Assert.True(graph.TryConnect(
            convolution.Id, "output", display.Id, "input", out _));

        var image = new ImageData(3, 3);
        image.SetPixel(1, 1, 90);

        var input = new Dictionary<Guid, ImageData> { [source.Id] = image };
        var executor = new GraphExecutor();

        Assert.True(executor.CanExecute(graph, input, out _));

        var first = executor.Execute(graph, input);
        ImageData smoothed = first.GetOutput(convolution.Id, "output");

        // Média 3x3: único pixel de valor 90 -> 10 no centro.
        Assert.Equal(10, smoothed.GetPixel(1, 1));
        Assert.Equal(10, first.NodePreviews[display.Id].GetPixel(1, 1));

        // Edita o mesmo bloco para uma máscara identidade sem refazer o grafo.
        var settings = convolution.GetParameters<ConvolutionParameters>();
        settings.ApplyPreset(ConvolutionPreset.Custom);

        for (int y = 0; y < 3; y++)
            for (int x = 0; x < 3; x++)
                settings.SetWeight(y, x, y == 1 && x == 1 ? 1 : 0);

        var second = executor.Execute(graph, input);
        Assert.Equal(90, second.GetOutput(convolution.Id, "output").GetPixel(1, 1));
        Assert.Equal(90, second.NodePreviews[display.Id].GetPixel(1, 1));

        // A imagem de entrada não foi alterada pelos processamentos.
        Assert.Equal(90, image.GetPixel(1, 1));
    }

    [Fact]
    public void CadaBlocoTemSeusPropriosPesosEConfiguracao()
    {
        var first = new BlockNode(BlockType.Convolution, 0, 0);
        var second = new BlockNode(BlockType.Convolution, 100, 0);

        var a = first.GetParameters<ConvolutionParameters>();
        var b = second.GetParameters<ConvolutionParameters>();

        Assert.Equal(ConvolutionPreset.Mean, a.Preset);
        Assert.Equal(3, a.Size);

        a.SetWeight(1, 1, -3);
        Assert.Equal(ConvolutionPreset.Custom, a.Preset);
        Assert.Equal(1.0 / 9.0, b.Kernel[1, 1], precision: 10);

        a.Resize(5);
        Assert.Equal(5, a.Size);
        Assert.Equal(-3, a.Kernel[2, 2]);
        Assert.Equal(3, b.Size);

        a.Resize(3);
        Assert.Equal(-3, a.Kernel[1, 1]);

        b.ApplyPreset(ConvolutionPreset.Laplacian);
        Assert.Equal(3, b.Size);
        Assert.True(b.UseAbsoluteValue);
        Assert.Equal(ConvolutionPreset.Laplacian, b.Preset);

        b.ApplyPreset(ConvolutionPreset.Gaussian);
        b.Resize(11);
        Assert.Equal(11, b.Size);
        Assert.False(b.UseAbsoluteValue);
        Assert.Equal(ConvolutionPreset.Gaussian, b.Preset);
    }

    [Fact]
    public void NaoDeveExecutarSeEntradaDaConvolucaoNaoEstiverConectada()
    {
        var graph = new BlockGraph();
        var image = new BlockNode(BlockType.ImageInput, 0, 0);
        var convolution = new BlockNode(BlockType.Convolution, 100, 0);

        graph.AddNode(image);
        graph.AddNode(convolution);

        var images = new Dictionary<Guid, ImageData>
        {
            [image.Id] = new ImageData(1, 1)
        };

        var executor = new GraphExecutor();

        Assert.False(executor.CanExecute(graph, images, out var error));
        Assert.Contains("input", error);
        Assert.Throws<InvalidOperationException>(
            () => executor.Execute(graph, images));
    }

    [Fact]
    public void MudancaDePresetDevePreencherMascaraCorretamente()
    {
        var p = new ConvolutionParameters();

        p.ApplyPreset(ConvolutionPreset.Gaussian);
        Assert.Equal(4.0 / 16.0, p.Kernel[1, 1], precision: 10);
        Assert.Equal(1.0 / 16.0, p.Kernel[0, 0], precision: 10);

        p.ApplyPreset(ConvolutionPreset.Laplacian);
        Assert.Equal(4.0, p.Kernel[1, 1]);
        Assert.Equal(-1.0, p.Kernel[0, 1]);
        Assert.Equal(0.0, p.Kernel[0, 0]);

        // O Laplaciano pode crescer sem perder a resposta zero a regiões uniformes.
        p.Resize(5);
        Assert.Equal(5, p.Size);
        Assert.Equal(ConvolutionPreset.Laplacian, p.Preset);
        Assert.Equal(5.0, p.Kernel[2, 2]);
        Assert.Throws<ArgumentOutOfRangeException>(() => p.SetWeight(0, 0, double.NaN));
        Assert.Throws<ArgumentOutOfRangeException>(() => p.Resize(4));
        Assert.Throws<ArgumentOutOfRangeException>(() => p.Resize(13));
    }
}
