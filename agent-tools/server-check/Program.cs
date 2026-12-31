// Runs the server trial from this computer, as a new guest in "beta" that is deleted afterwards. Deploy first with deploy_server.py.
//   dotnet run -c Release --project agent-tools/server-check [test number]
using System;
using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Ranksurge.Core;

static class Program
{
    static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
    const string Auth = "https://player-auth.services.api.unity.com/v1";

    static async Task<JsonElement> Send(HttpMethod method, string url, string body, string project, string token)
    {
        using var ask = new HttpRequestMessage(method, url);
        if (body != null) ask.Content = new StringContent(body, Encoding.UTF8, "application/json");
        ask.Headers.Add("ProjectId", project);
        ask.Headers.Add("UnityEnvironment", "beta");
        if (token != null) ask.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        using var got = await Http.SendAsync(ask);
        var text = await got.Content.ReadAsStringAsync();
        if (!got.IsSuccessStatusCode) throw new Exception($"{method} {new Uri(url).AbsolutePath}: {(int)got.StatusCode}\n{text}");
        return text == "" ? default : JsonDocument.Parse(text).RootElement.Clone();
    }

    static async Task<int> Main(string[] args)
    {
        string root = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(root, "unity", "ProjectSettings"))) root = Path.GetDirectoryName(root);
        string project = Regex.Match(File.ReadAllText(Path.Combine(root, "unity/ProjectSettings/ProjectSettings.asset")), @"cloudProjectId: (\S+)").Groups[1].Value;

        var guest = await Send(HttpMethod.Post, Auth + "/authentication/anonymous", "{}", project, null);
        string token = guest.GetProperty("idToken").GetString(), id = guest.GetProperty("userId").GetString();
        try
        {
            var clock = Stopwatch.StartNew();
            var result = await ServerTrial.Run(async (function, with) =>
                (await Send(HttpMethod.Post, $"https://cloud-code.services.api.unity.com/v1/projects/{project}/modules/RanksurgeServer/{function}", ServerTrial.Body(with), project, token))
                    .GetProperty("output").GetString(),
                args.Length > 0 ? int.Parse(args[0]) : 1, () => clock.Elapsed.TotalMilliseconds, () => Task.CompletedTask);
            Console.WriteLine(result);
            return result.Contains($"{ServerTrial.Fights} of {ServerTrial.Fights}") && result.Contains("once: yes") ? 0 : 1;
        }
        finally { await Send(HttpMethod.Delete, $"{Auth}/users/{id}", null, project, token); }
    }
}
