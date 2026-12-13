"""The Rank Surge art style, a standing rule from Subarna (2026-12-13). See plans/art/style.md.

Every Gemini image prompt = [subject] + STYLE_BLOCK + save_line(filename). The style block is used word for word.
"""

STYLE_BLOCK = ("Dark rich painterly anime glamour splash art, highly detailed, glossy skin with soft highlights, "
               "dramatic rim light and backlight, deep shadows, saturated jewel tones, intricate lace and fabric detail, "
               "ornate detailing, cinematic lighting, character fills the frame, vertical 3:4, knees-up, premium mobile "
               "RPG gacha card illustration, no text, no logo, no frame, no border, no watermark.")

# Words that never go in a Rank Surge prompt.
NEVER_USE = ["flat cel shading", "soft cel shading", "desaturated colors", "muted palette", "simple line art",
             "cartoon style"]

# Monsters and bosses keep a plain light-gray background so import_art.py can cut them out.
CREATURE_LINE = ("Full body, whole creature in frame with space around it, standing three-quarter view facing left, "
                 "on a plain flat solid light-gray background with no shadow, no floor and no scenery, with the same "
                 "painterly rendering, glossy highlights and dramatic lighting.")

# Backdrops keep the phone shape and a quiet lower third for menus.
BACKDROP_LINE = ("Vertical 9:16 mobile game background painting, no characters, no creatures, the lower third darker "
                 "and quieter for menus, in the same dark saturated painterly style.")


def save_line(filename):
    return f"Then save the finished image to my Google Drive, in the folder named ranksurge, as {filename}."


def prompt(subject, filename):
    """[subject] + [style block] + [save line], checked against the never-use list."""
    text = subject.strip() + " " + STYLE_BLOCK + " " + save_line(filename)
    bad = [w for w in NEVER_USE if w in text.lower()]
    if bad:
        raise ValueError(f"{filename}: prompt uses {bad}")
    return text
