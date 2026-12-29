using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewMovil;

/// <summary>Una pantalla del móvil. <c>Area</c> es la zona útil entre la cabecera y la barra inferior.</summary>
public abstract class Screen
{
    public string Title { get; protected init; } = "";
    public PhoneMenu Phone { get; internal set; } = null!;
    public Rectangle Area { get; private set; }

    /// <summary>Color de la app; si no se indica, se hereda de la pantalla anterior.</summary>
    public Color Accent { get; set; }
    public Color AccentLight => Color.Lerp(this.Accent, Color.White, 0.2f);

    /// <summary>Sin barra de título y sobre el fondo de pantalla.</summary>
    public virtual bool FullScreen => false;

    public void Place(Rectangle area)
    {
        this.Area = area;
        this.Refresh();
    }

    public virtual void Refresh() { }
    public abstract void Draw(SpriteBatch b, Point mouse);
    public virtual void Click(int x, int y) { }
    public virtual void Scroll(int amount) { }
    public virtual bool AcceptsText => false;
    public virtual void Type(string text) { }
    public virtual void Backspace() { }
}

public enum RowKind { Header, Text, Item, Button, Card, Picture }

public sealed class Row
{
    public RowKind Kind { get; init; }
    public string Text { get; init; } = "";
    public string? Sub { get; init; }
    public string? Right { get; init; }
    public Color? Color { get; init; }
    public Color? RightColor { get; init; }
    public IReadOnlyList<string> Lines { get; init; } = Array.Empty<string>();
    public bool Indent { get; init; }
    public bool Dot { get; init; }
    public Action<SpriteBatch, Rectangle>? Icon { get; init; }
    public Action? OnClick { get; init; }
    /// <summary>Alto del dibujo en las filas <see cref="RowKind.Picture"/>, que usan <see cref="Icon"/> a todo lo ancho.</summary>
    public int PictureHeight { get; init; }
    public Rectangle Bounds { get; internal set; }

    public int Height => this.Kind switch
    {
        RowKind.Header => 44,
        RowKind.Text => Game1.smallFont.LineSpacing,
        RowKind.Button => 64,
        RowKind.Picture => this.PictureHeight + 10,
        RowKind.Card => Math.Max(CardIcon + 30, 56 + this.Lines.Count * Game1.smallFont.LineSpacing),
        _ => 80 + (Math.Max(1, this.TextLines.Count) - 1 + Math.Max(1, this.SubLines.Count) - 1) * Game1.smallFont.LineSpacing,
    };

    /// <summary>Título y detalle de una fila <see cref="RowKind.Item"/>, partidos si no caben en una línea.</summary>
    public IReadOnlyList<string> TextLines { get; private set; } = Array.Empty<string>();
    public IReadOnlyList<string> SubLines { get; private set; } = Array.Empty<string>();

    internal void Fit(int rowWidth)
    {
        if (this.Kind != RowKind.Item)
            return;
        int width = rowWidth - 22 - (this.Icon == null ? 0 : 60) - (this.Right == null ? 0 : (int)Game1.smallFont.MeasureString(this.Right).X + 10);
        this.TextLines = Split(this.Text, width);
        this.SubLines = this.Sub == null ? Array.Empty<string>() : Split(this.Sub, width);
    }

    private static IReadOnlyList<string> Split(string text, int width) =>
        Game1.smallFont.MeasureString(text).X <= width ? new[] { text } : Art.Wrap(text, width - 16).Select(line => line.TrimEnd()).ToList();

    public const int CardIcon = 72;

    /// <summary>Texto de una tarjeta, partido para que quepa junto al icono.</summary>
    public static IReadOnlyList<string> CardLines(string text, int width) => Art.Wrap(text, width - CardIcon - 40).ToList();

    public static IEnumerable<Row> Bullet(string text, int width) =>
        Art.Wrap(text, width - 24).Select((line, i) => new Row { Kind = RowKind.Text, Text = line, Indent = true, Dot = i == 0 });

    public static Row Header(string text) => new() { Kind = RowKind.Header, Text = text };

    public static IEnumerable<Row> Paragraph(string text, int width, Color? color = null) =>
        Art.Wrap(text, width).Select(line => new Row { Kind = RowKind.Text, Text = line, Color = color });
}

/// <summary>Pantalla formada por filas, con desplazamiento y buscador opcional.</summary>
public sealed class RowsScreen : Screen
{
    private const int Pad = 16;
    private const int SearchHeight = 56;

    private readonly Func<RowsScreen, IEnumerable<Row>> Build;
    private readonly bool Searchable;
    private int Offset;
    private int ContentHeight;

