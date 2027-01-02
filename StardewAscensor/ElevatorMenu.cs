using System;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Locations;
using StardewValley.Menus;

namespace StardewAscensor;

/// <summary>El panel del ascensor de la mina, con las paradas de la caverna. El juego lo dibuja igual que el suyo.</summary>
internal sealed class ElevatorMenu : MineElevatorMenu
{
    private const int Size = 44, Rows = 10;

    public ElevatorMenu(int stops)
    {
        int space = Game1.uiViewport.Width - borderWidth * 2 - 64;
        int columns = Math.Clamp((stops + Rows - 1) / Rows, Math.Min(stops, 10), Math.Max(10, space / Size));
        int rows = Math.Min((stops + columns - 1) / columns, Math.Max(1, (Game1.uiViewport.Height - borderWidth * 2 - 96) / Size));
        // Si no caben todas, quedan las más profundas.
        int first = Math.Max(0, stops - columns * rows);

        this.width = Math.Max(columns, 5) * Size + borderWidth * 2;
        this.height = rows * Size + borderWidth * 2 + 32;
        this.xPositionOnScreen = (Game1.uiViewport.Width - this.width) / 2;
        this.yPositionOnScreen = (Game1.uiViewport.Height - this.height) / 2;
        // El marco que dibuja el juego sobresale un poco por la derecha y por abajo.
        int left = this.xPositionOnScreen + (this.width - columns * Size) / 2 + 12, top = this.yPositionOnScreen + borderWidth + 26;

        this.elevators.Clear();
        int count = stops - first;
        for (int i = 0; i < count; i++)
            this.elevators.Add(new ClickableComponent(new Rectangle(left + i % columns * Size, top + i / columns * Size, Size, Size), ((first + i + 1) * ModEntry.Step).ToString())
            {
                myID = i,
                leftNeighborID = i % columns == 0 ? -1 : i - 1,
                rightNeighborID = i % columns == columns - 1 || i == count - 1 ? -1 : i + 1,
                upNeighborID = i < columns ? -1 : i - columns,
                downNeighborID = i + columns < count ? i + columns : -1,
            });

        this.initializeUpperRightCloseButton();
        if (Game1.options.snappyMenus && Game1.options.gamepadControls)
        {
            this.populateClickableComponentList();
            this.snapToDefaultClickableComponent();
        }
    }

    public override void receiveLeftClick(int x, int y, bool playSound = true)
    {
        if (this.elevators.FirstOrDefault(button => button.containsPoint(x, y)) is { } stop)
        {
            Game1.playSound("smallSelect");
            Game1.exitActiveMenu();
            Game1.player.completelyStopAnimatingOrDoingAction();
            Game1.enterMine(ModEntry.FirstLevel + int.Parse(stop.name));
            // Igual que al entrar por la puerta: empieza otra bajada.
            MineShaft.numberOfCraftedStairsUsedThisRun = 0;
        }
        else if (!this.isWithinBounds(x, y) || this.upperRightCloseButton?.containsPoint(x, y) == true)
            Game1.exitActiveMenu();
    }
}