
namespace PSEImage.Processing.Imaging;

public sealed class ImageData
{
    private readonly byte[,] _pixels;

    public int Width { get; }
    public int Height { get; }

    public ImageData(int width, int height)
    {
        if (width <= 0)
            throw new ArgumentOutOfRangeException(nameof(width));

        if (height <= 0)
            throw new ArgumentOutOfRangeException(nameof(height));

        Width = width;
        Height = height;

        _pixels = new byte[height, width];
    }

    public byte GetPixel(int x, int y)
    {
        ValidatePosition(x, y);
        return _pixels[y, x];
    }

    public void SetPixel(int x, int y, byte value)
    {
        ValidatePosition(x, y);
        _pixels[y, x] = value;
    }

    private void ValidatePosition(int x, int y)
    {
        if (x < 0 || x >= Width)
            throw new ArgumentOutOfRangeException(nameof(x));

        if (y < 0 || y >= Height)
            throw new ArgumentOutOfRangeException(nameof(y));
    }
}