    public string Query { get; private set; } = "";
    public List<Row> Rows { get; private set; } = new();
    public int TextWidth => this.Area.Width - Pad * 2 - 8;
    public override bool AcceptsText => this.Searchable;

    private Rectangle ListArea => this.Searchable
        ? new Rectangle(this.Area.X, this.Area.Y + SearchHeight, this.Area.Width, this.Area.Height - SearchHeight)
        : this.Area;

    public RowsScreen(string title, Func<RowsScreen, IEnumerable<Row>> build, bool searchable = false)
    {
        this.Title = title;
        this.Build = build;
        this.Searchable = searchable;
    }

    public bool Matches(string name) =>
        Game1.content != null && System.Globalization.CultureInfo.InvariantCulture.CompareInfo.IndexOf(
            name, this.Query.Trim(), System.Globalization.CompareOptions.IgnoreCase | System.Globalization.CompareOptions.IgnoreNonSpace) >= 0;

    public override void Refresh()
    {
        this.Rows = this.Build(this).ToList();
        foreach (Row row in this.Rows)
            row.Fit(this.Area.Width - Pad * 2 - 8);
        this.ContentHeight = this.Rows.Sum(r => r.Height) + Pad * 2;
        this.Scroll(0);
    }

    public override void Scroll(int amount)
    {
        this.Offset = Math.Clamp(this.Offset + amount, 0, Math.Max(0, this.ContentHeight - this.ListArea.Height));
        int y = this.ListArea.Y + Pad - this.Offset;
        foreach (Row row in this.Rows)
        {
            row.Bounds = new Rectangle(this.Area.X + Pad, y, this.Area.Width - Pad * 2 - 8, row.Height);
            y += row.Height;
        }
    }

    public override void Click(int x, int y)
    {
        if (!this.ListArea.Contains(x, y))
            return;
        Row? row = this.Rows.FirstOrDefault(r => r.OnClick != null && r.Bounds.Contains(x, y));
        if (row != null)
        {
            Game1.playSound("smallSelect");
            row.OnClick!();
        }
    }

    public override void Type(string text)
    {
        string clean = new(text.Where(c => c >= ' ' && Game1.smallFont.Characters.Contains(c)).ToArray());
        this.SetQuery((this.Query + clean)[..Math.Min(24, this.Query.Length + clean.Length)]);
    }

    public override void Backspace()
    {
        if (this.Query.Length > 0)
            this.SetQuery(this.Query[..^1]);
    }

    private void SetQuery(string query)
    {
        this.Query = query;
        this.Offset = 0;
        this.Refresh();
    }

    public override void Draw(SpriteBatch b, Point mouse)
    {
        Rectangle list = this.ListArea;
        foreach (Row row in this.Rows)
        {
            if (row.Bounds.Bottom > list.Y && row.Bounds.Y < list.Bottom)
                this.DrawRow(b, row, row.OnClick != null && list.Contains(mouse) && row.Bounds.Contains(mouse));
        }

        if (this.ContentHeight > list.Height)
        {
            int height = Math.Max(32, list.Height * list.Height / this.ContentHeight);
            int y = list.Y + (list.Height - height) * this.Offset / (this.ContentHeight - list.Height);
            Art.Rounded(b, new Rectangle(list.Right - 12, y, 8, height), this.Accent * 0.6f, 2);
        }

        if (this.Searchable)
        {
            Art.Fill(b, new Rectangle(this.Area.X, this.Area.Y, this.Area.Width, SearchHeight), Theme.Paper);
            var box = new Rectangle(this.Area.X + Pad, this.Area.Y + 8, this.Area.Width - Pad * 2, SearchHeight - 14);
            Art.Rounded(b, box, this.Accent, 2);
            box.Inflate(-2, -2);
            Art.Rounded(b, box, Color.White, 2);
            bool empty = this.Query.Length == 0;
            string cursor = Game1.currentGameTime.TotalGameTime.TotalMilliseconds % 1000 < 500 ? "|" : "";
            b.DrawString(Game1.smallFont, empty ? "Buscar..." : this.Query + cursor, new Vector2(box.X + 12, box.Y + 8), Theme.Ink * (empty ? 0.45f : 1f));
        }
    }

