using System.IO;
using System.Xml;
using UnityEditor.Android;
using UnityEngine;

namespace Ranksurge.EditorTools
{
    /// <summary>
    /// Android settings the game needs and Unity's defaults leave to chance.
    /// Game category: a game keeps its upright layout on tablets and foldables.
    /// Back: Android 16 stops sending the Back key the game listens for, unless the app opts out of the new gesture.
    /// Backup: says on purpose that Android may back up the save: cloud backup and phone-to-phone transfer, for the app's
    /// preferences only (that is where the save lives). Without this it depends on defaults nobody chose.
    /// Android restores it when the player signs in on a new phone, if they have backup on.
    /// See plans/2026-12-23-save-safety-review.md, finding 2.
    /// </summary>
    public sealed class AndroidManifestRules : IPostGenerateGradleAndroidProject
    {
        const string Ns = "http://schemas.android.com/apk/res/android";
        const string Rules = "ranksurge_backup_rules", OldRules = "ranksurge_backup_rules_old";
        const string Prefs = "<include domain=\"sharedpref\" path=\".\"/>";

        public int callbackOrder => 10;

        public void OnPostGenerateGradleAndroidProject(string path)
        {
            var main = Path.Combine(path, "src", "main");
            var xml = Path.Combine(main, "res", "xml");
            Directory.CreateDirectory(xml);
            // Android 12 and up reads the first file, older phones the second.
            File.WriteAllText(Path.Combine(xml, Rules + ".xml"),
                $"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<data-extraction-rules>\n  <cloud-backup>{Prefs}</cloud-backup>\n  <device-transfer>{Prefs}</device-transfer>\n</data-extraction-rules>\n");
            File.WriteAllText(Path.Combine(xml, OldRules + ".xml"),
                $"<?xml version=\"1.0\" encoding=\"utf-8\"?>\n<full-backup-content>{Prefs}</full-backup-content>\n");

            var file = Path.Combine(main, "AndroidManifest.xml");
            var doc = new XmlDocument();
            doc.Load(file);
            var app = doc.SelectSingleNode("/manifest/application") as XmlElement;
            if (app == null) throw new UnityEditor.Build.BuildFailedException("No <application> in " + file + ": the save backup rules can't be set");
            app.SetAttribute("allowBackup", Ns, "true");
            app.SetAttribute("dataExtractionRules", Ns, "@xml/" + Rules);
            app.SetAttribute("fullBackupContent", Ns, "@xml/" + OldRules);
            app.SetAttribute("appCategory", Ns, "game");
            app.SetAttribute("enableOnBackInvokedCallback", Ns, "false");
            foreach (XmlElement activity in app.SelectNodes("activity")) activity.SetAttribute("enableOnBackInvokedCallback", Ns, "false");
            doc.Save(file);
            Debug.Log("Ranksurge build: backup, game category and Back rules set in " + file);
        }
    }
}
