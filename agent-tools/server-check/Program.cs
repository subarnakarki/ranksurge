// Talks to the real server in "beta" as a new guest that is deleted afterwards. Deploy first with deploy_server.py.
//   dotnet run -c Release --project agent-tools/server-check               an automatic player: guide, first fights, summons, gear, a second phone
//   dotnet run -c Release --project agent-tools/server-check -- trial [n]  the "Server test" of the game's Settings
//   dotnet run -c Release --project agent-tools/server-check -- call <function> [json parameters]
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using System.Threading.Tasks;
using Ranksurge.Core;

sealed class Cloud : IGameServer
{
    static readonly HttpClient Http = new HttpClient { Timeout = TimeSpan.FromSeconds(30) };
    static readonly JsonSerializerOptions Fields = new JsonSerializerOptions { IncludeFields = true, IgnoreReadOnlyProperties = true };
    const string Auth = "https://player-auth.services.api.unity.com/v1";

    readonly string _project;
    string _token, _id;
    public readonly List<(string what, int ms, int bytes)> Took = new List<(string, int, int)>();

    public Cloud()
    {
        string root = AppContext.BaseDirectory;
        while (!Directory.Exists(Path.Combine(root, "unity", "ProjectSettings"))) root = Path.GetDirectoryName(root);
        _project = Regex.Match(File.ReadAllText(Path.Combine(root, "unity/ProjectSettings/ProjectSettings.asset")), @"cloudProjectId: (\S+)").Groups[1].Value;
    }

    async Task<string> Send(HttpMethod method, string url, string body)
    {
        using var ask = new HttpRequestMessage(method, url);
        if (body != null) ask.Content = new StringContent(body, Encoding.UTF8, "application/json");
        ask.Headers.Add("ProjectId", _project);
        ask.Headers.Add("UnityEnvironment", "beta");
        if (_token != null) ask.Headers.Authorization = new AuthenticationHeaderValue("Bearer", _token);
        using var got = await Http.SendAsync(ask);
        var text = await got.Content.ReadAsStringAsync();
        if (!got.IsSuccessStatusCode) throw new HttpRequestException($"{method} {new Uri(url).AbsolutePath}: {(int)got.StatusCode}\n{text}");
        return text;
    }

    public async Task SignIn()
    {
        var guest = JsonDocument.Parse(await Send(HttpMethod.Post, Auth + "/authentication/anonymous", "{}")).RootElement;
        _token = guest.GetProperty("idToken").GetString(); _id = guest.GetProperty("userId").GetString();
    }

    public Task Leave() => Send(HttpMethod.Delete, $"{Auth}/users/{_id}", null);

    public async Task<string> Call(string function, string parameters)
    {
        var clock = Stopwatch.StartNew();
        var text = await Send(HttpMethod.Post, $"https://cloud-code.services.api.unity.com/v1/projects/{_project}/modules/RanksurgeServer/{function}", "{\"params\":" + parameters + "}");
        Took.Add((function, (int)clock.ElapsedMilliseconds, text.Length));
        return JsonDocument.Parse(text).RootElement.GetProperty("output").GetString();
    }

    async Task<GameReply> Game(string function, GameRequest q) =>
        JsonSerializer.Deserialize<GameReply>(await Call(function, JsonSerializer.Serialize(new { request = JsonSerializer.Serialize(q, Fields) })), Fields);

    public Task<GameReply> Open(GameRequest q) => Game("Open", q);
    public Task<GameReply> Play(GameRequest q) => Game("Play", q);
    public Account Read(string account) => JsonSerializer.Deserialize<Account>(account, Fields);
    public string Write(Account account) => JsonSerializer.Serialize(account, Fields);
    public Task Lost(int tries, Exception why)
    {
        Console.WriteLine($"no answer ({tries}): {why.Message}");
        return tries < 4 ? Task.Delay(500 * tries) : throw new Exception("Gave up", why);
    }
}

