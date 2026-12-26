using Microsoft.Xna.Framework;
using StardewValley;
using StardewValley.TerrainFeatures;

namespace StardewTrasplante;

/// <summary>Reglas para mover un cultivo. Los métodos Check devuelven el motivo del rechazo, o null si se puede.</summary>
public static class Transplant
{
    public static HoeDirt? DirtAt(GameLocation location, Vector2 tile) =>
        location.terrainFeatures.TryGetValue(tile, out TerrainFeature? feature) ? feature as HoeDirt : null;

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
        if (DirtAt(location, tile) is not { } dirt)
            return "Necesitas tierra arada.";
        if (dirt.crop != null)
            return "Aquí ya hay una planta.";
        if (location.objects.ContainsKey(tile))
            return "Hay algo encima de la tierra.";
        if (!location.CanPlantSeedsHere(crop.netSeedIndex.Value, (int)tile.X, (int)tile.Y, false, out string? reason))
            return string.IsNullOrEmpty(reason) ? "Este cultivo no puede plantarse aquí." : reason;
        // Los emparrados no se atraviesan: encima de alguien lo dejarían atrapado.
        if (crop.raisedSeeds.Value && location.IsTileOccupiedBy(tile, CollisionMask.Farmers | CollisionMask.Characters))
            return "Hay alguien en medio.";
        return null;
    }

    /// <summary>Mueve la misma planta, con sus días de crecimiento. El fertilizante y el riego son de la tierra y no se mueven.</summary>
    public static void Move(GameLocation location, Vector2 from, Vector2 to)
    {
        HoeDirt source = DirtAt(location, from)!;
        HoeDirt target = DirtAt(location, to)!;
        Crop crop = source.crop;
        source.crop = null;
        target.crop = crop;
        source.nearWaterForPaddy.Value = -1;
        target.nearWaterForPaddy.Value = -1;
        crop.updateDrawMath(to);
    }
}
