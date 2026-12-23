using System;

namespace Ranksurge.Core
{
    public enum SaveState
    {
        /// <summary>Nothing stored: a real first start.</summary>
        None,
        Loaded,
        /// <summary>There is a save, but it can't be read. Nothing was overwritten.</summary>
        Unreadable,
        /// <summary>The save is from a newer version of the game. Nothing was overwritten.</summary>
        TooNew,
    }

    /// <summary>
    /// Loads the stored save without ever losing one: an unreadable save is kept aside in a free slot, the last save
    /// that loaded is kept as a second copy, and the caller decides what to do. A new game is never started here.
    /// Storage and parsing come in as functions, so the rules can be tested without Unity.
    /// See plans/2026-12-23-save-safety-review.md, finding 1.
    /// </summary>
    public sealed class SaveVault
    {
        public const string Good = ".good", Broken = ".broken";
        public const int BrokenSlots = 3;

        readonly string _key;
        readonly Func<string, string> _get;
        readonly Action<string, string> _set;
        readonly Func<string, PlayerSave> _parse;

        /// <param name="parse">Text to a save as written, with no checks. May throw.</param>
        public SaveVault(string key, Func<string, string> get, Action<string, string> set, Func<string, PlayerSave> parse)
        {
            _key = key; _get = get; _set = set; _parse = parse;
        }

        static string BrokenKey(string key, int i) => key + Broken + (i == 0 ? "" : "." + (i + 1));

        /// <summary>Reads the stored save. Only a save that loaded refreshes the good copy.</summary>
        public SaveState Load(out PlayerSave save)
        {
            save = null;
            var text = _get(_key);
            if (string.IsNullOrEmpty(text)) return SaveState.None;
            try { save = Read(text); }
            catch (NewerSaveException) { return SaveState.TooNew; }
            catch (Exception) { KeepAside(text); return SaveState.Unreadable; }
            // A copy that can't be written must not make a good save look broken.
            try { if (_get(_key + Good) != text) _set(_key + Good, text); }
            catch (Exception) { }
            return SaveState.Loaded;
        }

        /// <summary>Text to a save this game can play: migrated and checked. Throws RulesException when it can't.</summary>
        public PlayerSave Read(string text)
        {
            PlayerSave s;
            try { s = _parse(text); }
            catch (Exception) { throw new RulesException("That save couldn't be read"); }
            if (s == null || s.kai == null) throw new RulesException("That save couldn't be read");
            if (s.version > PlayerSave.Version) throw new NewerSaveException();
            Progression.Migrate(s);
            Progression.Validate(s);
            return s;
        }

        /// <summary>The save from the last launch that worked, or null.</summary>
        public PlayerSave LastGood() => TryRead(_get(_key + Good));

        public bool HasBroken
        {
            get { for (int i = 0; i < BrokenSlots; i++) if (!string.IsNullOrEmpty(_get(BrokenKey(_key, i)))) return true; return false; }
        }

        /// <summary>The first kept-aside save that can be read now (an update may know how), or null.</summary>
        public PlayerSave ReadBroken()
        {
            for (int i = 0; i < BrokenSlots; i++) { var s = TryRead(_get(BrokenKey(_key, i))); if (s != null) return s; }
            return null;
        }

        public void ClearBroken() { for (int i = 0; i < BrokenSlots; i++) _set(BrokenKey(_key, i), ""); }

        PlayerSave TryRead(string text)
        {
            if (string.IsNullOrEmpty(text)) return null;
            try { return Read(text); } catch (Exception) { return null; }
        }

        /// <summary>Puts a bad save in the first free slot. A copy already there is never overwritten.</summary>
        void KeepAside(string text)
        {
            try
            {
                for (int i = 0; i < BrokenSlots; i++)
                {
                    var k = BrokenKey(_key, i);
                    var old = _get(k);
                    if (old == text) return;
                    if (string.IsNullOrEmpty(old)) { _set(k, text); return; }
                }
            }
            catch (Exception) { }
        }
    }

    /// <summary>The save was written by a newer version of the game.</summary>
    public sealed class NewerSaveException : RulesException
    {
        public NewerSaveException() : base("That save is from a newer version of the game. Update the game to use it.") { }
    }
}
