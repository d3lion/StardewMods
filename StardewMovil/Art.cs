using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.ItemTypeDefinitions;

namespace StardewMovil;

/// <summary>Gráficos del móvil (los dibuja arte/movil.py) y ayudas de dibujo.</summary>
public static class Art
{
    private const int Tile = 24;
    private static Texture2D Apps = null!, Frame = null!, Wallpapers = null!;

    /// <summary>El objeto y el icono de la esquina, de 16 x 16.</summary>
    public static Texture2D Phone { get; private set; } = null!;

    public static void Load(IModHelper helper)
    {
        Apps = helper.ModContent.Load<Texture2D>("assets/movil_apps.png");
        Frame = helper.ModContent.Load<Texture2D>("assets/movil_marco.png");
        Wallpapers = helper.ModContent.Load<Texture2D>("assets/movil_fondos.png");
        Phone = helper.ModContent.Load<Texture2D>("assets/movil_objeto.png");
    }

    /// <summary>Icono de una app según su puesto en movil_apps.png.</summary>
    public static Action<SpriteBatch, Rectangle> App(int index) => (b, area) => Fit(b, Apps, new Rectangle(index * Tile, 0, Tile, Tile), area);

    /// <summary>Fondo de la estación; se apaga al anochecer. Si la pantalla es baja, se recorta el cielo.</summary>
    public static void Wallpaper(SpriteBatch b, Rectangle area)
    {
        const int width = 128, height = 184;
        int w = Math.Min(width, area.Width / 4), h = Math.Min(height, area.Height / 4);
        float night = Math.Clamp((Game1.timeOfDay - 1700) / 300f, 0f, 1f);
        b.Draw(Wallpapers, area, new Rectangle((int)Game1.season * width + (width - w) / 2, height - h, w, h), Color.Lerp(Color.White, new Color(104, 104, 168), night));
    }

    /// <summary>Marco del móvil: las esquinas no se deforman y los lados se estiran.</summary>
    public static void PhoneFrame(SpriteBatch b, Rectangle r)
    {
        const int corner = 12, size = 32, big = corner * 4;
        int[] sx = { 0, corner, size - corner }, sw = { corner, size - corner * 2, corner };
        int[] dx = { 0, big, r.Width - big }, dw = { big, r.Width - big * 2, big };
        int[] dy = { 0, big, r.Height - big }, dh = { big, r.Height - big * 2, big };
        for (int x = 0; x < 3; x++)
            for (int y = 0; y < 3; y++)
                if (x != 1 || y != 1)
                    b.Draw(Frame, new Rectangle(r.X + dx[x], r.Y + dy[y], dw[x], dh[y]), new Rectangle(sx[x], sx[y], sw[x], sw[y]), Color.White);
    }

    /// <summary>Tarjeta clara con el borde inferior en sombra.</summary>
    public static void Card(SpriteBatch b, Rectangle r, Color color)
    {
        Rounded(b, r, Theme.Edge, 2);
        Rounded(b, new Rectangle(r.X, r.Y, r.Width, r.Height - 4), color, 2);
    }

    /// <summary>Texto claro sobre una etiqueta oscura, legible en cualquier fondo de pantalla.</summary>
    public static void Label(SpriteBatch b, string text, SpriteFont font, Rectangle area, float scale = 1f)
    {
        Vector2 size = font.MeasureString(text) * scale;
        int width = (int)(size.X + 20 * scale);
        Rounded(b, new Rectangle(area.Center.X - width / 2, area.Y, width, area.Height), new Color(34, 26, 52) * 0.72f, 2);
        b.DrawString(font, text, new Vector2((int)(area.Center.X - size.X / 2), (int)(area.Center.Y - size.Y / 2) + 2), Color.White, 0f, Vector2.Zero, scale, SpriteEffects.None, 0f);
    }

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

    /// <summary>Banderines de festival, animados como en el calendario del juego.</summary>
    public static Action<SpriteBatch, Rectangle> Festival()
    {
        Texture2D billboard = Game1.content.Load<Texture2D>("LooseSprites\\Billboard");
        return (b, area) => Fit(b, billboard, new Rectangle(1 + (int)(Game1.currentGameTime.TotalGameTime.TotalMilliseconds % 600 / 100) * 14, 398, 14, 12), area);
    }

    /// <summary>Estrella de los eventos que duran varios días, como el mercado nocturno.</summary>
    public static void Star(SpriteBatch b, Rectangle area) => Fit(b, Game1.mouseCursors, new Rectangle(346, 392, 8, 8), area);

    public static void FishingDerby(SpriteBatch b, Rectangle area) => Fit(b, Game1.mouseCursors_1_6, new Rectangle(103, 2, 10, 11), area);

    public static void Bookseller(SpriteBatch b, Rectangle area) => Fit(b, Game1.mouseCursors_1_6, new Rectangle(71, 63, 8, 15), area);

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
