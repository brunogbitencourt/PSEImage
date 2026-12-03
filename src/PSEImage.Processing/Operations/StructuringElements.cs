namespace PSEImage.Processing.Operations;

/// <summary>
/// Formatos dos elementos estruturantes utilizados pela morfologia.
/// </summary>
public enum StructuringElementShape
{
    Square,
    Cross
}

public static class StructuringElements
{
    public static bool[,] Create(StructuringElementShape shape, int size)
    {
        // Máscaras ímpares possuem um centro bem definido.
        if (size < 3 || size > 11 || size % 2 == 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(size), "Use tamanho ímpar entre 3 e 11.");
        }

        if (shape is not (StructuringElementShape.Square or StructuringElementShape.Cross))
            throw new ArgumentOutOfRangeException(nameof(shape));

        var element = new bool[size, size];
        int middle = size / 2;

        for (int y = 0; y < size; y++)
        {
            for (int x = 0; x < size; x++)
            {
                // Quadrado: todos os pixels da janela participam.
                // Cruz: apenas linha e coluna centrais participam.
                element[y, x] = shape == StructuringElementShape.Square ||
                                x == middle || y == middle;
            }
        }

        return element;
    }
}
