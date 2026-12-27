using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace LandauEngineer;

/// <summary>El móvil abierto: marco, cabecera y pila de pantallas.</summary>
public sealed class PhoneMenu : IClickableMenu, IKeyboardSubscriber
{
    private const int Bezel = 20;
    private const int StatusHeight = 34;
    private const int TitleHeight = 52;
    private const int FooterHeight = 56;

    private readonly Stack<Screen> Screens = new();
    private Rectangle Inner, BackButton, HomeButton;
    private bool AcceptText;

    public Screen Current => this.Screens.Peek();
    public bool Selected { get; set; }

    public PhoneMenu(Screen home)
    {
        this.PlaceWindow();
        this.Open(home);
    }

    private Rectangle AreaOf(Screen screen)
    {
        int top = StatusHeight + (screen.FullScreen ? 0 : TitleHeight);
        return new Rectangle(this.Inner.X, this.Inner.Y + top, this.Inner.Width, this.Inner.Height - top - FooterHeight);
    }

    private void PlaceWindow()
    {
        // Múltiplos de 4: el tamaño de cada píxel del dibujo.
        int w = Math.Min(552, Game1.uiViewport.Width - 16) / 4 * 4;
        int h = Math.Min(776, Game1.uiViewport.Height - 16) / 4 * 4;
        this.initialize((Game1.uiViewport.Width - w) / 2, (Game1.uiViewport.Height - h) / 2, w, h);
        this.Inner = new Rectangle(this.xPositionOnScreen + Bezel, this.yPositionOnScreen + Bezel, w - Bezel * 2, h - Bezel * 2);
        this.BackButton = new Rectangle(this.Inner.X + 6, this.Inner.Y + StatusHeight + 4, 48, TitleHeight - 8);
        this.HomeButton = new Rectangle(this.Inner.Center.X - 60, this.Inner.Bottom - FooterHeight + 8, 120, FooterHeight - 16);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        this.PlaceWindow();
        foreach (Screen screen in this.Screens)
            screen.Place(this.AreaOf(screen));
    }

    /*** Navegación ***/

    public void Open(Screen screen)
    {
        screen.Phone = this;
        if (screen.Accent == default)
            screen.Accent = this.Screens.Count > 0 ? this.Current.Accent : Theme.Accent;
        this.Screens.Push(screen);
        screen.Place(this.AreaOf(screen));
        this.UpdateKeyboard();
    }

    /// <summary>Vuelve a la pantalla anterior o, desde el inicio, cierra el móvil.</summary>
    public void Back()
    {
        if (this.Screens.Count <= 1)
        {
            this.exitThisMenu();
            return;
        }
        this.Screens.Pop();
        this.Current.Refresh();
        this.UpdateKeyboard();
        Game1.playSound("smallSelect");
    }

    public void Home()
    {
        if (this.Screens.Count <= 1)
        {
            this.exitThisMenu();
            return;
        }
        while (this.Screens.Count > 1)
            this.Screens.Pop();
        this.Current.Refresh();
        this.UpdateKeyboard();
        Game1.playSound("smallSelect");
    }

    private void UpdateKeyboard()
    {
        this.AcceptText = false;
        if (this.Current.AcceptsText)
            Game1.keyboardDispatcher.Subscriber = this;
        else
            this.ReleaseKeyboard();
    }

    public void ReleaseKeyboard()
    {
        if (ReferenceEquals(Game1.keyboardDispatcher.Subscriber, this))
            Game1.keyboardDispatcher.Subscriber = null;
    }

    /*** Entrada ***/

    public void RecieveTextInput(char inputChar) => this.RecieveTextInput(inputChar.ToString());

    public void RecieveTextInput(string text)
    {
        if (this.AcceptText)
            this.Current.Type(text);
    }

    public void RecieveCommandInput(char command)
    {
        if (command == '\b')
            this.Current.Backspace();
    }

    public void RecieveSpecialInput(Keys key) { }

