# XML Sprites

XML Sprites is an official, separately installed Obelisk Engine plugin. The initial plugin version is `1.0.0-alpha`. Its manifest targets the engine's 1.0 contract. Source builds use the Obelisk Engine `1.0.0-beta` checkout.

Build from sibling checkouts with `dotnet build -p:ObeliskSource=../Obelisk-Engine`. To register the plugin's asset loader, place the plugin build output in a dedicated subdirectory of the application's Obelisk plugin directory. A game referencing the library can also call `SpriteAtlasData.LoadFile` directly.

Keep the XML and exported PNG together. XML coordinates are source pixels from the top-left of the sheet. The dimensions exclude spacing.

```xml
<TextureAtlas imagePath="spritesheet.png">
  <SubTexture name="idle" x="0" y="0" width="64" height="64" />
  <SubTexture name="idle_2" x="64" y="0" width="64" height="64" />
</TextureAtlas>
```

```csharp
// During initialization. Keep the atlas alive until shutdown.
var atlas = SpriteAtlasData.LoadFile("sprites.xml").Upload(context.Textures);
var sprite = new Sprite(atlas, "idle");
sprite.DefineAnimation("idle", ["idle", "idle_2"], TimeSpan.FromMilliseconds(150));
sprite.Play("idle");

// During update, pass the elapsed frame time as a TimeSpan.
sprite.Update(deltaTime);

// During rendering. Origin uses the same local output pixels as Canvas2D.DrawSprite.
sprite.Draw(context.Canvas, new RectangleF(20, 30, 64, 64));
```

Use `SpriteFrame` entries for per-frame durations. Set `loop: false` to hold the last frame after playback finishes. Pass `restart: true` to replay the same animation from its first frame. Each sprite tracks its own playback, and sprites sharing the atlas reuse one texture. Dispose the atlas on the graphics thread when it is no longer needed.
