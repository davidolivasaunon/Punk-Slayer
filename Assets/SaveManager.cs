using System.IO;
using UnityEngine;

public static class SaveManager
{
    private const string NOMBRE_ARCHIVO = "savegame.json";

    private static string RutaGuardado
    {
        get
        {
            return Path.Combine(Application.persistentDataPath, NOMBRE_ARCHIVO);
        }
    }

    public static void Guardar(SaveData data)
    {
        try
        {
            string json = JsonUtility.ToJson(data, true);

            string rutaTemporal = RutaGuardado + ".tmp";

            File.WriteAllText(rutaTemporal, json);

            if (File.Exists(RutaGuardado))
            {
                File.Delete(RutaGuardado);
            }

            File.Move(rutaTemporal, RutaGuardado);

            Debug.Log("Partida guardada en: " + RutaGuardado);
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error guardando partida: " + e.Message);
        }
    }

    public static SaveData Cargar()
    {
        try
        {
            if (!File.Exists(RutaGuardado))
            {
                Debug.Log("No existe partida guardada todavía.");
                return null;
            }

            string json = File.ReadAllText(RutaGuardado);
            SaveData data = JsonUtility.FromJson<SaveData>(json);

            Debug.Log("Partida cargada desde: " + RutaGuardado);
            return data;
        }
        catch (System.Exception e)
        {
            Debug.LogError("Error cargando partida: " + e.Message);
            return null;
        }
    }

    public static bool ExisteGuardado()
    {
        return File.Exists(RutaGuardado);
    }

    public static void BorrarGuardado()
    {
        if (File.Exists(RutaGuardado))
        {
            File.Delete(RutaGuardado);
            Debug.Log("Partida guardada borrada.");
        }
        else
        {
            Debug.Log("No había partida guardada para borrar.");
        }
    }

    public static string ObtenerRutaGuardado()
    {
        return RutaGuardado;
    }
}