using System.Globalization;
using System.Xml;
using System.Xml.Linq;
using Obelisk.Graphics2D;
using Obelisk.Plugin;
using Obelisk.Plugins.Images;

namespace Obelisk.Plugins.XmlSprites;

public sealed class XmlSpritesPlugin : IObeliskPlugin
{
    public void Register(PluginRegistrationContext context) =>
        context.RegisterAssetLoader<SpriteAtlasData>(SpriteAtlasData.LoadFile);
}

/// <summary>CPU atlas data. Upload once and share the resulting atlas among sprites.</summary>
public sealed class SpriteAtlasData
{
    private readonly RgbaImage _image;
    private readonly Dictionary<string, RectangleF> _frames;

    private SpriteAtlasData(RgbaImage image, Dictionary<string, RectangleF> frames)
    {
        _image = image;
        _frames = frames;
    }

    public static SpriteAtlasData LoadFile(string path)
    {
        path = Path.GetFullPath(path);
        using var reader = XmlReader.Create(path, new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit,
            XmlResolver = null,
            MaxCharactersInDocument = 4 * 1024 * 1024
        });
        var atlas = XDocument.Load(reader).Root;
        if (atlas?.Name != "TextureAtlas")
            throw new InvalidDataException("Expected a TextureAtlas root element.");

        var filename = (string?)atlas.Attribute("imagePath");
        if (string.IsNullOrWhiteSpace(filename) || filename.Contains('/') || filename.Contains('\\') ||
            filename.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0 ||
            !string.Equals(Path.GetExtension(filename), ".png", StringComparison.OrdinalIgnoreCase))
            throw new InvalidDataException("imagePath must be the exported PNG filename.");

        using var images = new ImagePlugin();
        var image = images.LoadFile(Path.Combine(Path.GetDirectoryName(path)!, filename));
        var frames = new Dictionary<string, RectangleF>(StringComparer.Ordinal);
        foreach (var frame in atlas.Elements())
        {
            var name = (string?)frame.Attribute("name");
            if (frame.Name != "SubTexture" || string.IsNullOrWhiteSpace(name))
                throw new InvalidDataException("Expected a named SubTexture.");
            var x = ReadCoordinate(frame, "x", name);
            var y = ReadCoordinate(frame, "y", name);
            var width = ReadCoordinate(frame, "width", name);
            var height = ReadCoordinate(frame, "height", name);
            if (width == 0 || height == 0 || (long)x + width > image.Width || (long)y + height > image.Height)
                throw new InvalidDataException($"SubTexture '{name}' lies outside the sheet or is empty.");
            if (!frames.TryAdd(name, new RectangleF(x, y, width, height)))
                throw new InvalidDataException($"Duplicate SubTexture '{name}'.");
        }
        if (frames.Count == 0)
            throw new InvalidDataException("TextureAtlas must contain at least one SubTexture.");
        return new SpriteAtlasData(image, frames);
    }

    public SpriteAtlas Upload(ITextureDevice device)
    {
        ArgumentNullException.ThrowIfNull(device);
        return new SpriteAtlas(device.CreateTexture(_image), _frames);
    }

    private static int ReadCoordinate(XElement element, string attribute, string name)
    {
        if (int.TryParse((string?)element.Attribute(attribute), NumberStyles.None, CultureInfo.InvariantCulture, out var value))
            return value;
        throw new InvalidDataException($"SubTexture '{name}' has an invalid {attribute}.");
    }
}

public sealed class SpriteAtlas : IDisposable
{
    internal Texture Texture { get; }
    private readonly IReadOnlyDictionary<string, RectangleF> _frames;

    internal SpriteAtlas(Texture texture, IReadOnlyDictionary<string, RectangleF> frames)
    {
        Texture = texture;
        _frames = frames;
    }

    public RectangleF GetFrame(string name) => _frames.TryGetValue(name, out var frame)
        ? frame : throw new KeyNotFoundException($"Unknown sprite frame '{name}'.");

    public void Dispose() => Texture.Dispose();
}
