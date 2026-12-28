using System;
using System.Collections.Generic;
using System.Linq;
using StardewValley;
using StardewValley.Inventories;
using StardewValley.ItemTypeDefinitions;
using StardewValley.Objects;
using StardewValley.Objects.Trinkets;
using StardewValley.Tools;

namespace StardewArmario;

/// <summary>Guarda y pone conjuntos. Los objetos solo cambian de sitio: nunca se crean ni se borran.</summary>
public static class Wardrobe
{
    /// <summary>Sombrero, camisa, pantalón, botas, dos anillos y baratija.</summary>
    public const int GearSlots = 7;
    public const int BarSlots = 12;
    private const string KeyName = ModEntry.Id + "/Etiqueta";

    /// <summary>Lo que hay dentro del armario. Es del jugador, no del mueble: da igual cuál abra.</summary>
    public static Inventory Storage(Farmer who) => Game1.player.team.GetOrCreateGlobalInventory($"{ModEntry.Id}_{who.UniqueMultiplayerID}");

    /*** Huecos de equipo ***/

    public static bool HasTrinketSlot(Farmer who) => who.stats.Get("trinketSlots") > 0;

    public static Item? GetGear(Farmer who, int slot) => slot switch
    {
        0 => who.hat.Value,
        1 => who.shirtItem.Value,
        2 => who.pantsItem.Value,
        3 => who.boots.Value,
        4 => who.leftRing.Value,
        5 => who.rightRing.Value,
        _ => who.trinketItems.Count > 0 ? who.trinketItems[0] : null,
    };

    private static bool Fits(int slot, Item item) => slot switch
    {
        0 => item is Hat,
        1 => item is Clothing { clothesType.Value: Clothing.ClothesType.SHIRT },
        2 => item is Clothing { clothesType.Value: Clothing.ClothesType.PANTS },
        3 => item is Boots,
        4 or 5 => item is Ring,
        _ => item is Trinket,
    };

    private static void SetGear(Farmer who, int slot, Item? item)
    {
        switch (slot)
        {
            case 0: who.Equip((Hat?)item, who.hat); break;
            case 1: who.Equip((Clothing?)item, who.shirtItem); break;
            case 2: who.Equip((Clothing?)item, who.pantsItem); break;
            case 3: who.Equip((Boots?)item, who.boots); break;
            case 4: who.Equip((Ring?)item, who.leftRing); break;
            case 5: who.Equip((Ring?)item, who.rightRing); break;
            default:
                if (who.trinketItems.Count == 0)
                    who.trinketItems.Add(null);
                who.trinketItems[0] = (Trinket?)item;
                break;
        }
    }

    /*** Reconocer objetos ***/

    private static string? KeyOf(Item item) => item.modData.TryGetValue(KeyName, out string? key) ? key : null;

    private static string? UpgradableTool(Item item) => item is Axe or Pickaxe or Hoe or WateringCan or FishingRod or Pan ? item.GetType().Name : null;

    private static ItemMark? Mark(Item? item, HashSet<string> used)
    {
        if (item == null)
            return null;
        string? key = null;
        if (item.maximumStackSize() == 1)
        {
            key = KeyOf(item);
            // Una copia hereda la etiqueta del original: se le da otra.
            if (key == null || !used.Add(key))
            {
                item.modData[KeyName] = key = Guid.NewGuid().ToString("N");
                used.Add(key);
            }
        }
        return new ItemMark { Key = key, Id = item.QualifiedItemId, Quality = item.Quality, Tool = UpgradableTool(item) };
    }

    /// <summary>Apunta en el conjunto lo que lleva puesto el jugador. No mueve nada.</summary>
    public static void Capture(Farmer who, Outfit outfit)
    {
        HashSet<string> used = new();
        for (int i = 0; i < GearSlots; i++)
            outfit.Gear[i] = Mark(GetGear(who, i), used);
        for (int i = 0; i < BarSlots; i++)
            outfit.Bar[i] = Mark(i < who.Items.Count ? who.Items[i] : null, used);
    }

    private sealed record Place(Item Item, int Gear, int Bag)
    {
        public bool Stored => this.Gear < 0 && this.Bag < 0;
    }

    /// <summary>Busca los objetos del conjunto entre lo puesto, la mochila y el armario. Los huecos de la barra van detrás de los de equipo.</summary>
    private static Place?[] Find(Farmer who, Outfit outfit)
    {
        List<Place> places = new();
        for (int i = 0; i < GearSlots; i++)
            if (GetGear(who, i) is { } worn)
                places.Add(new(worn, i, -1));
        for (int i = 0; i < who.Items.Count; i++)
            if (who.Items[i] is { } carried)
                places.Add(new(carried, -1, i));
        places.AddRange(Storage(who).Where(item => item != null).Select(item => new Place(item, -1, -1)));

        Place?[] found = new Place?[GearSlots + BarSlots];
        HashSet<string> wanted = Marks(outfit).Where(mark => mark.Key != null).Select(mark => mark.Key!).ToHashSet();
        bool Free(Item item) => KeyOf(item) is not { } key || !wanted.Contains(key);

        // Primero el objeto exacto; si ya no está, uno igual; y si no, la misma herramienta mejorada.
        Func<Item, ItemMark, bool>[] rules =
        {
            (item, mark) => mark.Key != null && KeyOf(item) == mark.Key,
            (item, mark) => item.QualifiedItemId == mark.Id && item.Quality == mark.Quality && Free(item),
            (item, mark) => item.QualifiedItemId == mark.Id && Free(item),
            (item, mark) => mark.Tool != null && UpgradableTool(item) == mark.Tool && Free(item),
        };
        foreach (Func<Item, ItemMark, bool> rule in rules)
            for (int i = 0; i < found.Length; i++)
            {
                bool gear = i < GearSlots;
                if (found[i] != null || (!gear && !outfit.WithBar) || (gear ? outfit.Gear[i] : outfit.Bar[i - GearSlots]) is not { } mark)
                    continue;
                found[i] = places
                    .Where(place => (gear ? Fits(i, place.Item) : place.Gear < 0) && rule(place.Item, mark))
                    .OrderByDescending(place => gear ? place.Gear == i : place.Bag == i - GearSlots)
                    .ThenBy(place => place.Stored)
                    .FirstOrDefault();
                if (found[i] != null)
                    places.Remove(found[i]!);
            }
        return found;
    }

