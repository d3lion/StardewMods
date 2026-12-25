using System;
using System.Collections.Generic;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using Microsoft.Xna.Framework.Input;
using StardewValley;
using StardewValley.Menus;

namespace StardewMovil;

/// <summary>El móvil abierto: marco, cabecera y pila de pantallas.</summary>
public sealed class PhoneMenu : IClickableMenu, IKeyboardSubscriber
{
    private const int Bezel = 16;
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

    private Rectangle ScreenArea => new(this.Inner.X, this.Inner.Y + StatusHeight + TitleHeight,
        this.Inner.Width, this.Inner.Height - StatusHeight - TitleHeight - FooterHeight);

    private void PlaceWindow()
    {
        int w = Math.Min(540, Game1.uiViewport.Width - 16);
        int h = Math.Min(760, Game1.uiViewport.Height - 16);
        this.initialize((Game1.uiViewport.Width - w) / 2, (Game1.uiViewport.Height - h) / 2, w, h);
        this.Inner = new Rectangle(this.xPositionOnScreen + Bezel, this.yPositionOnScreen + Bezel, w - Bezel * 2, h - Bezel * 2);
        this.BackButton = new Rectangle(this.Inner.X + 6, this.Inner.Y + StatusHeight + 4, 48, TitleHeight - 8);
        this.HomeButton = new Rectangle(this.Inner.Center.X - 60, this.Inner.Bottom - FooterHeight + 8, 120, FooterHeight - 16);
    }

    public override void gameWindowSizeChanged(Rectangle oldBounds, Rectangle newBounds)
    {
        this.PlaceWindow();
        foreach (Screen screen in this.Screens)
            screen.Place(this.ScreenArea);
    }

    /*** Navegación ***/

    public void Open(Screen screen)
    {
        screen.Phone = this;
        this.Screens.Push(screen);
        screen.Place(this.ScreenArea);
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
        else if (this.ScreenArea.Contains(x, y))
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
        Art.Fill(b, new Rectangle(0, 0, Game1.uiViewport.Width, Game1.uiViewport.Height), Color.Black * 0.5f);
        Art.Rounded(b, new Rectangle(this.xPositionOnScreen, this.yPositionOnScreen, this.width, this.height), Theme.Body, 8);
        Art.Fill(b, this.ScreenArea, Theme.Paper);

        this.Current.Draw(b, mouse);

        // La cabecera y el pie se dibujan después para tapar las filas a medio desplazar.
        Art.Fill(b, new Rectangle(inner.X, inner.Y, inner.Width, StatusHeight), Theme.Body);
        SpriteFont font = Game1.smallFont;
        b.DrawString(font, Text.Clock(Game1.timeOfDay), new Vector2(inner.X + 14, inner.Y + 2), Color.White);
        string money = Text.Money(Game1.player.Money);
        b.DrawString(font, money, new Vector2(inner.Right - 14 - font.MeasureString(money).X, inner.Y + 2), Color.White);

        var title = new Rectangle(inner.X, inner.Y + StatusHeight, inner.Width, TitleHeight);
        Art.Fill(b, title, Theme.Accent);
        Art.Centered(b, Art.Shorten(this.Current.Title, font, title.Width - 120), font, title, Color.White);
        if (this.Screens.Count > 1)
        {
            if (this.BackButton.Contains(mouse))
                Art.Rounded(b, this.BackButton, Theme.AccentLight, 2);
            Art.Arrow(b, true, this.BackButton);
        }

        Art.Fill(b, new Rectangle(inner.X, inner.Bottom - FooterHeight, inner.Width, FooterHeight + Bezel - 8), Theme.Body);
        Art.Rounded(b, new Rectangle(this.HomeButton.Center.X - 44, this.HomeButton.Center.Y - 6, 88, 12), this.HomeButton.Contains(mouse) ? Color.White : Color.Gray, 2);

        this.drawMouse(b);
    }
}
