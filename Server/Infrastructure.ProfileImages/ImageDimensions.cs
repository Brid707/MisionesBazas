namespace Infrastructure.ProfileImages
{
    internal readonly struct ImageDimensions
    {
        internal ImageDimensions(int width, int height)
        {
            Width = width;
            Height = height;
        }

        internal int Width { get; }

        internal int Height { get; }
    }
}
