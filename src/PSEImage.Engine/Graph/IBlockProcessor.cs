using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;

namespace PSEImage.Engine.Graph;

// Um processador recebe imagens indexadas pelo nome da porta e
// devolve imagens indexadas pelas portas de saida (zero, uma ou varias).
public interface IBlockProcessor
{
    BlockType Type { get; }

    IReadOnlyDictionary<string, ImageData> Process(
        BlockNode node,
        IReadOnlyDictionary<string, ImageData> inputs);

    // Compatibilidade: filtros existentes retornam somente imagens.
    // Processadores com análise podem sobrescrever esse método.
    BlockProcessingResult ProcessWithDiagnostics(
        BlockNode node,
        IReadOnlyDictionary<string, ImageData> inputs) =>
        new(Process(node, inputs));
}