    /// <summary>Los objetos del conjunto, para enseñarlos. Falta el que sea null.</summary>
    public static Item?[] Preview(Farmer who, Outfit outfit) => Find(who, new Outfit { Gear = outfit.Gear, Bar = outfit.Bar }).Select(place => place?.Item).ToArray();

    private static IEnumerable<ItemMark> Marks(Outfit outfit) => outfit.Gear.Concat(outfit.WithBar ? outfit.Bar : Array.Empty<ItemMark?>()).Where(mark => mark != null)!;

    /*** Cambiarse ***/

    /// <summary>Pone el conjunto y devuelve los nombres de lo que no ha encontrado.</summary>
    public static List<string> Wear(Farmer who, Outfit outfit, IEnumerable<Outfit> all)
    {
        Inventory storage = Storage(who);
        while (who.Items.Count < who.MaxItems)
            who.Items.Add(null);
        Place?[] found = Find(who, outfit);
        List<string> missing = new();
        List<Item> displaced = new();
        who.CurrentItem?.actionWhenStopBeingHeld(who);

        // Lo que cambia de sitio sale antes de donde esté, para poder cruzar dos anillos o dos herramientas.
        for (int i = 0; i < found.Length; i++)
        {
            if (found[i] is not { } place || (i < GearSlots ? place.Gear == i : place.Bag == i - GearSlots))
                continue;
            if (place.Gear >= 0)
                SetGear(who, place.Gear, null);
            else if (place.Bag >= 0)
                who.Items[place.Bag] = null;
            else
                storage.Remove(place.Item);
        }

        for (int i = 0; i < GearSlots; i++)
        {
            if (i == GearSlots - 1 && !HasTrinketSlot(who) && found[i] == null)
                continue;
            Item? current = GetGear(who, i), next = found[i]?.Item;
            if (next == null && outfit.Gear[i] is { } lost)
            {
                missing.Add(NameOf(lost));
                continue;
            }
            if (current == next)
                continue;
            SetGear(who, i, next);
            if (current != null)
                storage.Add(current);
        }

        if (outfit.WithBar)
        {
            HashSet<string> others = all.Where(other => other != outfit && other.WithBar).SelectMany(other => other.Bar)
                .Where(mark => mark?.Key != null).Select(mark => mark!.Key!).ToHashSet();
            bool OfOtherOutfit(Item item) => KeyOf(item) is { } key && others.Contains(key);

            for (int i = 0; i < BarSlots; i++)
            {
                Item? current = who.Items[i], next = found[GearSlots + i]?.Item;
                if (next == null && outfit.Bar[i] is { } lost)
                {
                    missing.Add(NameOf(lost));
                    continue;
                }
                if (current == next)
                    continue;
                who.Items[i] = next;
                if (current != null)
                    displaced.Add(current);
            }

            // Las herramientas de otros conjuntos van al armario; lo demás se queda en la mochila mientras quepa.
            foreach (Item item in displaced)
            {
                int free = -1;
                for (int i = BarSlots; i < who.MaxItems && free < 0 && !OfOtherOutfit(item); i++)
                    if (who.Items[i] == null)
                        free = i;
                // Con la mochila llena, mejor en un hueco vacío de la barra que dentro del armario.
                for (int i = 0; i < BarSlots && free < 0 && !OfOtherOutfit(item); i++)
                    if (who.Items[i] == null)
                        free = i;
                if (free >= 0)
                    who.Items[free] = item;
                else
                    storage.Add(item);
            }
        }

        storage.RemoveEmptySlots();
        who.CurrentItem?.actionWhenBeingHeld(who);
        return missing;
    }

    /// <summary>Saca un objeto del armario a la mochila.</summary>
    public static bool TakeOut(Farmer who, Item item)
    {
        Inventory storage = Storage(who);
        if (!who.couldInventoryAcceptThisItem(item) || !storage.Remove(item))
            return false;
        storage.RemoveEmptySlots();
        // Una batea puesta de sombrero vuelve a ser batea.
        if (who.addItemToInventory(Utility.PerformSpecialItemGrabReplacement(item)) is { } rest)
            storage.Add(rest);
        return true;
    }

    public static string NameOf(ItemMark mark) => ItemRegistry.GetDataOrErrorItem(mark.Id).DisplayName;
}
