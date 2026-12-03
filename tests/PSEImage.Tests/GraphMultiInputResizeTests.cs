using PSEImage.Engine.Graph;
using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;

namespace PSEImage.Tests;

public class GraphMultiInputResizeTests
{
    [Fact]
    public void MesmoTamanhoDeveEntregarAsDuasReferenciasOriginaisAoProcessador()
    {
        var (graph, sourceA, sourceB) = BuildDifferenceGraph();

        var a = new ImageData(2, 3);
        var b = new ImageData(2, 3);
        b.SetPixel(1, 2, 77);

        var spy = new CaptureInputsProcessor();
        var executor = new GraphExecutor(new IBlockProcessor[] { spy });

        executor.Execute(graph, new Dictionary<Guid, ImageData>
        {
            [sourceA.Id] = a,
            [sourceB.Id] = b
        });

        // Testa a transparência da integração: não houve cópia nem
        // interpolação quando ambas as resoluções já coincidiam.
        Assert.Same(a, spy.ReceivedA);
        Assert.Same(b, spy.ReceivedB);
        Assert.Equal(77, spy.ReceivedB!.GetPixel(1, 2));
    }

    [Fact]
    public void TamanhosDiferentesDevemRedimensionarSomenteASegundaEntrada()
    {
        var (graph, sourceA, sourceB) = BuildDifferenceGraph();

        var a = new ImageData(4, 2);
        var b = new ImageData(2, 1);
        b.SetPixel(0, 0, 25);
        b.SetPixel(1, 0, 225);

        var spy = new CaptureInputsProcessor();
        var executor = new GraphExecutor(new IBlockProcessor[] { spy });

        executor.Execute(graph, new Dictionary<Guid, ImageData>
        {
            [sourceA.Id] = a,
            [sourceB.Id] = b
        });

        Assert.Same(a, spy.ReceivedA);
        Assert.NotSame(b, spy.ReceivedB);
        Assert.Equal(4, spy.ReceivedB!.Width);
        Assert.Equal(2, spy.ReceivedB.Height);
        Assert.Equal(25, spy.ReceivedB.GetPixel(1, 1));
        Assert.Equal(225, spy.ReceivedB.GetPixel(2, 1));

        // O objeto guardado na origem do grafo nunca é modificado.
        Assert.Equal(2, b.Width);
        Assert.Equal(1, b.Height);
        Assert.Equal(25, b.GetPixel(0, 0));
        Assert.Equal(225, b.GetPixel(1, 0));
    }

    private static (BlockGraph Graph, BlockNode SourceA, BlockNode SourceB)
        BuildDifferenceGraph()
    {
        var graph = new BlockGraph();
        var sourceB = new BlockNode(BlockType.ImageInput, 0, 100);
        var difference = new BlockNode(BlockType.ImageDifference, 200, 0);
        var sourceA = new BlockNode(BlockType.ImageInput, 0, 0);

        graph.AddNode(sourceB);
        graph.AddNode(difference);
        graph.AddNode(sourceA);

        // A referência é definida pelo catálogo, não pela ordem dos links.
        Assert.True(graph.TryConnect(
            sourceB.Id, "output", difference.Id, "inputB", out _));
        Assert.True(graph.TryConnect(
            sourceA.Id, "output", difference.Id, "inputA", out _));

        return (graph, sourceA, sourceB);
    }

    // Espião substitui temporariamente o processador da diferença para
    // verificar as instâncias que o executor entrega a qualquer bloco
    // de duas imagens (sem depender dos cálculos da diferença).
    private sealed class CaptureInputsProcessor : IBlockProcessor
    {
        public BlockType Type => BlockType.ImageDifference;
        public ImageData? ReceivedA { get; private set; }
        public ImageData? ReceivedB { get; private set; }

        public IReadOnlyDictionary<string, ImageData> Process(
            BlockNode node, IReadOnlyDictionary<string, ImageData> inputs)
        {
            ReceivedA = inputs["inputA"];
            ReceivedB = inputs["inputB"];

            return new Dictionary<string, ImageData>
            {
                ["output"] = ReceivedA!
            };
        }
    }
}
