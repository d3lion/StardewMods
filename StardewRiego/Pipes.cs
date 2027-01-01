using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI.Events;
using StardewValley;
using StardewValley.Mods;

namespace StardewRiego;

/// <summary>Las tuberías del techo y las gotas que caen al entrar. Es solo dibujo: el riego no depende de él.</summary>
internal sealed class Pipes
{
    private const int Scale = 4, SprayTime = 3000, DropTime = 600;
    private static readonly Rectangle Horizontal = new(0, 0, 16, 6), Vertical = new(16, 0, 6, 16), Joint = new(24, 0, 10, 10), Head = new(40, 0, 16, 14);

    private readonly bool Visible;
    private readonly float Opacity;
    private readonly List<Point> Soil = new();
    private Rectangle Bed;

    /// <summary>El último día que se han visto caer las gotas, y cuándo han empezado.</summary>
    private int SprayDay = -1;
    private double SprayStart = double.MinValue;

    public Pipes(bool visible, int opacity)
    {
        this.Visible = visible;
        this.Opacity = opacity / 100f;
    }

    public void Reset() => this.SprayDay = -1;

    public void Enter(GameLocation location)
    {
        if (!this.Visible || location.Name != ModEntry.GreenhouseName)
            return;
        // Se mide cada vez: otros mods cambian el mapa del invernadero.
        this.Soil.Clear();
        this.Bed = Rectangle.Empty;
        for (int x = 0; x < location.Map.Layers[0].LayerWidth; x++)
            for (int y = 0; y < location.Map.Layers[0].LayerHeight; y++)
                if (location.doesTileHaveProperty(x, y, "Diggable", "Back") != null)
                {
                    this.Soil.Add(new Point(x, y));
                    Rectangle tile = new(x * 64, y * 64, 64, 64);
                    this.Bed = this.Bed.IsEmpty ? tile : Rectangle.Union(this.Bed, tile);
                }

        if (!ModEntry.IsInstalled || this.SprayDay == Game1.Date.TotalDays)
            return;
        this.SprayDay = Game1.Date.TotalDays;
        this.SprayStart = Game1.currentGameTime.TotalGameTime.TotalMilliseconds;
        location.localSound("wateringCan");
    }

    public void Draw(RenderedStepEventArgs e)
    {
        if (e.Step != RenderSteps.World_AlwaysFront || !this.Visible || this.Bed.IsEmpty
            || Game1.currentLocation?.Name != ModEntry.GreenhouseName || !ModEntry.IsInstalled)
            return;
        Texture2D texture = Game1.content.Load<Texture2D>(ModEntry.TextureName);
        double time = Game1.currentGameTime.TotalGameTime.TotalMilliseconds - this.SprayStart;
        if (time < SprayTime)
            this.DrawDrops(e.SpriteBatch, texture, (int)time);
        this.DrawPipes(e.SpriteBatch, texture);
    }

    /// <summary>Una tubería a lo largo de la pared del fondo, de la que salen otras sobre las parcelas, entre casilla y casilla.</summary>
    private void DrawPipes(SpriteBatch b, Texture2D texture)
    {
        int columns = Math.Max(1, (int)Math.Round(this.Bed.Width / 256f)), rows = Math.Max(1, (int)Math.Round(this.Bed.Height / 208f));
        int top = Math.Max(0, this.Bed.Top - 76 * Scale);
        int Column(int i) => this.Bed.Left + (2 * i + 1) * this.Bed.Width / (2 * columns);
        int Row(int i) => this.Bed.Top + (2 * i + 1) * this.Bed.Height / (2 * rows);

        for (int x = Column(0); x < Column(columns - 1); x += 64)
            Piece(Horizontal, x, top - 3 * Scale, Math.Min(64, Column(columns - 1) - x) / Scale, 6);
        for (int i = 0; i < columns; i++)
        {
            for (int y = top; y < Row(rows - 1); y += 64)
                Piece(Vertical, Column(i) - 3 * Scale, y, 6, Math.Min(64, Row(rows - 1) - y) / Scale);
            Piece(Joint, Column(i) - 5 * Scale, top - 5 * Scale, 10, 10);
            for (int j = 0; j < rows; j++)
                Piece(Head, Column(i) - 8 * Scale, Row(j) - 7 * Scale, 16, 14);
        }

        void Piece(Rectangle source, int x, int y, int width, int height)
        {
            source.Width = width;
            source.Height = height;
            b.Draw(texture, Game1.GlobalToLocal(Game1.viewport, new Vector2(x, y)), source, Color.White * this.Opacity, 0f, Vector2.Zero, Scale, SpriteEffects.None, 1f);
        }
    }

    /// <summary>En cada casilla cae una gota tras otra: baja y salpica.</summary>
    private void DrawDrops(SpriteBatch b, Texture2D texture, int time)
    {
        float fade = Math.Min(1f, (SprayTime - time) / 400f);
        foreach (Point tile in this.Soil)
        {
            int phase = (time + (tile.X * 7 + tile.Y * 13) % 12 * 50) % DropTime;
            bool falling = phase < DropTime * 2 / 3;
            int frame = falling ? 0 : phase < DropTime * 5 / 6 ? 1 : 2;
            float height = falling ? 96f * (1f - phase / (DropTime * 2 / 3f)) : 0f;
            Vector2 position = new(tile.X * 64 + (tile.X * 5 + tile.Y * 3) % 4 * 8 - 12, tile.Y * 64 - height);
            b.Draw(texture, Game1.GlobalToLocal(Game1.viewport, position), new Rectangle(16 + frame * 16, 16, 16, 16), Color.White * (0.85f * fade), 0f, Vector2.Zero, Scale, SpriteEffects.None, 1f);
        }
    }
}
