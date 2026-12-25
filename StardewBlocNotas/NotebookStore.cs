using System;
using System.Collections.Generic;
using System.Linq;
using System.Text.Json;
using StardewModdingAPI;
using StardewValley;

namespace StardewBlocNotas;

/// <summary>
/// Guarda las notas en los datos del personaje: se sincronizan con los demás jugadores y quedan en la partida
/// del anfitrión, así que siguen al jugador desde cualquier PC. La partida solo se graba al dormir, por eso hay
/// además una copia local inmediata; al cargar gana la más reciente.
/// </summary>
internal sealed class NotebookStore
{
    private const string ModDataKey = "BlocNotas.StardewBlocNotas/Notas";
    private readonly IModHelper Helper;
    private readonly IMonitor Monitor;

    public NotebookStore(IModHelper helper, IMonitor monitor)
    {
        this.Helper = helper;
        this.Monitor = monitor;
    }

    // Misma clave que en la versión 1.0, para recuperar sus notas.
    private static string LocalKey(Farmer farmer) => $"notas-{Game1.uniqueIDForThisGame}-{farmer.UniqueMultiplayerID}";

    public NotebookData Load(Farmer farmer)
    {
        NotebookData? shared = this.ReadShared(farmer);
        NotebookData? local = this.ReadLocal(farmer);
        NotebookData result;
        if (shared == null || local == null)
            result = shared ?? local ?? new NotebookData();
        else if (local.Updated == 0 && local.HasText())
        {
            // Notas de la 1.0 que solo estaban en este PC: se añaden a las de la partida en vez de elegir unas.
            result = shared;
            result.Pages.AddRange(local.Pages.Where(page => page.Trim().Length > 0 && !shared.Pages.Contains(page)));
        }
        else
            result = local.Updated > shared.Updated ? local : shared;

        result.Normalize();
        if (result.HasText() && (shared == null || result != shared || local?.Updated == 0))
        {
            result.Updated = Math.Max(result.Updated, 1);
            this.Save(farmer, result);
        }
        return result;
    }

    public void Save(Farmer farmer, NotebookData data)
    {
        farmer.modData[ModDataKey] = JsonSerializer.Serialize(data);
        this.WriteLocal(farmer, data);
    }

    public NotebookData? ReadShared(Farmer farmer)
    {
        if (!farmer.modData.TryGetValue(ModDataKey, out string? json))
            return null;
        try
        {
            NotebookData? data = JsonSerializer.Deserialize<NotebookData>(json);
            data?.Normalize();
            return data;
        }
        catch (JsonException ex)
        {
            this.Monitor.Log($"Las notas de {farmer.Name} no se pueden leer: {ex.Message}", LogLevel.Warn);
            return null;
        }
    }

    /// <summary>Los demás jugadores de la partida, conectados o no, que comparten su bloc.</summary>
    public List<(long Id, string Name, NotebookData Data)> Others() => Game1.getAllFarmers()
        .Where(f => f.UniqueMultiplayerID != Game1.player.UniqueMultiplayerID && !string.IsNullOrWhiteSpace(f.Name))
        .Select(f => (f.UniqueMultiplayerID, f.Name, this.ReadShared(f)))
        .Where(o => o.Item3 is { Shared: true })
        .Select(o => (o.UniqueMultiplayerID, o.Name, o.Item3!))
        .ToList();

    /// <summary>El anfitrión copia las notas de todos: si se sale sin dormir, la partida no las habría grabado.</summary>
    public void BackupAll()
    {
        if (!Context.IsMainPlayer)
            return;
        foreach (Farmer farmer in Game1.getAllFarmers())
            if (this.ReadShared(farmer) is { } data && data.Updated > (this.ReadLocal(farmer)?.Updated ?? -1))
                this.WriteLocal(farmer, data);
    }

    /// <summary>Al cargar, el anfitrión devuelve a los personajes desconectados lo que no llegó a grabarse.</summary>
    public void RestoreOffline()
    {
        if (!Context.IsMainPlayer)
            return;
        foreach (Farmer farmer in Game1.getOfflineFarmhands())
            if (this.ReadLocal(farmer) is { Updated: > 0 } local && local.Updated > (this.ReadShared(farmer)?.Updated ?? -1))
                farmer.modData[ModDataKey] = JsonSerializer.Serialize(local);
    }

    private NotebookData? ReadLocal(Farmer farmer)
    {
        try
        {
            NotebookData? data = this.Helper.Data.ReadGlobalData<NotebookData>(LocalKey(farmer));
            data?.Normalize();
            return data;
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"No se ha podido leer la copia local de las notas: {ex.Message}", LogLevel.Warn);
            return null;
        }
    }

    private void WriteLocal(Farmer farmer, NotebookData data)
    {
        try
        {
            this.Helper.Data.WriteGlobalData(LocalKey(farmer), data);
        }
        catch (Exception ex)
        {
            this.Monitor.Log($"No se ha podido guardar la copia local de las notas: {ex.Message}", LogLevel.Error);
        }
    }
}
