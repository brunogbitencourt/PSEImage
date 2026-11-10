using PSEImage.Processing.Imaging;

namespace PSEImage.Engine.Graph;

/// <summary>
/// Saídas destinadas às conexões e, opcionalmente, diagnóstico do bloco.
/// O diagnóstico não é uma porta de imagem.
/// </summary>
public sealed record BlockProcessingResult(
    IReadOnlyDictionary<string, ImageData> Outputs,
    object? Diagnostic = null);
