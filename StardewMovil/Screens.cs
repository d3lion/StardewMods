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

public enum RowKind { Header, Text, Item, Button }

public sealed class Row
{
    public RowKind Kind { get; init; }
    public string Text { get; init; } = "";
    public string? Sub { get; init; }
    public string? Right { get; init; }
    public Color? Color { get; init; }
    public Color? RightColor { get; init; }
    public Action<SpriteBatch, Rectangle>? Icon { get; init; }
    public Action? OnClick { get; init; }
    public Rectangle Bounds { get; internal set; }

    // Ninguna fila puede ser más alta que la cabecera del móvil: es la que tapa lo que sobresale al desplazar.
    public int Height => this.Kind switch
    {
        RowKind.Header => 44,
        RowKind.Text => Game1.smallFont.LineSpacing,
        RowKind.Button => 60,
        _ => 68,
    };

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
                DrawRow(b, row, row.OnClick != null && list.Contains(mouse) && row.Bounds.Contains(mouse));
        }

        if (this.ContentHeight > list.Height)
        {
            int height = Math.Max(32, list.Height * list.Height / this.ContentHeight);
            int y = list.Y + (list.Height - height) * this.Offset / (this.ContentHeight - list.Height);
            Art.Fill(b, new Rectangle(list.Right - 8, y, 6, height), Theme.Ink * 0.35f);
        }

        if (this.Searchable)
        {
            Art.Fill(b, new Rectangle(this.Area.X, this.Area.Y, this.Area.Width, SearchHeight), Theme.Paper);
            var box = new Rectangle(this.Area.X + Pad, this.Area.Y + 8, this.Area.Width - Pad * 2, SearchHeight - 14);
            Art.Rounded(b, box, Color.White, 2);
            bool empty = this.Query.Length == 0;
            string cursor = Game1.currentGameTime.TotalGameTime.TotalMilliseconds % 1000 < 500 ? "|" : "";
            b.DrawString(Game1.smallFont, empty ? "Buscar..." : this.Query + cursor, new Vector2(box.X + 12, box.Y + 8), Theme.Ink * (empty ? 0.45f : 1f));
        }
    }

    private static void DrawRow(SpriteBatch b, Row row, bool hover)
    {
        Rectangle r = row.Bounds;
        Color ink = row.Color ?? Theme.Ink;
        SpriteFont font = Game1.smallFont;
        switch (row.Kind)
        {
            case RowKind.Header:
                b.DrawString(font, row.Text, new Vector2(r.X, r.Y + 12), row.Color ?? Theme.Accent);
                Art.Fill(b, new Rectangle(r.X, r.Bottom - 4, r.Width, 2), Theme.Accent * 0.4f);
                return;

            case RowKind.Text:
                b.DrawString(font, row.Text, new Vector2(r.X, r.Y), ink);
                return;

            case RowKind.Button:
                bool enabled = row.OnClick != null;
                Art.Rounded(b, new Rectangle(r.X, r.Y + 6, r.Width, r.Height - 12), enabled ? (hover ? Theme.AccentLight : Theme.Accent) : Theme.Ink * 0.35f, 2);
                Art.Centered(b, row.Text, font, r, Color.White);
                return;
        }

        if (hover)
            Art.Fill(b, r, Theme.Accent * 0.15f);
        int left = r.X + 4;
        if (row.Icon != null)
        {
            row.Icon(b, new Rectangle(left, r.Y + 10, 48, 48));
            left += 60;
        }
        int right = r.Right - 4;
        if (row.Right != null)
        {
            Vector2 size = font.MeasureString(row.Right);
            right -= (int)size.X;
            b.DrawString(font, row.Right, new Vector2(right, (int)(r.Center.Y - size.Y / 2) + 2), row.RightColor ?? Theme.Ink * 0.7f);
            right -= 10;
        }
        string text = Art.Shorten(row.Text, font, right - left);
        if (row.Sub == null)
            b.DrawString(font, text, new Vector2(left, (int)(r.Center.Y - font.LineSpacing / 2f) + 2), ink);
        else
        {
            b.DrawString(font, text, new Vector2(left, r.Y + 6), ink);
            b.DrawString(font, Art.Shorten(row.Sub, font, right - left), new Vector2(left, r.Y + 34), ink * 0.6f);
        }
        Art.Fill(b, new Rectangle(r.X, r.Bottom - 1, r.Width, 1), Theme.Ink * 0.12f);
    }
}

public static class Theme
{
    public static readonly Color Body = new(38, 34, 52);
    public static readonly Color Paper = new(253, 243, 220);
    public static readonly Color Ink = new(62, 40, 44);
    public static readonly Color Accent = new(38, 116, 128);
    public static readonly Color AccentLight = new(58, 148, 160);
    public static readonly Color Good = new(36, 128, 56);
    public static readonly Color Bad = new(184, 48, 40);
    public static readonly Color Warn = new(176, 104, 16);
}
