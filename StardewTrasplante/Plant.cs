using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Xml;
using System.Xml.Serialization;
using HarmonyLib;
using Microsoft.Xna.Framework;
using Microsoft.Xna.Framework.Graphics;
using StardewModdingAPI;
using StardewValley;
using StardewValley.Menus;
using SObject = StardewValley.Object;

namespace StardewTrasplante;

/// <summary>La planta arrancada, como objeto del inventario. Guarda el cultivo entero en sus datos, igual que lo guarda el juego en la partida.</summary>
public static class Plant
{
    public const string ItemId = ModEntry.Id + "_Planta";
    private const string DataKey = ModEntry.Id + "/Cultivo";

    private static readonly XmlSerializer Serializer = new(typeof(Crop));
    /// <summary>Copias solo para dibujar y consultar; nunca se plantan.</summary>
    private static readonly Dictionary<string, Crop?> Cache = new();
    private static readonly Dictionary<(string, Rectangle), Rectangle> Trimmed = new();
    private static IMonitor Monitor = null!;

    /*** Datos ***/

    public static bool IsPlant(Item? item) => item?.QualifiedItemId == "(O)" + ItemId && item.modData.ContainsKey(DataKey);

    /// <summary>Crea el objeto sin tocar el cultivo original.</summary>
    public static SObject FromCrop(Crop crop)
    {
        string data = Write(crop);
        var item = (SObject)ItemRegistry.Create("(O)" + ItemId);
        item.modData[DataKey] = data;
        // El juego solo apila objetos con el mismo orderData: así se juntan las plantas idénticas y no se mezclan las demás.
        item.orderData.Value = data;
        item.displayNameFormat = NameOf(crop);
        return item;
    }

    /// <summary>Un cultivo nuevo con los datos guardados, listo para plantar; null si no se pueden leer.</summary>
    public static Crop? ToCrop(Item item) => item.modData.TryGetValue(DataKey, out string data) ? Read(data) : null;

    /// <summary>El cultivo guardado, solo para consultar o dibujar.</summary>
    public static Crop? Peek(Item item)
    {
        if (!item.modData.TryGetValue(DataKey, out string data))
            return null;
        if (!Cache.TryGetValue(data, out Crop? crop))
        {
            crop = Read(data);
            // En (0, 0) el juego no calcula el dibujo.
            crop?.updateDrawMath(Vector2.One);
            Cache[data] = crop;
        }
        return crop;
    }

    public static void ClearCache() => Cache.Clear();

    private static string Write(Crop crop)
    {
        // El sentido del dibujo es al azar en cada planta: se ignora para que las iguales se apilen.
        bool flip = crop.flip.Value;
        crop.flip.Value = false;
        try
        {
            using var text = new StringWriter();
            using (var xml = XmlWriter.Create(text, new XmlWriterSettings { OmitXmlDeclaration = true }))
                Serializer.Serialize(xml, crop);
            return text.ToString();
        }
        finally
        {
            crop.flip.Value = flip;
        }
    }

    private static Crop? Read(string data)
    {
        try
        {
            using var text = new StringReader(data);
            return (Crop?)Serializer.Deserialize(text);
        }
        catch (Exception ex)
        {
            Monitor.LogOnce($"No se ha podido leer una planta guardada: {ex.Message}", LogLevel.Error);
            return null;
        }
    }

    private static string NameOf(Crop crop)
    {
        string name = ItemRegistry.GetDataOrErrorItem(crop.indexOfHarvest.Value).DisplayName.ToLower();
        int days = DaysLeft(crop);
        return $"Planta de {name} ({(days == 0 ? "lista" : days == 1 ? "falta 1 día" : $"faltan {days} días")})";
    }

    public static int DaysLeft(Crop crop)
    {
        int phase = crop.currentPhase.Value, last = crop.phaseDays.Count - 1;
        if (phase >= last)
            return crop.fullyGrown.Value ? Math.Max(0, crop.dayOfCurrentPhase.Value) : 0;
        return Math.Max(1, crop.phaseDays.Skip(phase).Take(last - phase).Sum() - crop.dayOfCurrentPhase.Value);
    }

    /*** Dibujo: la planta tal como está, en vez de un icono fijo ***/

