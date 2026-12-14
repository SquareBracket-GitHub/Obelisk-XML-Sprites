using System.Numerics;
using Obelisk.Graphics2D;

namespace Obelisk.Plugins.XmlSprites;

public readonly record struct SpriteFrame(string Name, TimeSpan Duration);

/// <summary>A sprite with independent playback state. The caller owns the shared atlas.</summary>
public sealed class Sprite(SpriteAtlas atlas, string initialFrame)
{
    private sealed record Animation(RectangleF[] Frames, long[] FrameEnds, bool Loop);

    private readonly Dictionary<string, Animation> _animations = new(StringComparer.Ordinal);
    private Animation? _animation;
    private long _elapsed;
    public RectangleF CurrentFrame { get; private set; } = atlas.GetFrame(initialFrame);
    public bool IsPlaying { get; private set; }

    public void DefineAnimation(string name, IEnumerable<string> frames, TimeSpan frameDuration, bool loop = true) =>
        DefineAnimation(name, frames.Select(frame => new SpriteFrame(frame, frameDuration)), loop);

    public void DefineAnimation(string name, IEnumerable<SpriteFrame> frames, bool loop = true)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(name);
        ArgumentNullException.ThrowIfNull(frames);
        var rectangles = new List<RectangleF>();
        var frameEnds = new List<long>();
        long end = 0;
        foreach (var frame in frames)
        {
            if (frame.Duration <= TimeSpan.Zero)
                throw new ArgumentOutOfRangeException(nameof(frames), "Frame duration must be positive.");
            end = checked(end + frame.Duration.Ticks);
            rectangles.Add(atlas.GetFrame(frame.Name));
            frameEnds.Add(end);
        }
        if (rectangles.Count == 0)
            throw new ArgumentException("An animation requires at least one frame.", nameof(frames));
        _animations.Add(name, new Animation(rectangles.ToArray(), frameEnds.ToArray(), loop));
    }

    public void Play(string name, bool restart = false)
    {
        var animation = _animations[name];
        if (ReferenceEquals(_animation, animation) && !restart)
            return;
        _animation = animation;
        _elapsed = 0;
        CurrentFrame = animation.Frames[0];
        IsPlaying = true;
    }

    public void Update(TimeSpan deltaTime)
    {
        ArgumentOutOfRangeException.ThrowIfLessThan(deltaTime, TimeSpan.Zero);
        if (!IsPlaying || _animation is null)
            return;

        var total = _animation.FrameEnds[^1];
        var remaining = total - _elapsed;
        var ticks = deltaTime.Ticks;
        if (ticks >= remaining && !_animation.Loop)
        {
            CurrentFrame = _animation.Frames[^1];
            IsPlaying = false;
            return;
        }
        _elapsed = ticks < remaining ? _elapsed + ticks : (ticks - remaining) % total;
        var index = Array.BinarySearch(_animation.FrameEnds, _elapsed);
        CurrentFrame = _animation.Frames[index < 0 ? ~index : index + 1];
    }

    public void Draw(Canvas2D canvas, RectangleF destination, ColorRgba? tint = null,
        float rotation = 0, Vector2 origin = default) =>
        canvas.DrawSprite(atlas.Texture, destination, CurrentFrame, tint, rotation, origin);
}
