using PSEImage.Engine.Graph;
using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;

namespace PSEImage.Tests;

public class ImageSaveBlockIntegrationTests
{
    [Fact]
    public void BlocoDeGravacaoDeveTerUmaEntradaEUmaSaida()
    {
        var node = new BlockNode(BlockType.ImageSave, 0, 0);

        Assert.Equal("Gravação PNG", node.Definition.DisplayName);
        Assert.Equal("input", Assert.Single(node.Definition.Inputs).Key);
        Assert.Equal("output", Assert.Single(node.Definition.Outputs).Key);
        Assert.IsType<EmptyParameters>(node.Parameters);
    }

    [Fact]
    public void GravacaoDeveEncaminharAMesmaImagemSemAlterarOsPixels()
    {
        // O processador do bloco de Gravação NÃO salva arquivos:
        // só transporta a imagem. A escrita de PNG acontece na WPF
        // após o clique do usuário e a escolha do caminho.
        var node = new BlockNode(BlockType.ImageSave, 0, 0);
        var image = new ImageData(2, 2);
        image.SetPixel(0, 0, 30);
        image.SetPixel(1, 1, 230);

        var result = new ImageSaveBlockProcessor().Process(
            node,
            new Dictionary<string, ImageData> { ["input"] = image });

        Assert.Single(result);
        Assert.Same(image, result["output"]);
        Assert.Equal(30, result["output"].GetPixel(0, 0));
        Assert.Equal(230, result["output"].GetPixel(1, 1));
    }

    [Fact]
    public void GravacaoPodeFicarNoMeioDoFluxo()
    {
        // Imagem -> Brilho -> Gravação -> Complemento -> Exibição
        // A Gravação preserva a saída do Brilho e não impede o
        // processamento que vem depois dela.
        var graph = new BlockGraph();
        var image = new BlockNode(BlockType.ImageInput, 0, 0);
        var brightness = new BlockNode(BlockType.Brightness, 100, 0);
        var save = new BlockNode(BlockType.ImageSave, 200, 0);
        var complement = new BlockNode(BlockType.Complement, 300, 0);
        var display = new BlockNode(BlockType.Display, 400, 0);

        brightness.GetParameters<BrightnessParameters>().Value = 20;

        // Adiciona de propósito fora da ordem topológica.
        foreach (var node in new[] { display, save, image, complement, brightness })
            graph.AddNode(node);

        Assert.True(graph.TryConnect(
            image.Id, "output", brightness.Id, "input", out _));
        Assert.True(graph.TryConnect(
            brightness.Id, "output", save.Id, "input", out _));
        Assert.True(graph.TryConnect(
            save.Id, "output", complement.Id, "input", out _));
        Assert.True(graph.TryConnect(
            complement.Id, "output", display.Id, "input", out _));

        var input = new ImageData(1, 1);
        input.SetPixel(0, 0, 100);

        var images = new Dictionary<Guid, ImageData> { [image.Id] = input };
        var executor = new GraphExecutor();

        Assert.True(executor.CanExecute(graph, images, out _));

        GraphExecutionResult output = executor.Execute(graph, images);

        // Brilho: 100 + 20 = 120.
        ImageData bright = output.GetOutput(brightness.Id, "output");
        ImageData saved = output.GetOutput(save.Id, "output");

        Assert.Equal(120, saved.GetPixel(0, 0));
        Assert.Same(bright, saved);
        Assert.Same(saved, output.NodePreviews[save.Id]);

        // Complemento: 255 - 120 = 135.
        Assert.Equal(135, output.GetOutput(complement.Id, "output").GetPixel(0, 0));
        Assert.Equal(135, output.NodePreviews[display.Id].GetPixel(0, 0));
        Assert.Equal(100, input.GetPixel(0, 0));
    }

    [Fact]
    public void DuasGravacoesEmRamosDistintosDevemReceberAsImagensCorretas()
    {
        // Duas gravações independentes em pontos diferentes:
        //                       +-- Gravação A (sem filtro)
        // Imagem ---------------+
        //                       +-- Brilho -- Gravação B
        var graph = new BlockGraph();
        var input = new BlockNode(BlockType.ImageInput, 0, 0);
        var originalSave = new BlockNode(BlockType.ImageSave, 100, 0);
        var brightness = new BlockNode(BlockType.Brightness, 100, 100);
        var processedSave = new BlockNode(BlockType.ImageSave, 200, 100);
        brightness.GetParameters<BrightnessParameters>().Value = 30;

        foreach (var node in new[] { processedSave, brightness, originalSave, input })
            graph.AddNode(node);

        Assert.True(graph.TryConnect(
            input.Id, "output", originalSave.Id, "input", out _));
        Assert.True(graph.TryConnect(
            input.Id, "output", brightness.Id, "input", out _));
        Assert.True(graph.TryConnect(
            brightness.Id, "output", processedSave.Id, "input", out _));

        var source = new ImageData(1, 1);
        source.SetPixel(0, 0, 80);

        var outputs = new GraphExecutor().Execute(
            graph, new Dictionary<Guid, ImageData> { [input.Id] = source });

        Assert.Equal(80, outputs.NodePreviews[originalSave.Id].GetPixel(0, 0));
        Assert.Equal(110, outputs.NodePreviews[processedSave.Id].GetPixel(0, 0));
        Assert.NotSame(
            outputs.NodePreviews[originalSave.Id],
            outputs.NodePreviews[processedSave.Id]);
    }

    [Fact]
    public void BlocoGravacaoSemEntradaConectadaDeveImpedirExecucao()
    {
        var graph = new BlockGraph();
        var save = new BlockNode(BlockType.ImageSave, 0, 0);
        graph.AddNode(save);

        var executor = new GraphExecutor();
        var images = new Dictionary<Guid, ImageData>();

        Assert.False(executor.CanExecute(graph, images, out var error));
        Assert.Contains("input", error);
        Assert.Throws<InvalidOperationException>(() => executor.Execute(graph, images));
    }
}
