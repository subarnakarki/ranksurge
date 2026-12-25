using System;
using System.Collections;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// Sends a picture of part of the screen through Android's own share menu. The picture is saved in the phone's Pictures
    /// first, which is how other apps get to read it. From Android 10 on that needs no permission; before it, sharing is off.
    /// </summary>
    public static class Share
    {
        public static bool Can
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                try { using (var v = new AndroidJavaClass("android.os.Build$VERSION")) return v.GetStatic<int>("SDK_INT") >= 29; }
                catch (Exception e) { Debug.LogException(e); }
#endif
                return false;
            }
        }

        public static void Picture(RectTransform what, string title) => App.I.StartCoroutine(Take(what, title));

        static IEnumerator Take(RectTransform what, string title)
        {
            yield return new WaitForEndOfFrame(); // the screen can only be read once it is drawn
            if (!what) yield break;
            var c = new Vector3[4];
            what.GetWorldCorners(c); // pixels, on a canvas laid over the screen
            float past = (c[2].x - c[0].x) * 0.04f; // a little of the dark round it, and the torn edge
            int x = Mathf.Max(0, (int)(c[0].x - past)), y = Mathf.Max(0, (int)(c[0].y - past));
            int w = Mathf.Min(Screen.width, (int)(c[2].x + past)) - x, h = Mathf.Min(Screen.height, (int)(c[2].y + past)) - y;
            if (w <= 0 || h <= 0) yield break;
            var shot = new Texture2D(w, h, TextureFormat.RGB24, false);
            byte[] png;
            try
            {
                shot.ReadPixels(new Rect(x, y, w, h), 0, 0);
                shot.Apply();
                png = shot.EncodeToPNG();
            }
            finally { UnityEngine.Object.Destroy(shot); }
            try { Send(png, title); }
            catch (Exception e) { Debug.LogException(e); Chrome.Toast("The page could not be shared", Rift.Bad); }
        }

        static void Send(byte[] png, string title)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            using (var player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
            using (var activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
            using (var resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
            using (var media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
            using (var place = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
            using (var values = new AndroidJavaObject("android.content.ContentValues"))
            {
                values.Call("put", "_display_name", $"night-post-{DateTime.Now:yyyy-MM-dd-HHmmss}.png");
                values.Call("put", "mime_type", "image/png");
                values.Call("put", "relative_path", "Pictures/Rank Surge");
                using (var uri = resolver.Call<AndroidJavaObject>("insert", place, values))
                {
                    if (uri == null) throw new InvalidOperationException("no room for the picture");
                    using (var file = resolver.Call<AndroidJavaObject>("openOutputStream", uri))
                    {
                        file.Call("write", (sbyte[])(Array)png);
                        file.Call("close");
                    }
                    using (var send = new AndroidJavaObject("android.content.Intent", "android.intent.action.SEND"))
                    using (var intents = new AndroidJavaClass("android.content.Intent"))
                    {
                        send.Call<AndroidJavaObject>("setType", "image/png").Dispose();
                        send.Call<AndroidJavaObject>("putExtra", "android.intent.extra.STREAM", uri).Dispose();
                        send.Call<AndroidJavaObject>("addFlags", 1).Dispose(); // the app that gets it may read this one picture
                        using (var chooser = intents.CallStatic<AndroidJavaObject>("createChooser", send, title)) activity.Call("startActivity", chooser);
                    }
                }
            }
#endif
        }
    }
}
