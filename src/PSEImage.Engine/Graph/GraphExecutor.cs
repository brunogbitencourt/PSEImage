using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;
using PSEImage.Processing.Operations;

namespace PSEImage.Engine.Graph;

// Executa os nos em ordem topologica, transportando dados por porta.
// O executor nao conhece nem instancia algoritmos individuais.
public sealed class GraphExecutor
{
    private readonly IReadOnlyDictionary<BlockType, IBlockProcessor> _processors;
    private readonly NearestNeighborResizeFilter _resizeFilter = new();

    public GraphExecutor(IEnumerable<IBlockProcessor>? processors = null)
    {
        var implementations = processors?.ToArray() ??
            new IBlockProcessor[]
            {
                new BrightnessBlockProcessor(),
                new DisplayBlockProcessor(),
                new ComplementBlockProcessor(),
                new OtsuBlockProcessor(),
                new ImageDifferenceBlockProcessor(),
                new ConvolutionBlockProcessor(),
                new ErosionBlockProcessor(),
                new DilationBlockProcessor(),
                new ImageSaveBlockProcessor()
            };

        _processors = implementations.ToDictionary(p => p.Type);
    }

    public bool CanExecute(
        BlockGraph graph,
        IReadOnlyDictionary<Guid, ImageData> inputImages,
        out string error)
    {
        ArgumentNullException.ThrowIfNull(graph);
        ArgumentNullException.ThrowIfNull(inputImages);

        if (graph.Nodes.Count == 0)
        {
            error = "Adicione pelo menos um bloco.";
            return false;
        }

        foreach (var node in graph.Nodes)
        {
            if (node.Type == BlockType.ImageInput)
            {
                if (!inputImages.ContainsKey(node.Id))
                {
                    error = "Carregue uma imagem em cada bloco de entrada.";
                    return false;
                }

                continue;
            }

            if (!_processors.ContainsKey(node.Type))
            {
                error = $"O tipo de bloco {node.Type} não possui processador.";
                return false;
            }

            foreach (var port in node.Definition.Inputs)
            {
                if (!graph.Connections.Any(c =>
                    c.TargetNodeId == node.Id && c.TargetPort == port.Key))
                {
                    error = $"Conecte a entrada '{port.Key}' do bloco {node.Type}.";
                    return false;
                }
            }
        }

        error = string.Empty;
        return true;
    }

    public GraphExecutionResult Execute(
        BlockGraph graph,
        IReadOnlyDictionary<Guid, ImageData> inputImages)
    {
        if (!CanExecute(graph, inputImages, out var error))
            throw new InvalidOperationException(error);

        var nodesById = graph.Nodes.ToDictionary(n => n.Id);
        var dependencies = graph.Nodes.ToDictionary(n => n.Id, _ => 0);

        foreach (var connection in graph.Connections)
            dependencies[connection.TargetNodeId]++;

        var outgoing = graph.Connections.ToLookup(c => c.SourceNodeId);
        var incoming = graph.Connections.ToLookup(c => c.TargetNodeId);
        var ready = new Queue<BlockNode>(
            graph.Nodes.Where(n => dependencies[n.Id] == 0));

        var outputs =
            new Dictionary<Guid, IReadOnlyDictionary<string, ImageData>>();
        var previews = new Dictionary<Guid, ImageData>();
        var diagnostics = new Dictionary<Guid, object>();
        int processedCount = 0;

        while (ready.Count > 0)
        {
            BlockNode node = ready.Dequeue();
            IReadOnlyDictionary<string, ImageData> nodeOutputs;

            if (node.Type == BlockType.ImageInput)
            {
                nodeOutputs = new Dictionary<string, ImageData>
                {
                    ["output"] = inputImages[node.Id]
                };
            }
            else
            {
                var inputs = new Dictionary<string, ImageData>();

                foreach (var edge in incoming[node.Id])
                {
                    // Usa o nome da porta de origem, nao a primeira
                    // saida encontrada no bloco.
                    inputs.Add(
                        edge.TargetPort,
                        outputs[edge.SourceNodeId][edge.SourcePort]);
                }

                // Blocos com duas ou mais entradas recebem imagens do mesmo
                // tamanho. O primeiro porto declarado no catálogo é a referência.
                // Se as resoluções já coincidirem, nenhuma interpolação ocorre.
                NormalizeMultiImageInputs(node, inputs);

                var processing = _processors[node.Type].ProcessWithDiagnostics(
                    node, inputs);

                nodeOutputs = processing.Outputs;

                if (processing.Diagnostic is not null)
                    diagnostics[node.Id] = processing.Diagnostic;

                // A implementacao deve entregar exatamente as portas
                // declaradas no catalogo.
                var expected = node.Definition.Outputs.Select(p => p.Key)
                    .OrderBy(k => k).ToArray();
                var actual = nodeOutputs.Keys.OrderBy(k => k).ToArray();
                if (!expected.SequenceEqual(actual) ||
                    nodeOutputs.Values.Any(image => image is null))
                {
                    throw new InvalidOperationException(
                        $"Saídas inválidas retornadas pelo bloco {node.Type}.");
                }

                // Blocos sem saida (Display) tambem possuem previa.
                if (nodeOutputs.Count == 0 && inputs.Count > 0)
                    previews[node.Id] = inputs.Values.First();
            }

            outputs[node.Id] = nodeOutputs;

            if (nodeOutputs.Count > 0)
                previews[node.Id] = nodeOutputs.Values.First();

            processedCount++;

            foreach (var edge in outgoing[node.Id])
            {
                Guid targetId = edge.TargetNodeId;
                dependencies[targetId]--;

                if (dependencies[targetId] == 0)
                    ready.Enqueue(nodesById[targetId]);
            }
        }

        if (processedCount != graph.Nodes.Count)
            throw new InvalidOperationException("O grafo contém um ciclo.");

        return new GraphExecutionResult(outputs, previews, diagnostics);
    }

    /// <summary>
    /// Ajusta as dimensões APENAS de blocos com múltiplas entradas.
    /// A primeira entrada declarada pelo BlockCatalog define a resolução.
    /// As demais imagens são ajustadas pelo vizinho mais próximo, se necessário.
    /// </summary>
    private void NormalizeMultiImageInputs(
        BlockNode node, Dictionary<string, ImageData> inputs)
    {
        if (node.Definition.Inputs.Count < 2)
            return;

        // O catálogo define a referência (inputA), independentemente
        // da ordem em que o usuário criou as conexões no grafo.
        string referencePort = node.Definition.Inputs[0].Key;
        ImageData reference = inputs[referencePort];

        foreach (var port in node.Definition.Inputs.Skip(1))
        {
            ImageData image = inputs[port.Key];

            // Mesmo tamanho: conserva a MESMA referência à imagem original.
            // Não chama o redimensionador nem executa interpolação.
            if (image.Width == reference.Width &&
                image.Height == reference.Height)
                continue;

            // Dimensões diferentes: cria uma nova imagem compatível.
            // Isso não modifica a imagem original do bloco de entrada
            // e não altera as imagens usadas em outros ramos do grafo.
            inputs[port.Key] = _resizeFilter.Apply(
                image, reference.Width, reference.Height);
        }
    }
}
