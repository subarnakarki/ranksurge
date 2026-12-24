using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The cutscene subtitle box: an ink panel near the bottom with the speaker's coloured name plate and one line of text.
    /// Cutscenes and the tutorial's guided prompts both use it, so a prompt reads like the story talking.
    /// </summary>
    public sealed class SubtitleBox
    {
        public readonly RectTransform Box;
        public readonly Image Plate;
        public readonly Text Name, Line;

        public SubtitleBox(RectTransform parent, float y = 456)
        {
            Box = Ui.Rect(parent, "box");
            Box.At(0.5f, 0, 0, y, 1000, 250);
            Box.pivot = new Vector2(0.5f, 0);
            Rift.Panel(Box, Rift.Ink.WithA(0.95f), "panel").rectTransform.Fill();
            Plate = Rift.Panel(Box, Palette.Gold, "plate", 0.6f);
            Plate.rectTransform.At(0, 1, 32, 34, 380, 68);
            Name = Rift.Head(Plate.transform, "", 48, Rift.Ink, TextAnchor.MiddleCenter).Fits(34);
            Name.rectTransform.Fill(16, 0, 30, 0);
            Line = Rift.Words(Box, "", 40, Rift.Text);
            Line.rectTransform.Fill(36, 24, 36, 50);
        }

        /// <summary>Sets the speaker plate from a story speaker id (kai, sera ...). An unknown id hides the plate.</summary>
        public void SetSpeaker(string speakerId)
        {
            Story.Speakers.TryGetValue(speakerId ?? "", out var sp);
            bool show = sp != null && !string.IsNullOrEmpty(sp.name);
            Plate.gameObject.SetActive(show);
            if (!show) return;
            Name.text = sp.name;
            Plate.color = Palette.Hex(sp.hex);
        }
    }
}
