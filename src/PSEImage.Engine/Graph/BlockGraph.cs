using PSEImage.Engine.Nodes;

namespace PSEImage.Engine.Graph;

public sealed class BlockGraph
{
    private readonly List<BlockNode> _nodes = new();
    private readonly List<BlockConnection> _connections = new();

    public IReadOnlyList<BlockNode> Nodes => _nodes;
    public IReadOnlyList<BlockConnection> Connections => _connections;

    public void AddNode(BlockNode node)
    {
        ArgumentNullException.ThrowIfNull(node);

        if (_nodes.Any(n => n.Id == node.Id))
            throw new InvalidOperationException("Nó duplicado.");

        _nodes.Add(node);
    }

    public bool TryConnect(
        Guid sourceId,
        string sourcePort,
        Guid targetId,
        string targetPort,
        out string error)
    {
        error = string.Empty;

        var source = _nodes.FirstOrDefault(n => n.Id == sourceId);
        var target = _nodes.FirstOrDefault(n => n.Id == targetId);

        if (source is null || target is null)
        {
            error = "Um dos blocos não existe.";
            return false;
        }

        var output = source.Definition.Outputs.FirstOrDefault(
            p => p.Key == sourcePort);
        if (output is null)
        {
            error = "A porta de saída não existe nesse bloco.";
            return false;
        }

        var input = target.Definition.Inputs.FirstOrDefault(
            p => p.Key == targetPort);
        if (input is null)
        {
            error = "A porta de entrada não existe nesse bloco.";
            return false;
        }

        if (output.DataType != input.DataType)
        {
            error = "Os tipos de dados das portas são incompatíveis.";
            return false;
        }

        if (sourceId == targetId)
        {
            error = "Um bloco não pode ligar a si mesmo.";
            return false;
        }

        if (_connections.Any(c =>
            c.TargetNodeId == targetId && c.TargetPort == targetPort))
        {
            error = "Essa entrada já possui uma conexão.";
            return false;
        }

        if (CreatesCycle(sourceId, targetId))
        {
            error = "Essa conexão criaria um ciclo.";
            return false;
        }

        _connections.Add(new BlockConnection(
            sourceId, sourcePort, targetId, targetPort));

        return true;
    }

    private bool CreatesCycle(Guid sourceId, Guid targetId)
    {
        var visited = new HashSet<Guid>();
        var pending = new Stack<Guid>();
        pending.Push(targetId);

        while (pending.Count > 0)
        {
            Guid current = pending.Pop();

            if (current == sourceId)
                return true;

            if (!visited.Add(current))
                continue;

            foreach (var connection in _connections
                .Where(c => c.SourceNodeId == current))
            {
                pending.Push(connection.TargetNodeId);
            }
        }

        return false;
    }

    public bool RemoveNode(Guid nodeId)
    {
        var node = _nodes.FirstOrDefault(n => n.Id == nodeId);

        if (node is null)
            return false;

        _connections.RemoveAll(c =>
            c.SourceNodeId == nodeId || c.TargetNodeId == nodeId);

        _nodes.Remove(node);
        return true;
    }
}
