
using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Engine.Graph;

public sealed class GraphExecutor
{
    private readonly BrightnessFilter _brightnessFilter = new();

    public IReadOnlyDictionary<Guid, ImageData> Execute(
        BlockGraph graph,
        IReadOnlyDictionary<Guid, ImageData> inputImages)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(inputImages);

        // Identificamos os nós pelo GUID.
        var nodesById = graph.Nodes.ToDictionary(n => n.Id);

        // Contamos quantas dependências cada nó possui.
        var dependencies = graph.Nodes.ToDictionary(
            n => n.Id,
            _ => 0
        );

        foreach (var connection in graph.Connections)
        {
            dependencies[connection.TargetNodeId]++;
        }

        // Agrupamos as conexões por origem e destino.
        var outgoing = graph.Connections.ToLookup(
            c => c.SourceNodeId
        );

        var incoming = graph.Connections.ToLookup(
            c => c.TargetNodeId
        );

        // Começamos pelos nós sem dependências.
        var ready = new Queue<BlockNode>(
            graph.Nodes.Where(n => dependencies[n.Id] == 0)
        );

        var results = new Dictionary<Guid, ImageData>();
        int processedCount = 0;

        while (ready.Count > 0)
        {
            BlockNode node = ready.Dequeue();

            if (node.Type == BlockType.ImageInput)
            {
                if (!inputImages.TryGetValue(
                    node.Id, out var image))
                {
                    throw new InvalidOperationException(
                        $"Imagem não carregada no nó {node.Id}.");
                }

                results[node.Id] = image;
            }
            else
            {
                var edges = incoming[node.Id].ToList();

                if (edges.Count != 1)
                {
                    throw new InvalidOperationException(
                        $"O bloco {node.Id} precisa de uma entrada.");
                }

                ImageData input =
                    results[edges[0].SourceNodeId];

                results[node.Id] = node.Type switch
                {
                    BlockType.Brightness =>
                        _brightnessFilter.Apply(
                            input, node.Brightness),

                    BlockType.Display => input,

                    _ => throw new NotSupportedException(
                        $"Operação {node.Type} não suportada.")
                };
            }

            processedCount++;

            // Libera os nós cujas entradas já estão prontas.
            foreach (var connection in outgoing[node.Id])
            {
                Guid targetId = connection.TargetNodeId;

                dependencies[targetId]--;

                if (dependencies[targetId] == 0)
                {
                    ready.Enqueue(nodesById[targetId]);
                }
            }
        }

        if (processedCount != graph.Nodes.Count)
            throw new InvalidOperationException(
                "O grafo contém um ciclo.");

        return results;
    }
}