static class Program
{
    static async Task<int> Main(string[] args)
    {
        var cloud = new Cloud();
        await cloud.SignIn();
        try
        {
            if (args.Length > 0 && args[0] == "call") { Console.WriteLine(await cloud.Call(args[1], args.Length > 2 ? args[2] : "{}")); Console.WriteLine($"{cloud.Took[0].ms} ms"); return 0; }
            var clock = Stopwatch.StartNew();
            if (args.Length > 0 && args[0] == "trial")
            {
                var result = await ServerTrial.Run((function, with) => cloud.Call(function, ServerTrial.Body(with).Substring("{\"params\":".Length).TrimEnd('}') + "}"),
                    args.Length > 1 ? int.Parse(args[1]) : 1, () => clock.Elapsed.TotalMilliseconds, () => Task.CompletedTask);
                Console.WriteLine(result);
                return result.Contains($"{ServerTrial.Fights} of {ServerTrial.Fights}") && result.Contains("once: yes") ? 0 : 1;
            }
            return await Play(cloud, clock) ? 0 : 1;
        }
        finally
        {
            await cloud.Call("Delete", "{}");
            await cloud.Leave();
        }
    }

    static async Task<FightResult> Fight(OnlineGame p, string name, params string[] words)
    {
        var b = new Battle((BattleSetup)await p.Do(name, words), p.Account.fight.Options);
        string who;
        while (b.Outcome == null && (who = b.NextActor()) != null) b.Act(b.AutoAction(who));
        return (FightResult)await p.Do("fight-end", FightProof.Moves(b));
    }

    static async Task<bool> Play(Cloud cloud, Stopwatch clock)
    {
        Console.WriteLine("Wake: " + await cloud.Call("Wake", "{}") + $" ({cloud.Took[0].ms} ms in all)");
        OnlineGame Phone() => new OnlineGame(cloud, () => -300, () => clock.Elapsed.TotalSeconds);
        // Two phones make the same new account in the same moment: one record must win, for both.
        OnlineGame p = Phone(), twin = Phone();
        await Task.WhenAll(p.Open(), twin.Open());
        await twin.Do("guide-prologue-start");
        await p.Do("guide-prologue-start"); await p.Do("guide-prologue-end");
        await Fight(p, "fight-prologue");
        await p.Do("guide-summon"); await p.Do("guide-summon-end"); await p.Do("guide-team");
        while ((await Fight(p, "fight-breach", "0", "0", "0")).winner != Side.Ally) { }
        await p.Do("guide-boost"); await p.Do("login"); await p.Do("guide-end");
        for (int i = 0; i < 12; i++)
        {
            p.Choose("dress-team");
            await Fight(p, "fight-breach", "0", Math.Min(p.Save.cleared, 3).ToString(), "0");
        }
        if (p.Save.crystals >= Recruit.CostTen) await p.Do("recruit", "10");
        await p.Do("collect-all");
        var tablet = Phone();
        await tablet.Open();
        await tablet.Do("energy", "0");
        await p.Do("energy", "0"); // out of date now, and must notice
        await p.Do("stat", "str", "1");
        bool same = p.Differences == 0 && tablet.Differences == 0;
        await tablet.Open();
        p.Account.Settle(tablet.Account.now, tablet.Account.day); // the account knows the time, and the tablet asked later
        same &= tablet.Account.Mark() == p.Account.Mark();

        Console.WriteLine($"Reached breach {p.Save.cleared + 1}, {p.Save.hunters.Count} hunters, {p.Save.inventory.Count} pieces, {p.Save.crystals} crystals");
        Console.WriteLine($"Phone and server the same: {(same ? "yes" : $"NO ({p.Differences} and {tablet.Differences} differences)")}");
        foreach (var g in cloud.Took.GroupBy(t => t.what))
        {
            var ms = g.Select(t => t.ms).OrderBy(x => x).ToList();
            Console.WriteLine($"{g.Key}: {ms.Count} calls, usually {ms[ms.Count / 2]} ms, slowest {ms[ms.Count - 1]} ms, up to {g.Max(t => t.bytes) / 1000.0:0.0} kB");
        }
        return same;
    }
}
