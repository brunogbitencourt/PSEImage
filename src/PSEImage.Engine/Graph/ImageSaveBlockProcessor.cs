using PSEImage.Engine.Nodes;
using PSEImage.Processing.Imaging;

namespace PSEImage.Engine.Graph;

/// <summary>
/// Bloco de gravação PNG.
/// Apenas transporta a imagem até sua saída: gravar um arquivo é uma
/// ação EXPLÍCITA do usuário na interface, nunca um efeito da execução
/// automática do grafo. Assim o bloco pode ficar em qualquer etapa do fluxo.
/// </summary>
public sealed class ImageSaveBlockProcessor : IBlockProcessor
{
    public BlockType Type => BlockType.ImageSave;

    public IReadOnlyDictionary<string, ImageData> Process(
        BlockNode node,
        IReadOnlyDictionary<string, ImageData> inputs)
    {
        // Mantém a mesma imagem para a saída e a prévia deste bloco.
        // Outros blocos podem continuar conectados à saída "output".
        return new Dictionary<string, ImageData>
        {
            ["output"] = inputs["input"]
        };
    }
}
