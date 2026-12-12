# Story voices

`make_voices.py` makes one voice clip for every line of the Season 1 story with [Piper](https://github.com/OHF-Voice/piper1-gpl),
a free text-to-speech engine that runs offline. It reads the script from `Story.cs`, so a changed line only needs the
script run again. Clips go to `unity/Assets/Resources/Voice/<scene>-<NN>.ogg`, and `lines.tsv` lists which clip is which line.
The edit-mode test `VoiceClipTests` fails if a line has no clip.

```
pip install piper-tts numpy        # ffmpeg with rubberband must be on PATH
python tools/voices/make_voices.py              # every clip
python tools/voices/make_voices.py end-red      # only scenes whose id starts with this
```

## Who sounds like whom

| Speaker | Piper voice | Treatment |
|---|---|---|
| Narrator | en_US norman (medium) | a little slower |
| Kai | en_US mike (medium) | a little quicker |
| Sera Vance | en_US kristin (medium) | |
| Narae Seol | en_US ljspeech (high) | a little slower |
| Gunho Pyo | en_US joe (medium) | slower, 2 semitones lower |
| Veyra | en_GB alba (medium) | slower, 1 semitone lower, echo |
| Bosses | en_US john (medium) | 6 semitones lower, soft-clipped growl, echo |
| `*sound*` boss lines | made in the script | howl, screaming steel, the sun going dark |

Piper only spells a few names differently so it says them right (Narae Seol, Gunho Pyo, Sera); the subtitles are unchanged.

## Licenses and credits

Every voice was picked because its training data allows commercial use. The Piper program itself is only used to make
the clips and isn't shipped in the game.

- norman, kristin, john: trained on LibriVox recordings, public domain.
- ljspeech: LJ Speech dataset, public domain.
- mike, joe: OHF-Voice voice datasets, CC0.
- alba: "Alba" voice from the University of Edinburgh's datashare (CC BY 4.0). Credit needed: *Voice of Veyra made with
  the Piper "alba" voice, trained on a dataset from the University of Edinburgh, CC BY 4.0.* This line belongs in the
  game's credits and the store listing.

Voices not used, because their data isn't licensed for commercial use: lessac, ryan, hfc_female, hfc_male, alan, l2arctic.
