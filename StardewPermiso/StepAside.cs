using System;
using System.Collections.Generic;
using System.Linq;
using Microsoft.Xna.Framework;
using StardewValley;

namespace StardewPermiso;

/// <summary>Aparta a los vecinos y los devuelve a su sitio. Solo lo usa el anfitrión.</summary>
public sealed class StepAside
{
    /// <summary>Arriba, derecha, abajo e izquierda, como las direcciones del juego.</summary>
    public static readonly Point[] Steps = { new(0, -1), new(1, 0), new(0, 1), new(-1, 0) };

    private const int MaxSteps = 3, Speed = 5;

    private sealed class Mover
    {
        public NPC Npc = null!;
        public GameLocation Location = null!;
        public Vector2 Home;
        public int Facing;

        /// <summary>Posiciones que le faltan por recorrer, y las que ha dejado atrás.</summary>
        public readonly Queue<Vector2> Path = new();
        public readonly Stack<Vector2> Trail = new();
        public bool Returning;
        public int Waited;
    }

    private readonly List<Mover> Movers = new();

    public void Clear() => this.Movers.Clear();

    /// <summary>Si va andando a algún sitio: ya se quitará, y moverlo estropearía su camino.</summary>
    private static bool IsWalking(NPC npc) => npc.controller != null || npc.temporaryController != null || npc.isMovingOnPathFindPath.Value;

    public void Push(NPC npc, int direction)
    {
        Mover? mover = this.Movers.FirstOrDefault(mover => mover.Npc == npc);
        if (IsWalking(npc) || npc.isSleeping.Value || npc.currentLocation == null || mover?.Path.Count > 0)
            return;
        List<Point> route = FindRoute(npc, direction);
        if (route.Count == 0)
            return;
        if (mover == null)
        {
            mover = new Mover { Npc = npc, Location = npc.currentLocation, Home = npc.Position, Facing = npc.FacingDirection };
            this.Movers.Add(mover);
        }
        mover.Returning = false;
        mover.Waited = 0;
        Vector2 position = npc.Position;
        foreach (Point step in route)
        {
            mover.Trail.Push(position);
            position += new Vector2(step.X, step.Y) * Game1.tileSize;
            mover.Path.Enqueue(position);
        }
    }

    /// <summary>Los pasos hasta el mejor hueco cercano: mejor a un lado que más adelante, y lejos de las salidas.</summary>
    private static List<Point> FindRoute(NPC npc, int direction)
    {
        Point start = npc.TilePoint, forward = Steps[direction];
        Dictionary<Point, List<Point>> routes = new() { [start] = new() };
        Queue<Point> pending = new();
        pending.Enqueue(start);
        List<Point> best = new();
        int bestCost = int.MaxValue;
        while (pending.Count > 0)
        {
            Point from = pending.Dequeue();
            if (routes[from].Count >= MaxSteps)
                continue;
            foreach (Point step in Steps)
            {
                Point tile = from + step;
                if (routes.ContainsKey(tile) || !IsFree(npc, start, tile))
                    continue;
                List<Point> route = routes[tile] = routes[from].Append(step).ToList();
                pending.Enqueue(tile);
                Point moved = tile - start;
                bool sameLine = (forward.X != 0 ? moved.Y : moved.X) == 0;
                int cost = route.Count * 2 + (sameLine ? 3 : 0) + (IsNearExit(npc.currentLocation, tile) ? 3 : 0);
                if (cost < bestCost)
                    (best, bestCost) = (route, cost);
            }
        }
        return best;
    }

    private static bool IsFree(NPC npc, Point start, Point tile)
    {
        GameLocation location = npc.currentLocation;
        Rectangle box = npc.GetBoundingBox();
        box.Offset((tile.X - start.X) * Game1.tileSize, (tile.Y - start.Y) * Game1.tileSize);
        return location.isTileOnMap(tile.X, tile.Y)
            && location.isTilePassable(new Vector2(tile.X, tile.Y))
            && location.doesTileHaveProperty(tile.X, tile.Y, "NPCBarrier", "Back") == null
            && location.doesTileHaveProperty(tile.X, tile.Y, "TouchAction", "Back") == null
            && !location.warps.Any(warp => warp.X == tile.X && warp.Y == tile.Y)
            && !location.doors.ContainsKey(tile)
            && !location.interiorDoors.ContainsKey(tile)
            && !location.farmers.Any(farmer => farmer.GetBoundingBox().Intersects(box))
            && !location.characters.Any(other => other != npc && other.GetBoundingBox().Intersects(box))
            && !location.isCollidingPosition(box, Game1.viewport, false, 0, false, npc, true, skipCollisionEffects: true);
    }

