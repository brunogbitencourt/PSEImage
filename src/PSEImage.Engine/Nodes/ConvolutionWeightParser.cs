using System.Globalization;

namespace PSEImage.Engine.Nodes;

/// <summary>
/// Interpreta coeficientes digitados no editor de convolução.
/// Aceita números com vírgula ou ponto decimal e frações "numerador/denominador".
/// Não executa expressões genéricas: apenas uma divisão opcional.
/// </summary>
public static class ConvolutionWeightParser
{
    public static bool TryParse(string? text, out double weight)
    {
        weight = 0;

        if (string.IsNullOrWhiteSpace(text))
            return false;

        string expression = text.Trim();
        int slash = expression.IndexOf('/');

        // Número simples: 0,5; -1.25; 2; 1e-3.
        if (slash < 0)
            return TryParseNumber(expression, out weight);

        // Exatamente uma barra, com numerador e denominador presentes.
        if (slash == 0 || slash == expression.Length - 1 ||
            expression.IndexOf('/', slash + 1) >= 0)
            return false;

        string numeratorText = expression[..slash].Trim();
        string denominatorText = expression[(slash + 1)..].Trim();

        if (!TryParseNumber(numeratorText, out double numerator) ||
            !TryParseNumber(denominatorText, out double denominator) ||
            denominator == 0)
            return false;

        double result = numerator / denominator;

        // Impede NaN, infinito e estouros na divisão.
        if (!double.IsFinite(result))
            return false;

        weight = result;
        return true;
    }

    private static bool TryParseNumber(string text, out double value)
    {
        // A vírgula decimal é convertida para o ponto usado no InvariantCulture.
        // Não aceitamos separadores de milhar: "1.000" significa 1 decimal,
        // não mil. Misturar ',' e '.' resulta em um número inválido.
        string normalized = text.Replace(',', '.');

        return double.TryParse(
                   normalized,
                   NumberStyles.Float,
                   CultureInfo.InvariantCulture,
                   out value) &&
               double.IsFinite(value);
    }
}
