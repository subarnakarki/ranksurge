using Ranksurge.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Ranksurge.Game
{
    /// <summary>
    /// The cutscene subtitle box: a dark panel near the bottom with the speaker's coloured name plate and one line of text.
    /// Cutscenes and the tutorial's guided prompts both use it, so a prompt reads like the story talking.
    /// </summary>
    public sealed class SubtitleBox
    {
        public readonly RectTransform Box;
        public readonly Image Plate;
        public readonly Text Name, Line;

        public SubtitleBox(RectTransform parent, float y = 320)
        {
            Box = Ui.Rect(parent, "box");
            Box.At(0.5f, 0, 0, y, 1000, 250);
            Box.pivot = new Vector2(0.5f, 0);
            var panel = Ui.Panel(Box, new Color(0.05f, 0.045f, 0.06f, 0.9f), "panel");
            panel.rectTransform.Fill();
            Plate = Ui.Panel(Box, Palette.Gold, "plate");
            Plate.rectTransform.At(0, 1, 30, 26, 360, 56);
            Name = Ui.Text(Plate.transform, "", 30, Palette.GoldInk, TextAnchor.MiddleCenter, true);
            Name.rectTransform.Fill();
            Line = Ui.Text(Box, "", 36, Palette.TextMain, TextAnchor.UpperLeft);
            Line.rectTransform.Fill(36, 24, 36, 50);
            Line.horizontalOverflow = HorizontalWrapMode.Wrap;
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