    private static bool IsNearExit(GameLocation location, Point tile) =>
        location.warps.Any(warp => Math.Abs(warp.X - tile.X) + Math.Abs(warp.Y - tile.Y) <= 1)
        || Steps.Any(step => location.doors.ContainsKey(tile + step) || location.interiorDoors.ContainsKey(tile + step));

    public void Update(int wait)
    {
        for (int i = this.Movers.Count - 1; i >= 0; i--)
            if (!this.Update(this.Movers[i], wait))
                this.Movers.RemoveAt(i);
    }

    /// <summary>Devuelve false cuando ya no hay nada que hacer con él.</summary>
    private bool Update(Mover mover, int wait)
    {
        NPC npc = mover.Npc;
        if (npc.currentLocation != mover.Location || !mover.Location.characters.Contains(npc))
            return false;
        // Le toca ir a otro sitio: su camino empieza donde estaba.
        if (IsWalking(npc))
        {
            if (npc.IsVillager)
                npc.Position = mover.Home;
            return false;
        }

        if (mover.Path.Count > 0)
        {
            Walk(mover);
            return mover.Path.Count > 0 || !mover.Returning;
        }
        // Las mascotas y los niños no tienen un sitio fijo.
        if (!npc.IsVillager)
            return false;
        if (++mover.Waited < wait)
            return true;
        if (!mover.Location.farmers.Any())
        {
            GoHome(mover);
            return false;
        }
        // Mientras haya alguien por medio, espera. Al otro lado de un mostrador no estorba.
        Rectangle home = npc.GetBoundingBox();
        home.Offset((int)(mover.Home.X - npc.Position.X), (int)(mover.Home.Y - npc.Position.Y));
        Rectangle area = Rectangle.Union(home, npc.GetBoundingBox());
        home.Inflate(Game1.tileSize / 2, Game1.tileSize / 2);
        if (mover.Location.farmers.Any(farmer => farmer.GetBoundingBox().Intersects(home) || farmer.GetBoundingBox().Intersects(area)))
            return true;
        mover.Returning = true;
        while (mover.Trail.Count > 0)
            mover.Path.Enqueue(mover.Trail.Pop());
        return true;
    }

    private static void Walk(Mover mover)
    {
        NPC npc = mover.Npc;
        Vector2 target = mover.Path.Peek(), left = target - npc.Position;
        bool still = npc.Sprite.CurrentAnimation == null;
        if (left.Length() <= Speed)
        {
            npc.Position = target;
            mover.Path.Dequeue();
            if (mover.Path.Count == 0 && still)
            {
                npc.Halt();
                npc.faceDirection(mover.Returning ? mover.Facing : (npc.FacingDirection + 2) % 4);
            }
            return;
        }
        npc.Position += Vector2.Normalize(left) * Speed;
        // Quien está haciendo algo (tocar, leer...) se desliza sin dejar de hacerlo.
        if (still)
        {
            npc.faceDirection(Math.Abs(left.X) > Math.Abs(left.Y) ? left.X > 0 ? 1 : 3 : left.Y > 0 ? 2 : 0);
            npc.animateInFacingDirection(Game1.currentGameTime);
        }
    }

    private static void GoHome(Mover mover)
    {
        mover.Npc.Position = mover.Home;
        if (mover.Npc.Sprite.CurrentAnimation == null)
            mover.Npc.faceDirection(mover.Facing);
    }

    /// <summary>Al acabar el día, cada uno a su sitio.</summary>
    public void ReturnAll()
    {
        foreach (Mover mover in this.Movers.Where(mover => mover.Npc.IsVillager && mover.Npc.currentLocation == mover.Location))
            GoHome(mover);
        this.Movers.Clear();
    }
}
