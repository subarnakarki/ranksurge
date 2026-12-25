// Writes the game's made-in-code sounds and music as .wav files to listen to, and prints how loud each one is,
// full range and on a small phone speaker (everything under 350 Hz taken out).
//   dotnet run -c Release --project agent-tools/sound-check -- <output folder> [part of a name]
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using Ranksurge.Core;

static class Program
{
    static void Main(string[] args)
    {
        if (args.Length == 0) { Console.WriteLine("usage: sound-check <output folder> [part of a name]"); return; }
        string folder = args[0], only = args.Length > 1 ? args[1] : "";
        Directory.CreateDirectory(folder);
        var music = new Dictionary<string, Func<float[]>>
        {
            ["music-city"] = MusicSynth.City, ["music-battle"] = () => MusicSynth.Battle(false),
            ["music-boss"] = () => MusicSynth.Battle(true), ["music-story"] = MusicSynth.Story,
            ["music-victory"] = MusicSynth.Victory, ["music-defeat"] = MusicSynth.Defeat,
        };
        foreach (var name in Synth.Names.Where(n => n.Contains(only)))
        {
            var d = Synth.Make(name);
            Console.WriteLine($"{name,-13} {d.Length / (double)Synth.Rate,5:0.00} s  peak {Synth.Peak(d):0.00}  loudest 0.1 s {Synth.Loudest(d, Synth.Rate),6:0.0} dB, phone {Synth.Loudest(Synth.PhoneSpeaker(d, Synth.Rate), Synth.Rate),6:0.0} dB");
            Wav(Path.Combine(folder, name + ".wav"), d, Synth.Rate);
        }
        foreach (var m in music.Where(m => m.Key.Contains(only)))
        {
            var clock = Stopwatch.StartNew();
            var d = m.Value();
            Console.WriteLine($"{m.Key,-13} {d.Length / (double)MusicSynth.Rate,5:0.0} s  peak {Synth.Peak(d):0.00}  average {Synth.Average(d),6:0.0} dB, phone {Synth.Average(Synth.PhoneSpeaker(d, MusicSynth.Rate)),6:0.0} dB  (made in {clock.ElapsedMilliseconds} ms)");
            Wav(Path.Combine(folder, m.Key + ".wav"), d, MusicSynth.Rate);
        }
    }

    static void Wav(string path, float[] data, int rate)
    {
        using var w = new BinaryWriter(File.Create(path));
        w.Write("RIFF".ToCharArray()); w.Write(36 + data.Length * 2); w.Write("WAVEfmt ".ToCharArray()); w.Write(16);
        w.Write((short)1); w.Write((short)1); w.Write(rate); w.Write(rate * 2); w.Write((short)2); w.Write((short)16);
        w.Write("data".ToCharArray()); w.Write(data.Length * 2);
        foreach (var v in data) w.Write((short)(Math.Max(-1, Math.Min(1, v)) * 32767));
    }
}
