using System;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.Profiling;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// Hidden performance readout (plans/2026-12-23-performance-review.md, PR 1): tap the version text in Settings
    /// seven times to show or hide it. Each screen starts its own numbers, so a freeze is named by where it happened.
    /// </summary>
    public sealed class PerfReadout : MonoBehaviour
    {
        const string Key = "perf-readout";
        public const int Taps = 7;

        static PerfReadout _i;
        readonly FrameStats _frames = new FrameStats(1024), _cpu = new FrameStats(256), _gpu = new FrameStats(256);
        readonly FrameTiming[] _timing = new FrameTiming[1];
        Text _text;
        GameObject _canvas;
        string _screen = "";
        float _longest, _next;
        int _gcStart;

        public static bool On => _i != null && _i.enabled;

        public static void Init(GameObject host)
        {
            _i = host.AddComponent<PerfReadout>();
            _i.enabled = PlayerPrefs.GetInt(Key, 0) == 1;
        }

        public static void Toggle()
        {
            if (_i == null) return;
            _i.enabled = !_i.enabled;
            PlayerPrefs.SetInt(Key, _i.enabled ? 1 : 0);
            PlayerPrefs.Save();
        }

        void OnEnable()
        {
            _screen = "";
            if (_canvas != null) { _canvas.SetActive(true); return; }
            // Its own canvas, so its changing text never re-batches the game's.
            var c = Ui.MakeCanvas("Performance", 500);
            _canvas = c.gameObject;
            DontDestroyOnLoad(_canvas);
            c.GetComponent<GraphicRaycaster>().enabled = false;
            var back = Ui.Image(c.transform, Art.Pixel, new Color(0, 0, 0, 0.7f), "back");
            back.rectTransform.At(0, 1, 12, -300, 520, 214);
            _text = Ui.Text(back.transform, "", 24, Color.white, TextAnchor.UpperLeft);
            _text.rectTransform.Fill(12, 8, 12, 8);
        }

        void OnDisable() { if (_canvas != null) _canvas.SetActive(false); }

        void Update()
        {
            string now = App.I != null ? App.I.ScreenName : "";
            float ms = Time.unscaledDeltaTime * 1000f;
            if (now != _screen)
            {
                // The frame that opened a screen belongs to that screen: that is where first-use freezes are.
                _screen = now;
                _frames.Clear(); _cpu.Clear(); _gpu.Clear();
                _longest = 0;
                _gcStart = GC.CollectionCount(0);
            }
            _frames.Add(ms);
            _longest = Mathf.Max(_longest, ms);
            FrameTimingManager.CaptureFrameTimings();
            if (FrameTimingManager.GetLatestTimings(1, _timing) > 0)
            {
                _cpu.Add((float)_timing[0].cpuFrameTime);
                if (_timing[0].gpuFrameTime > 0) _gpu.Add((float)_timing[0].gpuFrameTime);
            }
            if (Time.unscaledTime < _next) return;
            _next = Time.unscaledTime + 0.5f;
            var f = _frames.Read();
            const float mb = 1f / (1024 * 1024);
            string gpu = _gpu.Count > 0 ? $"{_gpu.Read().typical:0.0}" : "n/a", cpu = _cpu.Count > 0 ? $"{_cpu.Read().typical:0.0}" : "n/a";
            _text.text = $"{_screen}  {(f.typical > 0 ? 1000f / f.typical : 0):0} FPS\n" +
                $"Frame ms: typical {f.typical:0.0}, slow 5% {f.slow5:0.0}, slow 1% {f.slow1:0.0}\n" +
                $"Longest freeze here: {_longest:0} ms\n" +
                $"CPU {cpu} ms, GPU {gpu} ms\n" +
                $"Collections here: {GC.CollectionCount(0) - _gcStart}\n" +
                $"Memory: {Profiler.GetTotalAllocatedMemoryLong() * mb:0} of {Profiler.GetTotalReservedMemoryLong() * mb:0} MB, code {GC.GetTotalMemory(false) * mb:0} MB";
        }
    }
}