    private void DrawRow(SpriteBatch b, Row row, bool hover)
    {
        Rectangle r = row.Bounds;
        Color ink = row.Color ?? Theme.Ink;
        SpriteFont font = Game1.smallFont;
        switch (row.Kind)
        {
            case RowKind.Header:
                b.DrawString(font, row.Text, new Vector2(r.X, r.Y + 12), row.Color ?? this.Accent);
                Art.Fill(b, new Rectangle(r.X, r.Bottom - 4, r.Width, 2), this.Accent * 0.4f);
                return;

            case RowKind.Text:
                if (row.Dot)
                    Art.Fill(b, new Rectangle(r.X + 4, r.Y + font.LineSpacing / 2 - 4, 8, 8), this.Accent);
                b.DrawString(font, row.Text, new Vector2(r.X + (row.Indent ? 24 : 0), r.Y), ink);
                return;

            case RowKind.Button:
                bool enabled = row.OnClick != null;
                Color face = enabled ? (hover ? this.AccentLight : this.Accent) : new Color(150, 136, 130);
                var button = new Rectangle(r.X, r.Y + 6, r.Width, r.Height - 14);
                Art.Rounded(b, button, Color.Lerp(face, Color.Black, 0.35f), 2);
                button.Height -= 4;
                Art.Rounded(b, button, face, 2);
                Art.Centered(b, row.Text, font, button, Color.White);
                return;

            case RowKind.Picture:
                r.Height -= 6;
                Art.Card(b, r, Theme.Card);
                r.Inflate(-4, 0);
                row.Icon?.Invoke(b, r);
                return;

            case RowKind.Card:
                this.DrawCard(b, row, hover);
                return;
        }

        r.Height -= 6;
        Art.Card(b, r, hover ? Color.Lerp(Theme.Card, this.Accent, 0.15f) : Theme.Card);
        r.Height -= 4;
        int left = r.X + 10;
        if (row.Icon != null)
        {
            row.Icon(b, new Rectangle(left, r.Center.Y - 24, 48, 48));
            left += 60;
        }
        int right = r.Right - 12;
        if (row.Right != null)
        {
            Vector2 size = font.MeasureString(row.Right);
            right -= (int)size.X;
            b.DrawString(font, row.Right, new Vector2(right, (int)(r.Center.Y - size.Y / 2) + 2), row.RightColor ?? Theme.Ink * 0.7f);
            right -= 10;
        }
        int y = row.Sub == null ? (int)(r.Center.Y - row.TextLines.Count * font.LineSpacing / 2f) + 2 : r.Y + 6;
        foreach (string line in row.TextLines)
        {
            b.DrawString(font, Art.Shorten(line, font, right - left), new Vector2(left, y), ink);
            y += font.LineSpacing;
        }
        y += 27 - font.LineSpacing;
        foreach (string line in row.SubLines)
        {
            b.DrawString(font, Art.Shorten(line, font, right - left), new Vector2(left, y), ink * 0.65f);
            y += font.LineSpacing;
        }
    }

    /// <summary>Tarjeta alta con icono grande y descripción, para la tienda de apps.</summary>
    private void DrawCard(SpriteBatch b, Row row, bool hover)
    {
        Rectangle r = row.Bounds;
        SpriteFont font = Game1.smallFont;
        r.Height -= 8;
        Art.Card(b, r, hover ? Color.Lerp(Theme.Card, this.Accent, 0.15f) : Theme.Card);
        row.Icon?.Invoke(b, new Rectangle(r.X + 10, r.Y + 9, Row.CardIcon, Row.CardIcon));
        int left = r.X + Row.CardIcon + 24, right = r.Right - 12;
        if (row.Right != null)
        {
            right -= (int)font.MeasureString(row.Right).X;
            b.DrawString(font, row.Right, new Vector2(right, r.Y + 8), row.RightColor ?? Theme.Ink);
            right -= 10;
        }
        b.DrawString(font, Art.Shorten(row.Text, font, right - left), new Vector2(left, r.Y + 8), row.Color ?? this.Accent);
        for (int i = 0; i < row.Lines.Count; i++)
            b.DrawString(font, row.Lines[i], new Vector2(left, r.Y + 10 + (i + 1) * font.LineSpacing), Theme.Ink * 0.85f);
    }
}

public static class Theme
{
    public static readonly Color Body = new(38, 34, 52);
    public static readonly Color Paper = new(246, 230, 200);
    public static readonly Color Ink = new(62, 40, 44);
    public static readonly Color Accent = new(38, 116, 128);
    public static readonly Color Card = new(255, 251, 240);
    public static readonly Color Edge = new(222, 200, 164);
    public static readonly Color Good = new(36, 128, 56);
    public static readonly Color Bad = new(184, 48, 40);
    public static readonly Color Warn = new(176, 104, 16);
}
