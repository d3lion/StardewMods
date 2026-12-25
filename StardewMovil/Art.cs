using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;
using StardewValley.ItemTypeDefinitions;

namespace StardewMovil;

/// <summary>Gráficos provisionales dibujados en código y ayudas de dibujo.</summary>
public static class Art
{
    private static readonly string[] PhonePixels =
    {
        "................",
        "....########....",
        "...#kkkkkkkk#...",
        "...#kkk--kkk#...",
        "...#ssssssss#...",
        "...#srrssggs#...",
        "...#srrssggs#...",
        "...#ssssssss#...",
        "...#syyssvvs#...",
        "...#syyssvvs#...",
        "...#ssssssss#...",
        "...#ssssssss#...",
        "...#kkk--kkk#...",
        "...#kkkkkkkk#...",
        "....########....",
        "................",
    };

    private static Texture2D? PhoneTexture;
    public static Texture2D Phone => PhoneTexture is { IsDisposed: false } ? PhoneTexture : PhoneTexture = CreatePhone();

    private static Texture2D CreatePhone()
    {
        var pixels = new Color[256];
        for (int i = 0; i < 256; i++)
        {
            pixels[i] = PhonePixels[i / 16][i % 16] switch
            {
                '#' => new Color(38, 28, 48),
                'k' => new Color(74, 66, 96),
                '-' => new Color(170, 165, 190),
                's' => new Color(170, 226, 235),
                'r' => new Color(226, 84, 74),
                'g' => new Color(92, 176, 84),
                'y' => new Color(240, 186, 64),
                'v' => new Color(140, 98, 200),
                _ => Color.Transparent,
            };
        }
        var texture = new Texture2D(Game1.graphics.GraphicsDevice, 16, 16);
        texture.SetData(pixels);
        return texture;
    }

    private static readonly string[] CalendarPixels =
    {
        "..#......#..", ".##########.", "#rrrrrrrrrr#", "#rrrrrrrrrr#", "############", "#wwwwwwwwww#",
        "#w-w-w-w-ww#", "#wwwwwwwwww#", "#w-w-wrrwww#", "#wwwwwrrwww#", "#wwwwwwwwww#", ".##########.",
    };

    private static readonly string[] ClockPixels =
    {
        "...######...", ".##wwwwww##.", ".#wwww#www#.", "#wwwww#wwww#", "#wwwww#wwww#", "#wwwww#wwww#",
        "#wwwww###ww#", "#wwwwwwwwww#", "#wwwwwwwwww#", ".#wwwwwwww#.", ".##wwwwww##.", "...######...",
    };

    private static readonly Dictionary<string[], Texture2D> Icons = new();

    public static Action<SpriteBatch, Rectangle> Calendar => Pixels(CalendarPixels);
    public static Action<SpriteBatch, Rectangle> Clock => Pixels(ClockPixels);

    private static Action<SpriteBatch, Rectangle> Pixels(string[] rows) => (b, area) =>
    {
        if (!Icons.TryGetValue(rows, out Texture2D? texture) || texture.IsDisposed)
        {
            int size = rows.Length;
            var pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
                pixels[i] = rows[i / size][i % size] switch
                {
                    '#' => new Color(62, 40, 44),
                    'r' => new Color(214, 72, 60),
                    'w' => new Color(255, 248, 230),
                    '-' => new Color(150, 130, 120),
                    _ => Color.Transparent,
                };
            Icons[rows] = texture = new Texture2D(Game1.graphics.GraphicsDevice, size, size);
            texture.SetData(pixels);
        }
        Fit(b, texture, texture.Bounds, area);
    };

    /// <summary>Flecha del juego. La fuente no sirve: dibuja "&lt;" como un corazón.</summary>
    public static void Arrow(SpriteBatch b, bool left, Rectangle area) =>
        b.Draw(Game1.mouseCursors, new Rectangle(area.Center.X - 12, area.Center.Y - 11, 24, 22), new Rectangle(left ? 352 : 365, 495, 12, 11), Color.White);

    public static void Fill(SpriteBatch b, Rectangle area, Color color) => b.Draw(Game1.staminaRect, area, color);

    /// <summary>Rectángulo con las esquinas recortadas al estilo pixel art.</summary>
    public static void Rounded(SpriteBatch b, Rectangle r, Color color, int step = 4)
    {
        Fill(b, new Rectangle(r.X + step * 2, r.Y, r.Width - step * 4, r.Height), color);
        Fill(b, new Rectangle(r.X + step, r.Y + step, step, r.Height - step * 2), color);
        Fill(b, new Rectangle(r.Right - step * 2, r.Y + step, step, r.Height - step * 2), color);
        Fill(b, new Rectangle(r.X, r.Y + step * 2, step, r.Height - step * 4), color);
        Fill(b, new Rectangle(r.Right - step, r.Y + step * 2, step, r.Height - step * 4), color);
    }

    public static void Fit(SpriteBatch b, Texture2D texture, Rectangle source, Rectangle area)
    {
        float scale = Math.Min((float)area.Width / source.Width, (float)area.Height / source.Height);
        if (scale > 1)
            scale = (float)Math.Floor(scale);
        var size = new Point((int)(source.Width * scale), (int)(source.Height * scale));
        b.Draw(texture, new Rectangle(area.Center.X - size.X / 2, area.Center.Y - size.Y / 2, size.X, size.Y), source, Color.White);
    }

    public static Action<SpriteBatch, Rectangle> Item(string id)
    {
        ParsedItemData data = ItemRegistry.GetDataOrErrorItem(id);
        return (b, area) => Fit(b, data.GetTexture(), data.GetSourceRect(), area);
    }

    public static void Coin(SpriteBatch b, Rectangle area) => Fit(b, Game1.mouseCursors, new Rectangle(193, 373, 9, 10), area);

    public static Action<SpriteBatch, Rectangle> Face(NPC npc) => (b, area) => Fit(b, npc.Sprite.Texture, npc.getMugShotSourceRect(), area);

    public static void Centered(SpriteBatch b, string text, SpriteFont font, Rectangle area, Color color)
    {
        Vector2 size = font.MeasureString(text);
        b.DrawString(font, text, new Vector2((int)(area.Center.X - size.X / 2), (int)(area.Center.Y - size.Y / 2) + 2), color);
    }

    public static string Shorten(string text, SpriteFont font, float width)
    {
        if (font.MeasureString(text).X <= width)
            return text;
        while (text.Length > 1 && font.MeasureString(text + "...").X > width)
            text = text[..^1];
        return text.TrimEnd() + "...";
    }

    public static IEnumerable<string> Wrap(string text, int width) =>
        Game1.parseText(text, Game1.smallFont, width).Replace("\r", "").Split('\n');
}
