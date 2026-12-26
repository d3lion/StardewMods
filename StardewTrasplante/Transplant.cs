using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.Objects;
using StardewValley.TerrainFeatures;

namespace StardewTrasplante;

/// <summary>Reglas para mover un cultivo. Los métodos Check devuelven el motivo del rechazo, o null si se puede.</summary>
public static class Transplant
{
    public static IndoorPot? PotAt(GameLocation location, Vector2 tile) =>
        location.objects.TryGetValue(tile, out Object? item) ? item as IndoorPot : null;

    /// <summary>La tierra de la casilla: la de la maceta si hay una, o la del suelo.</summary>
    public static HoeDirt? DirtAt(GameLocation location, Vector2 tile) =>
        PotAt(location, tile)?.hoeDirt.Value
        ?? (location.terrainFeatures.TryGetValue(tile, out TerrainFeature? feature) ? feature as HoeDirt : null);

    public static string? CheckSource(GameLocation location, Vector2 tile)
    {
        if (DirtAt(location, tile)?.crop is not { } crop)
            return "Aquí no hay ningún cultivo.";
        if (crop.dead.Value)
            return "Esta planta está muerta.";
        if (crop.forageCrop.Value || string.IsNullOrEmpty(crop.netSeedIndex.Value))
            return "Las plantas silvestres no se pueden trasplantar.";
        return null;
    }

    public static string? CheckTarget(GameLocation location, Vector2 tile, Crop crop)
    {
        IndoorPot? pot = PotAt(location, tile);
        if (DirtAt(location, tile) is not { } dirt)
            return "Necesitas tierra arada o una maceta.";
        if (dirt.crop != null || pot?.bush.Value != null)
            return "Aquí ya hay una planta.";
        if (pot == null ? location.objects.ContainsKey(tile) : pot.heldObject.Value != null)
            return "Hay algo encima de la tierra.";
        // El juego da un motivo si el cultivo no admite el sitio. Sin motivo, solo es que ahí no se siembra: una planta ya crecida sí aguanta.
        bool sowable = location.CanPlantSeedsHere(crop.netSeedIndex.Value, (int)tile.X, (int)tile.Y, pot != null, out string? reason);
        if (!sowable && !string.IsNullOrEmpty(reason))
            return reason;
        if (!sowable && pot == null && crop.raisedSeeds.Value)
            return "Un emparrado cortaría el paso a los vecinos.";
        // Al aire libre, una planta fuera de temporada amanecería muerta.
        if (location.IsOutdoors && !location.SeedsIgnoreSeasonsHere() && !crop.IsInSeason(location))
            return "Fuera de temporada: aquí se moriría.";
        // Los emparrados no se atraviesan: encima de alguien lo dejarían atrapado.
        if (pot == null && crop.raisedSeeds.Value && location.IsTileOccupiedBy(tile, CollisionMask.Farmers | CollisionMask.Characters))
            return "Hay alguien en medio.";
        return null;
    }

    /// <summary>Mueve la misma planta, con sus días de crecimiento. El fertilizante y el riego son de la tierra y no se mueven.</summary>
    public static void Move(GameLocation fromLocation, Vector2 from, GameLocation toLocation, Vector2 to)
    {
        HoeDirt source = DirtAt(fromLocation, from)!;
        HoeDirt target = DirtAt(toLocation, to)!;
        Crop crop = source.crop;
        source.crop = null;
        target.crop = crop;
        source.nearWaterForPaddy.Value = -1;
        target.nearWaterForPaddy.Value = -1;
        crop.currentLocation = toLocation;
        crop.updateDrawMath(to);
    }
}
