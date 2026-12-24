using System;
using System.IO;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Keeps the game's last errors in a small file on the phone, for "Copy error report" in Settings. Listens to Unity's
    /// own log from any thread, so it must never log or throw itself.
    /// </summary>
    public static class ErrorReport
    {
        static readonly object Gate = new object();
        static ErrorLog _log = new ErrorLog();
        static string _path, _build = "";
        static bool _unsaved;
        static DateTime _wroteAt;

        /// <summary>"Build N, made ..., commit ...", or a line for the editor.</summary>
        public static string BuildLine
        {
            get
            {
                var info = Resources.Load<TextAsset>("BuildInfo");
                return info != null ? info.text.Trim() : "Build made in the editor";
            }
        }

        public static void Init()
        {
            if (_path != null) return;
            _path = Path.Combine(Application.persistentDataPath, "errors.json");
            _build = Application.version + " " + BuildLine.Split(',')[0];
            try { if (File.Exists(_path)) _log = JsonUtility.FromJson<ErrorLog>(File.ReadAllText(_path)) ?? new ErrorLog(); }
            catch (Exception) { _log = new ErrorLog(); }
            Application.logMessageReceivedThreaded += Heard;
        }

        public static int Count { get { lock (Gate) return _log.entries?.Count ?? 0; } }

        static void Heard(string message, string stack, LogType type)
        {
            if (type != LogType.Exception && type != LogType.Error && type != LogType.Assert) return;
            lock (Gate)
            {
                try
                {
                    _unsaved = true;
                    if (_log.Add(message, stack, _build, App.I != null ? App.I.ScreenName : "", DateTime.UtcNow)
                        && Since > 1) Write(); // an error whose text changes every frame must not write every frame
                }
                catch (Exception) { /* A full disk or a closed file: the report is a help, never a second fault. */ }
            }
        }

        static double Since => Math.Abs((DateTime.UtcNow - _wroteAt).TotalSeconds);

        /// <summary>Writes what came in too fast for its own write. Called every frame.</summary>
        public static void Tick() { if (_unsaved && Since > 5) Flush(); }

        /// <summary>Writes down how often the known errors came back. Called when the game is put away.</summary>
        public static void Flush()
        {
            lock (Gate)
            {
                try { if (_unsaved && _path != null) Write(); }
                catch (Exception) { }
            }
        }

        static void Write()
        {
            _wroteAt = DateTime.UtcNow; // first, so a full disk isn't tried again every frame
            File.WriteAllText(_path, JsonUtility.ToJson(_log));
            _unsaved = false;
        }

        /// <summary>The whole report as text, with the phone's model and Android version. Nothing about the player.</summary>
        public static string Text()
        {
            string header = $"Rank Surge {Application.version}\n{BuildLine}\n{SystemInfo.deviceModel}, {SystemInfo.operatingSystem}, " +
                $"{SystemInfo.systemMemorySize} MB, {SystemInfo.graphicsDeviceName}, {UnityEngine.Screen.width} x {UnityEngine.Screen.height}";
            lock (Gate) return _log.Report(header);
        }
    }
}
