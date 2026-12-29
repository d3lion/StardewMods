using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewValley;

namespace StardewMovil.Apps;

public sealed class CalendarScreen : Screen
{
    private Season Season = Game1.season;
    private int Day = Game1.dayOfMonth;
    private Dictionary<int, List<DayEvent>> Events = new();

    public CalendarScreen() => this.Title = "Calendario";

    private Rectangle Prev => new(this.Area.X + 12, this.Area.Y + 8, 56, 44);
    private Rectangle Next => new(this.Area.Right - 68, this.Area.Y + 8, 56, 44);
    private int CellWidth => (this.Area.Width - 16) / 7;
    private int CellHeight => System.Math.Min(80, (this.Area.Height - 250) / 4);

    private Rectangle Cell(int day) => new(
        this.Area.X + 8 + (day - 1) % 7 * this.CellWidth, this.Area.Y + 90 + (day - 1) / 7 * this.CellHeight, this.CellWidth, this.CellHeight);

    public override void Refresh() => this.Events = GameData.EventsOf(this.Season);

    public override void Click(int x, int y)
    {
        int step = this.Prev.Contains(x, y) ? 3 : this.Next.Contains(x, y) ? 1 : 0;
        if (step != 0)
        {
            this.Season = (Season)(((int)this.Season + step) % 4);
            this.Day = this.Season == Game1.season ? Game1.dayOfMonth : 1;
            this.Refresh();
            Game1.playSound("shwip");
            return;
        }
        for (int day = 1; day <= 28; day++)
        {
            if (this.Cell(day).Contains(x, y))
            {
                this.Day = day;
                Game1.playSound("smallSelect");
                return;
            }
        }
    }

    public override void Draw(SpriteBatch b, Point mouse)
    {
        SpriteFont font = Game1.smallFont;
        Art.Centered(b, Text.SeasonName(this.Season), font, new Rectangle(this.Area.X, this.Area.Y + 8, this.Area.Width, 44), Theme.Ink);
        foreach ((Rectangle button, bool left) in new[] { (this.Prev, true), (this.Next, false) })
        {
            Art.Rounded(b, button, button.Contains(mouse) ? this.AccentLight : this.Accent, 2);
            Art.Arrow(b, left, button);
        }
        for (int day = 1; day <= 7; day++)
        {
            Rectangle c = this.Cell(day);
            Art.Centered(b, "LMXJVSD"[day - 1].ToString(), font, new Rectangle(c.X, c.Y - 32, c.Width, 30), Theme.Ink * 0.6f);
        }

        for (int day = 1; day <= 28; day++)
        {
            Rectangle cell = this.Cell(day);
            cell.Inflate(-2, -2);
            bool today = this.Season == Game1.season && day == Game1.dayOfMonth;
            List<DayEvent> events = this.Events.GetValueOrDefault(day) ?? new();
            Color color = events.Any(e => e.Festival) ? new Color(250, 208, 120) : Color.White;
            Art.Fill(b, cell, day == this.Day ? this.AccentLight : today ? Theme.Good : Theme.Ink * 0.2f);
            cell.Inflate(-2, -2);
            Art.Fill(b, cell, color);
            if (day == this.Day || cell.Contains(mouse))
                Art.Fill(b, cell, this.Accent * 0.2f);
            b.DrawString(font, day.ToString(), new Vector2(cell.X + 4, cell.Y), today ? Theme.Good : Theme.Ink);
            // Puede coincidir más de una cosa: abajo a la derecha, abajo a la izquierda y, si cabe, arriba.
            int half = cell.Width / 2, height = System.Math.Min(34, cell.Height - 2), slot = 0;
            foreach (DayEvent e in events.Where(e => e.Icon != null).Take(cell.Height >= 70 ? 3 : cell.Height >= 56 ? 2 : 1))
            {
                e.Icon!(b, new Rectangle(slot == 1 ? cell.X : cell.Right - half, slot == 2 ? cell.Y : cell.Bottom - height - 1, half, height));
                slot++;
            }
        }

        int y = this.Cell(28).Bottom + 10;
        b.DrawString(font, $"{Game1.shortDayDisplayNameFromDayOfSeason(this.Day)} {this.Day}", new Vector2(this.Area.X + 14, y), this.Accent);
        y += font.LineSpacing + 2;
        List<DayEvent> selected = this.Events.GetValueOrDefault(this.Day) ?? new();
        if (selected.Count == 0)
            b.DrawString(font, "Nada señalado.", new Vector2(this.Area.X + 14, y), Theme.Ink * 0.6f);
        foreach (DayEvent e in selected)
        {
            if (y + font.LineSpacing > this.Area.Bottom)
                break;
            e.Icon?.Invoke(b, new Rectangle(this.Area.X + 12, y, 32, font.LineSpacing));
            int left = e.Icon == null ? 14 : 52;
            b.DrawString(font, Art.Shorten(e.Text, font, this.Area.Width - left - 14), new Vector2(this.Area.X + left, y), Theme.Ink);
            y += font.LineSpacing;
        }
    }
}