    public static void Patch(string id, IMonitor monitor)
    {
        Monitor = monitor;
        try
        {
            var harmony = new Harmony(id);
            harmony.Patch(AccessTools.Method(typeof(SObject), nameof(SObject.drawInMenu), new[] { typeof(SpriteBatch), typeof(Vector2), typeof(float), typeof(float), typeof(float), typeof(StackDrawType), typeof(Color), typeof(bool) }),
                prefix: new HarmonyMethod(typeof(Plant), nameof(BeforeDrawInMenu)));
            harmony.Patch(AccessTools.Method(typeof(SObject), nameof(SObject.drawWhenHeld)), prefix: new HarmonyMethod(typeof(Plant), nameof(BeforeDrawWhenHeld)));
        }
        catch (Exception ex)
        {
            monitor.Log($"Las plantas se verán con un icono fijo: {ex.Message}", LogLevel.Warn);
        }
    }

    private static bool BeforeDrawInMenu(SObject __instance, SpriteBatch spriteBatch, Vector2 location, float scaleSize, float transparency, float layerDepth, StackDrawType drawStackNumber, Color color)
    {
        if (!IsPlant(__instance) || Peek(__instance) is not { } crop || crop.sourceRect.IsEmpty)
            return true;
        Rectangle area = AreaOf(crop);
        float scale = Math.Clamp((float)Math.Floor(Math.Min(60f / area.Width, 60f / area.Height)), 1f, 4f) * scaleSize;
        Draw(spriteBatch, crop, area, location + new Vector2(32f), new Vector2(area.Width / 2f, area.Height / 2f), scale, color * transparency, layerDepth);
        __instance.DrawMenuIcons(spriteBatch, location, scaleSize, transparency, layerDepth + 2E-05f, drawStackNumber, color);
        return false;
    }

    private static bool BeforeDrawWhenHeld(SObject __instance, SpriteBatch spriteBatch, Vector2 objectPosition, Farmer f)
    {
        if (!IsPlant(__instance) || Peek(__instance) is not { } crop || crop.sourceRect.IsEmpty)
            return true;
        Rectangle area = AreaOf(crop);
        Draw(spriteBatch, crop, area, objectPosition + new Vector2(32f, 64f), new Vector2(area.Width / 2f, area.Height), 4f, Color.White, Math.Max(0f, (f.StandingPixel.Y + 3) / 10000f));
        return false;
    }

    private static void Draw(SpriteBatch b, Crop crop, Rectangle area, Vector2 position, Vector2 origin, float scale, Color color, float layer)
    {
        Texture2D texture = crop.DrawnCropTexture;
        b.Draw(texture, position, area, color, 0f, origin, scale, SpriteEffects.None, layer);
        // Los pétalos de las flores van en otra capa, con su color.
        if (HasPetals(crop))
        {
            Rectangle petals = crop.coloredSourceRect;
            petals = new Rectangle(petals.X + area.X - crop.sourceRect.X, petals.Y + area.Y - crop.sourceRect.Y, area.Width, area.Height);
            Color tint = crop.tintColor.Value;
            b.Draw(texture, position, petals, new Color(tint.ToVector4() * color.ToVector4()), 0f, origin, scale, SpriteEffects.None, layer + 1E-05f);
        }
    }

    private static bool HasPetals(Crop crop) =>
        crop.programColored.Value && crop.currentPhase.Value == crop.phaseDays.Count - 1 && !crop.coloredSourceRect.IsEmpty;

    /// <summary>La parte del dibujo con píxeles, contando los pétalos.</summary>
    private static Rectangle AreaOf(Crop crop)
    {
        Rectangle area = Trim(crop.DrawnCropTexture, crop.sourceRect);
        if (!HasPetals(crop))
            return area;
        Rectangle petals = Trim(crop.DrawnCropTexture, crop.coloredSourceRect);
        petals.Offset(crop.sourceRect.X - crop.coloredSourceRect.X, crop.sourceRect.Y - crop.coloredSourceRect.Y);
        return Rectangle.Union(area, petals);
    }

    /// <summary>Quita los márgenes vacíos del dibujo, para que un brote se vea grande y una planta alta quepa entera.</summary>
    private static Rectangle Trim(Texture2D texture, Rectangle source)
    {
        var key = (texture.Name ?? "", source);
        if (Trimmed.TryGetValue(key, out Rectangle area))
            return area;
        area = source;
        if (!source.IsEmpty && texture.Bounds.Contains(source))
        {
            var pixels = new Color[source.Width * source.Height];
            texture.GetData(0, source, pixels, 0, pixels.Length);
            int[] used = Enumerable.Range(0, pixels.Length).Where(i => pixels[i].A > 0).ToArray();
            if (used.Length > 0)
            {
                int left = used.Min(i => i % source.Width), right = used.Max(i => i % source.Width);
                int top = used[0] / source.Width, bottom = used[^1] / source.Width;
                area = new Rectangle(source.X + left, source.Y + top, right - left + 1, bottom - top + 1);
            }
        }
        return Trimmed[key] = area;
    }
}