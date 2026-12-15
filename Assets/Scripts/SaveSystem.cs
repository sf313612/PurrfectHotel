using System;
using System.IO;
using PurrfectHotel.Core;
using UnityEngine;

// Reads and writes the save file. Missing or bad data is treated as "no save".
public static class SaveSystem
{
    public static string Path
    {
        get { return System.IO.Path.Combine(Application.persistentDataPath, "purrfect-save.json"); }
    }

    public static bool TryLoad(out SaveData data)
    {
        data = null;
        var path = Path;
        if (!File.Exists(path))
        {
            Debug.LogWarning("SaveSystem: no save file, starting a new game.");
            return false;
        }

        string json;
        try { json = File.ReadAllText(path); }
        catch (Exception e)
        {
            Debug.LogWarning("SaveSystem: could not read save file: " + e.Message);
            return false;
        }

        if (!SaveSerializer.TryParse(json, out data))
        {
            Debug.LogWarning("SaveSystem: save file is corrupt or invalid, starting a new game.");
            data = null;
            return false;
        }
        return true;
    }

    public static bool Save(SaveData data)
    {
        if (!SaveValidator.IsValid(data))
        {
            Debug.LogError("SaveSystem: refusing to save invalid data.");
            return false;
        }

        var path = Path;
        var tmp = path + ".tmp";
        try
        {
            File.WriteAllText(tmp, SaveSerializer.ToJson(data));
            if (File.Exists(path)) File.Replace(tmp, path, null);
            else File.Move(tmp, path);
            return true;
        }
        catch (IOException e)
        {
            Debug.LogError("SaveSystem: save failed, keeping the old file: " + e.Message);
            try { if (File.Exists(tmp)) File.Delete(tmp); } catch (IOException) { }
            return false;
        }
    }

    // Updates only the volume, keeping the rest of the progress (or a new game if there is none).
    public static void SaveVolume(float volume)
    {
        volume = Mathf.Clamp01(volume);
        SaveData data;
        if (!TryLoad(out data)) data = ProgressRules.NewGame(volume);
        data.masterVolume = volume;
        Save(data);
    }
}