    // Escape lo gestiona ModEntry. La tecla de menú cierra el móvil, salvo mientras se escribe en un buscador.
    public override void receiveKeyPress(Keys key)
    {
        if (!this.Current.AcceptsText && Game1.options.doesInputListContain(Game1.options.menuButton, key) && key != Keys.Escape)
            this.exitThisMenu();
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.Screens.Count > 1 && this.BackButton.Contains(x, y))
            this.Back();
        else if (this.HomeButton.Contains(x, y))
            this.Home();
        else if (this.AreaOf(this.Current).Contains(x, y))
            this.Current.Click(x, y);
        else if (!this.isWithinBounds(x, y))
            this.exitThisMenu();
    }

    public override void receiveRightClick(int x, int y, bool playSound = true) => this.Back();

    public override void receiveScrollWheelAction(int direction) => this.Current.Scroll(-Math.Sign(direction) * 68);

    public override void update(GameTime time)
    {
        base.update(time);
        if (!this.AcceptText && Game1.input.GetKeyboardState().GetPressedKeys().Length == 0)
            this.AcceptText = true;
    }

    /*** Dibujo ***/

    public override void draw(SpriteBatch b)
    {
        Point mouse = new(Game1.getMouseX(true), Game1.getMouseY(true));
        Rectangle inner = this.Inner;
        Screen screen = this.Current;
        Art.Fill(b, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.5f);

        // Botones laterales y fondo.
        Art.Fill(b, new Rectangle(this.xPositionOnScreen + this.width - 4, this.yPositionOnScreen + 128, 8, 72), new Color(54, 26, 34));
        Art.Fill(b, new Rectangle(this.xPositionOnScreen + this.width - 4, this.yPositionOnScreen + 132, 4, 64), new Color(196, 108, 68));
        if (screen.FullScreen)
            Art.Wallpaper(b, inner);
        else
            Art.Fill(b, inner, Theme.Paper);

        this.DrawClipped(b, this.AreaOf(screen), () => screen.Draw(b, mouse));

        this.DrawStatus(b, screen);
        if (!screen.FullScreen)
        {
            var title = new Rectangle(inner.X, inner.Y + StatusHeight, inner.Width, TitleHeight);
            Art.Fill(b, title, screen.Accent);
            Art.Fill(b, new Rectangle(title.X, title.Bottom - 4, title.Width, 4), Color.Lerp(screen.Accent, Color.Black, 0.3f));
            Art.Centered(b, Art.Shorten(screen.Title, Game1.smallFont, title.Width - 120), Game1.smallFont, title, Color.White);
            if (this.Screens.Count > 1)
            {
                if (this.BackButton.Contains(mouse))
                    Art.Rounded(b, this.BackButton, screen.AccentLight, 2);
                Art.Arrow(b, true, this.BackButton);
            }
            var footer = new Rectangle(inner.X, inner.Bottom - FooterHeight, inner.Width, FooterHeight);
            Art.Fill(b, footer, Theme.Edge);
            Art.Fill(b, new Rectangle(footer.X, footer.Y, footer.Width, 4), Color.Lerp(Theme.Edge, Theme.Ink, 0.2f));
        }
        bool hover = this.HomeButton.Contains(mouse);
        var pill = new Rectangle(this.HomeButton.Center.X - 48, this.HomeButton.Center.Y - 6, 96, 12);
        Art.Rounded(b, pill, screen.FullScreen ? Color.White * (hover ? 1f : 0.8f) : hover ? screen.Accent : Theme.Ink * 0.6f, 2);

        // El marco va encima para redondear las esquinas de la pantalla.
        Art.PhoneFrame(b, new Rectangle(this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height));
        Art.Fill(b, new Rectangle(inner.Center.X - 32, this.yPositionOnScreen + 12, 48, 4), new Color(120, 108, 144));
        Art.Fill(b, new Rectangle(inner.Center.X + 28, this.yPositionOnScreen + 12, 4, 4), new Color(120, 200, 230));

        this.drawMouse(b);
    }

    private void DrawStatus(SpriteBatch b, Screen screen)
    {
        Rectangle inner = this.Inner;
        SpriteFont font = Game1.smallFont;
        Art.Fill(b, new Rectangle(inner.X, inner.Y, inner.Width, StatusHeight), screen.FullScreen ? new Color(34, 26, 52) * 0.55f : Color.Lerp(screen.Accent, Color.Black, 0.4f));
        if (screen is not Apps.HomeScreen { ShowClock: true })
            b.DrawString(font, Text.Clock(Game1.timeOfDay), new Vector2(inner.X + 20, inner.Y + 4), Color.White);

        // La batería se gasta a lo largo del día, de 6:00 a 2:00.
        var battery = new Rectangle(inner.Right - 60, inner.Y + 10, 36, 18);
        float charge = Math.Clamp((2600 - Game1.timeOfDay) / 2000f, 0.1f, 1f);
        Art.Rounded(b, battery, Color.White, 2);
        Art.Fill(b, new Rectangle(battery.Right, battery.Y + 6, 4, 6), Color.White);
        battery.Inflate(-3, -3);
        Art.Fill(b, battery, new Color(52, 44, 70));
        Art.Fill(b, new Rectangle(battery.X, battery.Y, (int)(battery.Width * charge), battery.Height), charge > 0.25f ? new Color(116, 204, 84) : new Color(240, 92, 76));

        string money = Text.Money(Game1.player.Money);
        int x = inner.Right - 76 - (int)font.MeasureString(money).X;
        b.DrawString(font, money, new Vector2(x, inner.Y + 4), Color.White);
        Art.Coin(b, new Rectangle(x - 28, inner.Y + 8, 20, 20));
    }

    /// <summary>Dibuja sin salirse de la zona, para que las filas a medio desplazar no asomen.</summary>
    private void DrawClipped(SpriteBatch b, Rectangle area, Action content)
    {
        GraphicsDevice device = b.GraphicsDevice;
        Rectangle previous = device.ScissorRectangle;
        b.End();
        b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp, null, Utility.ScissorEnabled);
        device.ScissorRectangle = Rectangle.Intersect(area, new Rectangle(0, 0, device.Viewport.Width, device.Viewport.Height));
        try
        {
            content();
        }
        finally
        {
            b.End();
            device.ScissorRectangle = previous;
            b.Begin(SpriteSortMode.Deferred, BlendState.AlphaBlend, SamplerState.PointClamp);
        }
    }
}