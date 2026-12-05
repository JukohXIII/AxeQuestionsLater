using System;
using System.Collections.Generic;
using System.Globalization;
using System.IO;
using System.Text;
using UnityEngine;
using UnityEngine.SceneManagement;

public static class PlaytestLog
{
    private const string FolderName = "Logs";
    private static StreamWriter writer;
    private static float startTime;
    private static readonly SortedDictionary<string, int> counts = new();

    private static string FolderPath => Path.Combine(Application.persistentDataPath, FolderName);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Init()
    {
        writer = null;
        counts.Clear();
        Health.OnAnyDamaged -= OnAnyDamaged;
        Health.OnAnyDamaged += OnAnyDamaged;
        SceneManager.sceneLoaded -= OnSceneLoaded;
        SceneManager.sceneLoaded += OnSceneLoaded;
        Application.quitting -= EndRun;
        Application.quitting += EndRun;
    }

    public static void StartRun(string kind)
    {
        EndRun();
        try
        {
            Directory.CreateDirectory(FolderPath);
            string path = Path.Combine(FolderPath, $"run_{DateTime.Now:yyyyMMdd_HHmmss}_{kind}.jsonl");
            writer = new StreamWriter(path) { AutoFlush = true };   // flushed per line: a crash loses nothing
            Debug.Log($"[PlaytestLog] {path}");
        }
        catch(Exception e)
        {
            Debug.LogWarning($"[PlaytestLog] cannot open the log: {e.Message}");
            writer = null;
            return;
        }

        startTime = Time.realtimeSinceStartup;
        counts.Clear();
        Write("run_start", kind, 0f);
        Write("version", Application.version, 0f);
        Write("scene", SceneManager.GetActiveScene().name, 0f);
    }

    public static void EndRun()
    {
        if (writer == null) return;
        try
        {
            var sb = new StringBuilder();
            sb.Append("{\"t\":").Append(Elapsed()).Append(",\"type\":\"summary\",\"counts\":{");
            bool first = true;
            foreach (var pair in counts)
            {
                if(!first) sb.Append(",");
                sb.Append('"').Append(Escape(pair.Key)).Append("\":").Append(pair.Value);
                first = false;
            }
            sb.Append("}}");
            writer.WriteLine(sb.ToString());
            writer.Dispose();
        }
        catch (Exception e) { Debug.LogWarning($"[PlaytestLog] {e.Message}");}
        writer = null;
    }

    // ---------- What gets recorded ----------
    public static void Input(string action) => Counted("input", action);        // a press, even if nothing happened
    public static void Action(string action) => Counted("action", action);      // something actually performed
    public static void Attack(string attackName) => Counted("attack", attackName);
    public static void Whiff(string attackName) => Counted("whiff", attackName);
    public static void Hit(string attackName, float damage) => Counted("hit", attackName, damage);

    // Story events: not counted (stage_cleared, node, card_picked, death, ...)
    public static void Mark(string type, string name = "", float value = 0f) => Write(type, name, value);

    private static void Counted(string type, string name, float value = 0f)
    {
        if (writer == null) return;
        string key = type + ":" + name;
        counts[key] = counts.TryGetValue(key, out int n) ? n + 1 : 1;
        Write(type, name, value);
    }

    private static void OnAnyDamaged(Health health, float amount)
    {
        if (writer == null) return;
        Write(health.CompareTag("Player") ? "player_damaged" : "enemy_damaged", health.name, amount);
    }

    private static void OnSceneLoaded(Scene scene, LoadSceneMode mode) => Write("scene", scene.name, 0f);

    // ---------- Writing ----------
    private static string Elapsed() => (Time.realtimeSinceStartup - startTime).ToString("0.00", CultureInfo.InvariantCulture);

    private static string Escape(string s) => s.Replace("\\", "\\\\").Replace("\"", "\\\"");

    private static void Write(string type, string name, float value)
    {
        if (writer == null) return;
        try
        {
            writer.WriteLine($"{{\"t\":{Elapsed()},\"scene\":\"{Escape(SceneManager.GetActiveScene().name)}\"," +
                             $"\"type\":\"{type}\",\"name\":\"{Escape(name)}\",\"value\":{value.ToString("0.##", CultureInfo.InvariantCulture)}}}");
        }
        catch (Exception e)
        {
            Debug.LogWarning($"[PlaytestLog] write failed, logging stopped: {e.Message}");
            writer = null;
        }
    }
}