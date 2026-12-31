using System;
using System.Diagnostics;
using System.Text;
using System.Threading.Tasks;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.Networking;

namespace Ranksurge.Game
{
    /// <summary>Calls our own code on Unity's servers (unity/server). For now only the server test in Settings uses it.</summary>
    public static class CloudServer
    {
        const string Module = "RanksurgeServer";
        const int TimeoutSeconds = 20;

        /// <summary>The signed-in player's token. Set by the cloud service's own assembly when it is built in (see Scripts/CloudUgs).</summary>
        public static Func<string> Token;

        /// <summary>The store build has no test in it: only "beta" has the trial on its server.</summary>
        public static bool Available => Token != null && CloudHost.Environment == "beta";
        static bool _testing;

        [Serializable] sealed class Reply { public string output; }

        static async Task<string> Call(string function, params (string name, object value)[] with)
        {
            string url = $"https://cloud-code.services.api.unity.com/v1/projects/{Application.cloudProjectId}/modules/{Module}/{function}";
            using (var ask = new UnityWebRequest(url, UnityWebRequest.kHttpVerbPOST))
            {
                ask.uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(ServerTrial.Body(with)));
                ask.downloadHandler = new DownloadHandlerBuffer();
                ask.SetRequestHeader("Content-Type", "application/json");
                ask.SetRequestHeader("Authorization", "Bearer " + Token());
                ask.timeout = TimeoutSeconds;
                var done = new TaskCompletionSource<bool>();
                ask.SendWebRequest().completed += _ => done.TrySetResult(true);
                await done.Task;
                if (ask.result != UnityWebRequest.Result.Success)
                    throw new Exception($"{function}: {ask.responseCode} {ask.error}\n{ask.downloadHandler.text}");
                return JsonUtility.FromJson<Reply>(ask.downloadHandler.text)?.output ?? "";
            }
        }

        /// <summary>Runs the trial and shows its result, with a button to copy it.</summary>
        public static async void Test()
        {
            if (_testing) { Chrome.Toast("Still testing"); return; }
            _testing = true;
            Chrome.Toast("Testing. Keep the game open, it can take a minute.");
            string result;
            try
            {
                await CloudSync.Backend.SignIn();
                var clock = Stopwatch.StartNew();
                result = await ServerTrial.Run(Call, UnityEngine.Random.Range(1, 1000000), () => clock.Elapsed.TotalMilliseconds, async () => await Task.Yield());
            }
            catch (Exception e) { result = "The test stopped: " + e.Message; }
            _testing = false;
            result += $"\n{SystemInfo.deviceModel}, {SystemInfo.processorType}, {Application.internetReachability}";
            string text = result;
            if (App.I == null) return;
            Chrome.Dialog("Server test", text, "Copy", () => { GUIUtility.systemCopyBuffer = text; Chrome.Toast("Result copied. Paste it in a message to us."); }, "Close");
        }
    }
}
