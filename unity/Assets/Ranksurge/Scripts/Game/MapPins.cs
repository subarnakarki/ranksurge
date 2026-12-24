using System;
using System.Collections.Generic;
using System.Linq;
using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>The pins and names on the painted maps: sealed ones ticked, the next one lit, the rest locked.</summary>
    public static class MapPins
    {
        public enum State { Sealed, Next, Open, Locked }

        public sealed class Pin
        {
            public string name, sub, id;
            public State state;
            public float size;
            /// <summary>A face for a boss. Left out, the pin shows its state.</summary>
            public Sprite face;
            public Action tap;
        }

        public const float Bar = PaintedMap.NavBar;
        /// <summary>The headline's height below the plain top bar the paintings were measured for, and the room for the button above the bottom bar.</summary>
        public const float HeadStrip = 60, Ticket = 190;

        /// <summary>The widest a name can be.</summary>
        public const float NameWidth = 400;

        static readonly Color SealedFill = Palette.Hex("#1B5E4B");

        /// <summary>Builds every pin. Returns each pin's own rectangle, for the guide to point at.</summary>
        public static List<RectTransform> Build(PaintedMap map, IList<Vector2> spots, IList<Pin> pins, float widest = NameWidth)
        {
            map.Lift();
            var labels = new List<RectTransform>(); var widths = new List<float>(); var made = new List<RectTransform>();
            for (int i = 0; i < pins.Count; i++)
            {
                var p = pins[i];
                var box = Rift.Panel(map.Over, Rift.Ink.WithA(p.state == State.Locked ? 0.7f : 0.84f), "name-" + p.id);
                var ink = p.state == State.Locked ? Rift.Dim : Rift.Text;
                var name = Rift.Words(box.transform, p.name, 40, ink, TextAnchor.MiddleCenter, true, "name");
                Text sub = p.sub == null ? null : Rift.Words(box.transform, p.sub, Rift.Small, p.state == State.Sealed ? Rift.Better : p.state == State.Next ? Rift.Ask : Rift.Dim, TextAnchor.MiddleCenter, true, "sub");
                float w = Mathf.Clamp(Mathf.Max(name.preferredWidth, sub ? sub.preferredWidth : 0) + 48, 150, widest);
                name.Fits(28).rectTransform.Fill(16, sub ? 46 : 0, 16, sub ? 4 : 0);
                if (sub) sub.Fits(26).rectTransform.Fill(16, 6, 16, 56);
                box.Tappable(p.tap);
                labels.Add(box.rectTransform); widths.Add(w);
            }
            var at = spots.Take(pins.Count).Select(map.Point).ToList();
            var (low, high) = map.Clear;
            var where = MapLabels.Place(at, pins.Select(p => p.size).ToList(), widths, map.ScreenWidth, low, high);
            for (int i = 0; i < pins.Count; i++)
            {
                var spot = map.Spot(spots[i], "spot-" + pins[i].id);
                var b = where[i];
                labels[i].SetParent(spot, false);
                labels[i].AtC(0.5f, 0.5f, (b.left + b.right) / 2 - at[i].x, (b.bottom + b.top) / 2 - at[i].y, b.right - b.left, b.top - b.bottom);
                made.Add(Disc(spot, pins[i]));
            }
            return made;
        }

        static RectTransform Disc(RectTransform spot, Pin p)
        {
            var root = Ui.Rect(spot, "pin-" + p.id);
            root.AtC(0.5f, 0.5f, 0, 0, p.size, p.size);
            if (p.state == State.Next)
            {
                var halo = Ui.Image(root, Art.Glow, Rift.Ask.WithA(0.8f), "halo");
                halo.rectTransform.Fill(-70, -70, -70, -70);
                halo.gameObject.AddComponent<Pulse>();
            }
            bool locked = p.state == State.Locked;
            var disc = Ui.Image(root, Art.Circle, p.state == State.Sealed ? SealedFill : p.state == State.Next ? Rift.Text : Rift.Ink.WithA(0.92f), "disc");
            disc.rectTransform.Fill();
            if (p.face != null)
            {
                var face = Ui.Image(root, p.face, locked ? new Color(0.36f, 0.34f, 0.42f) : Color.white, "face");
                face.preserveAspect = true;
                face.rectTransform.Fill(6, 6, 6, 6);
            }
            var ring = Ui.Image(root, Art.CircleRing, p.state == State.Sealed ? Rift.Better : p.state == State.Next ? Rift.Ask : Rift.Dim.WithA(locked ? 0.55f : 1), "ring");
            ring.rectTransform.Fill();
            string sign = p.state == State.Sealed ? "line-check" : locked ? "line-lock" : null;
            if (sign != null)
            {
                // Over a face the sign gets a disc of its own at the corner.
                Transform on = root; float pad = p.size * 0.29f;
                if (p.face != null)
                {
                    var corner = Ui.Image(root, Art.Circle, p.state == State.Sealed ? SealedFill : Rift.Ink, "sign");
                    corner.rectTransform.At(1, 0, 6, -6, 62, 62);
                    on = corner.transform; pad = 13;
                }
                var icon = Ui.Image(on, Icons.Get(sign), locked ? Rift.Dim : Rift.Text, "icon");
                icon.preserveAspect = true;
                icon.rectTransform.Fill(pad, pad, pad, pad);
            }
            else if (p.face == null && p.state == State.Next)
                Ui.Image(root, Art.Circle, Rift.Go, "here").rectTransform.Fill(p.size * 0.3f, p.size * 0.3f, p.size * 0.3f, p.size * 0.3f);
            disc.Tappable(p.tap);
            return root;
        }

        /// <summary>Dark at the top for the headline, and at the bottom for the button.</summary>
        public static void Shades(RectTransform full)
        {
            Ui.Image(full, Art.GradientV, Rift.Ink.WithA(0.88f), "shade-top").rectTransform.Strip(true, 0, 380);
            var low = Ui.Image(full, Art.GradientV, Rift.Ink.WithA(0.9f), "shade-bottom").rectTransform.Strip(false, 0, 560);
            low.pivot = new Vector2(0.5f, 0.5f);
            low.anchoredPosition = new Vector2(0, 280);
            low.localScale = new Vector3(1, -1, 1);
        }

        /// <summary>The place above the bottom bar, where the one big button of a map sits.</summary>
        public static RectTransform Button(Component b, float width = 760) => b.Rt().At(0.5f, 0, 0, Bar + 20, width, 156);
    }
}
