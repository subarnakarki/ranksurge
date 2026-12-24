using System.Collections.Generic;
using Ranksurge.Core;
using UnityEngine;

namespace Ranksurge.Game
{
    /// <summary>
    /// The Lantern Plaza home (plans/2026-12-17-lantern-plaza-3d.md): the square Subarna painted in five
    /// views, built in Blender and baked into game assets by tools/plaza/export_unity.py. The baked mesh
    /// carries the buildings, cobbles, props, lantern glow and the dark painterly grade; this file adds
    /// what the bake leaves to the game: the sea, a painted sky ring cut from the five views, the lamps
    /// that light the hunters and the wet cobbles, the building pins, and a banner per district cleared.
    /// When the assets aren't in the build, the home falls back to the older procedural street.
    /// </summary>
    public sealed partial class Arena
    {
        const string PlazaFolder = "Models/Hometown/";
        static readonly string[] PlazaAtlases = { "plaza-ground", "plaza-core", "plaza-ring" };

        sealed class PlazaPiece { public Mesh mesh; public int atlas; public bool ground; }

        /// <summary>Built once and kept: the home is rebuilt every visit, the 170k-triangle square is not.</summary>
        static List<PlazaPiece> _plaza;
        static bool _plazaTried;
        static readonly Dictionary<string, Material> _plazaMats = new Dictionary<string, Material>();

        /// <summary>One part of the square, in the arrays a Mesh takes.</summary>
        sealed class PlazaArrays { public PlazaMesh.Part part; public Vector3[] vertices, normals; public Vector2[] uv; public int[] triangles; }

        static System.Threading.Tasks.Task<List<PlazaArrays>> _plazaReading;

        /// <summary>
        /// Starts reading the square's 6.5 MB mesh file on another thread, so the first visit home only has to
        /// hand the arrays over. The game calls it as it boots; opening Home without it does the same and waits.
        /// </summary>
        public static void PreparePlaza()
        {
            if (_plaza != null || _plazaReading != null) return;
            var data = Resources.Load<TextAsset>(PlazaFolder + "plaza");
            if (data == null) return;
            var bytes = data.bytes;
            Resources.UnloadAsset(data);
            _plazaReading = System.Threading.Tasks.Task.Run(() => ReadPlaza(bytes));
        }

        /// <summary>Runs off the main thread: plain arrays only, no engine objects.</summary>
        static List<PlazaArrays> ReadPlaza(byte[] bytes)
        {
            var list = new List<PlazaArrays>();
            foreach (var p in PlazaMesh.Read(bytes).Parts)
            {
                int n = p.VertexCount;
                var a = new PlazaArrays { part = p, vertices = new Vector3[n], normals = new Vector3[n], uv = new Vector2[n], triangles = new int[p.indices.Length] };
                for (int i = 0; i < n; i++)
                {
                    a.vertices[i] = new Vector3(p.positions[i * 3], p.positions[i * 3 + 1], p.positions[i * 3 + 2]);
                    a.uv[i] = new Vector2(p.uvs[i * 2], p.uvs[i * 2 + 1]);
                    // Baked surfaces need no lighting normals; an up normal keeps the vertex layout complete.
                    a.normals[i] = p.normals != null ? new Vector3(p.normals[i * 3], p.normals[i * 3 + 1], p.normals[i * 3 + 2]) : new Vector3(0, 1, 0);
                }
                for (int i = 0; i < a.triangles.Length; i++) a.triangles[i] = p.indices[i];
                list.Add(a);
            }
            return list;
        }

        /// <summary>The baked square, or null when its assets aren't in the build (then the old street is used).</summary>
        static List<PlazaPiece> LoadPlaza()
        {
            if (_plazaTried) return _plaza;
            _plazaTried = true;
            foreach (var a in PlazaAtlases)
                if (Resources.Load<Texture2D>(PlazaFolder + a) == null) { Debug.LogWarning("Lantern Plaza: atlas missing: " + a); return null; }
            PreparePlaza();
            var reading = _plazaReading;
            _plazaReading = null;
            if (reading == null) return null;
            List<PlazaArrays> read;
            try { read = reading.GetAwaiter().GetResult(); }
            catch (System.Exception e) { Debug.LogWarning("Lantern Plaza: " + e.Message); return null; }

            var pieces = new List<PlazaPiece>();
            foreach (var a in read)
            {
                var p = a.part;
                var mesh = new Mesh { name = "plaza-" + p.name, hideFlags = HideFlags.DontUnloadUnusedAsset };
                mesh.vertices = a.vertices;
                mesh.uv = a.uv;
                mesh.normals = a.normals;
                mesh.triangles = a.triangles;
                mesh.RecalculateBounds();
                mesh.UploadMeshData(true);
                pieces.Add(new PlazaPiece { mesh = mesh, atlas = p.atlas, ground = p.ground });
            }
            _plaza = pieces;
            // The meshes are kept for the whole run; free them when it ends (each editor Play session too).
            Application.quitting += () =>
            {
                if (_plaza != null) foreach (var piece in _plaza) if (piece.mesh) Object.Destroy(piece.mesh);
                _plaza = null; _plazaTried = false;
            };
            return _plaza;
        }

        static Material PlazaMat(string key, Texture tex, float wet, float fog, float lamps = 0)
        {
            if (_plazaMats.TryGetValue(key, out var m) && m != null) return m;
            var sh = Shader.Find("Ranksurge/PlazaBaked");
            m = new Material(sh != null ? sh : Shader.Find("Unlit/Texture")) { name = key, mainTexture = tex };
            m.SetFloat("_Wet", wet);
            m.SetFloat("_LampGain", lamps);
            m.SetFloat("_FogAmount", fog);
            _plazaMats[key] = m;
            return m;
        }

        /// <summary>Night in the square: a cold moon behind the Lantern House, warm lamps, blue mist.</summary>
        static Theme PlazaTheme()
        {
            var t = Theme.For(0);
            t.key = "plaza";
            t.fog = Palette.Hex("#141C30");
            t.skyTop = Palette.Hex("#0A0F1C");
            t.skyHorizon = Palette.Hex("#1C2840");
            t.sun = Palette.Hex("#7F94D8") * 0.75f;
            // The moon in the Blender scene: high in the north, so it rims the team from behind.
            t.sunDir = new Vector3(0.2f, -0.62f, -0.76f);
            t.ambientSky = Palette.Hex("#2C3552");
            t.ambientGround = Palette.Hex("#3A2618");
            t.unitTint = Palette.Hex("#FFF1E0");
            t.fogStart = 26; t.fogEnd = 120; t.fogMax = 0.7f;
            t.wet = 0.6f;
            return t;
        }

        void BuildPlaza(List<PlazaPiece> pieces, int cleared)
        {
            foreach (var p in pieces)
            {
                var go = new GameObject(p.mesh.name);
                go.transform.SetParent(_root, false);
                go.AddComponent<MeshFilter>().sharedMesh = p.mesh;
                var r = go.AddComponent<MeshRenderer>();
                r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
                r.receiveShadows = false;
                var tex = Resources.Load<Texture2D>(PlazaFolder + PlazaAtlases[p.atlas]);
                r.sharedMaterial = PlazaMat(PlazaAtlases[p.atlas] + (p.ground ? "-wet" : ""), tex, p.ground ? 0.75f : 0f, 1f,
                    p.ground ? 1f : p.atlas == 2 ? 0f : 0.6f); // no lamp reaches the outer town's walls, so they skip the lamp loop
            }

            // The sea past the quay at the end of the market street, under the whole town.
            var sea = Quad("plaza-sea", new Vector3(0, -0.35f, 7.2f), new Vector3(340, 340, 1), new Vector3(90, 0, 0));
            var sm = Mat("plaza-sea", GrainTex(), Palette.Hex("#0C1424"));
            sm.SetFloat("_Wet", 1f);
            sea.GetComponent<Renderer>().sharedMaterial = sm;

            PlazaSky();

            // Lamps: eight slots light the hunters and put highlights on the wet cobbles. Positions are the
            // Blender scene's lights in game space (x, height, z north with the team at z 7.2).
            var warm = new Color(1f, 0.55f, 0.22f);
            AddLamp(new Vector3(0, 4.2f, 14.7f), 14, warm * 1.5f, 0.06f, null, default);          // Lantern House door
            AddLamp(new Vector3(-2.5f, 5.5f, 2.7f), 11, new Color(1f, 0.7f, 0.45f) * 1.1f, 0, null, default); // key on the team
            AddLamp(new Vector3(2f, 5f, 12.2f), 10, new Color(0.5f, 0.55f, 1f) * 1.1f, 0, null, default);   // cold rim from behind
            AddLamp(new Vector3(-6f, 3.4f, 11.2f), 9, warm * 1.3f, 0.1f, null, default);          // lamp posts round the square
            AddLamp(new Vector3(5f, 3.4f, 1.7f), 9, warm * 1.3f, 0.1f, null, default);
            AddLamp(new Vector3(8.3f, 3.4f, 12.6f), 9, warm * 1.3f, 0.1f, null, default);
            AddLamp(new Vector3(-4.6f, 3.4f, -0.8f), 9, warm * 1.3f, 0.1f, null, default);
            AddLamp(new Vector3(-11.5f, 2.6f, 20.8f), 9, Palette.Hex("#FFC857") * 1.4f, 0, null, default, 1.4f); // the Gatehouse portal

            // Building pins, above each building's roof or sign (the home screen's tap targets).
            Spots["house"] = new Vector3(0, 15f, 17.5f);
            Spots["gate"] = new Vector3(-11.5f, 10f, 22.2f);
            Spots["summon"] = new Vector3(-12.5f, 5f, 15.2f);
            Spots["barracks"] = new Vector3(9f, 13.2f, 17.7f);
            Spots["board"] = new Vector3(6.7f, 4.6f, 10f);
            Spots["arena"] = new Vector3(13.3f, 13.8f, 31.2f);

            // A pennant for every district the guild has cleared, strung in front of the Lantern House steps.
            if (cleared > 0)
            {
                const float y = 4.3f, z = 13.0f;
                float half = (cleared - 1) * 0.45f;
                var rope = Cylinder("pennant-rope", new Vector3(0, y + 0.55f, z), new Vector3(0.03f, half + 0.6f, 0.03f), Palette.Hex("#2A2420"));
                rope.transform.rotation = Quaternion.Euler(0, 0, 90);
                for (int d = 0; d < cleared; d++)
                {
                    var c = Chrome.DistrictColor(d);
                    float x = -half + d * 0.9f;
                    var flag = Box("district-pennant", new Vector3(x, y, z), new Vector3(0.55f, 1.0f, 0.04f), Vector3.zero, Color.Lerp(Palette.Hex("#3B0D12"), c, 0.45f));
                    var mark = Box("district-pennant-mark", new Vector3(x, y + 0.1f, z - 0.03f), new Vector3(0.22f, 0.22f, 0.02f), new Vector3(0, 0, 45), c);
                    Glow(mark, c, 1.6f);
                }
            }
        }

        /// <summary>
        /// The painted sky: a ring around the camera with Subarna's skyline (cranes, towers, the rift, the
        /// eclipse, the observatory, the Red Spire and its searchlights) over storm clouds, made by
        /// tools/plaza/make_sky.py. It follows the camera, so it never comes nearer, and it takes no fog.
        /// </summary>
        void PlazaSky()
        {
            var tex = Resources.Load<Texture2D>(PlazaFolder + "plaza-sky");
            if (App.I != null) App.I.SkyColor(_theme.skyTop);
            if (tex == null) return;
            const int seg = 72;
            const float radius = 130f, bottom = -18f, top = 155f; // elevation about -8° to 50°, as the painting
            var v = new Vector3[(seg + 1) * 2]; var uv = new Vector2[v.Length]; var tri = new int[seg * 6];
            for (int i = 0; i <= seg; i++)
            {
                float u = i / (float)seg, a = u * Mathf.PI * 2; // u 0 = north, turning east
                var dir = new Vector3(Mathf.Sin(a), 0, Mathf.Cos(a)) * radius;
                v[i * 2] = dir + Vector3.up * bottom; v[i * 2 + 1] = dir + Vector3.up * top;
                uv[i * 2] = new Vector2(u, 0); uv[i * 2 + 1] = new Vector2(u, 1);
                if (i == seg) break;
                int b = i * 2, k = i * 6;
                // Faces point inward, toward the camera at the centre.
                tri[k] = b; tri[k + 1] = b + 1; tri[k + 2] = b + 2;
                tri[k + 3] = b + 1; tri[k + 4] = b + 3; tri[k + 5] = b + 2;
            }
            var mesh = new Mesh { name = "plaza-sky" };
            mesh.vertices = v; mesh.uv = uv; mesh.triangles = tri;
            mesh.RecalculateNormals(); mesh.RecalculateBounds();
            var go = new GameObject("plaza-sky");
            go.transform.SetParent(_root, false);
            go.AddComponent<MeshFilter>().sharedMesh = mesh;
            var r = go.AddComponent<MeshRenderer>();
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.receiveShadows = false;
            var skyMat = PlazaMat("plaza-sky", tex, 0, 0);
            skyMat.renderQueue = 2450;   // after the town, so the screen-filling ring only fills what's left
            r.sharedMaterial = skyMat;
            go.AddComponent<FollowCamera>();
            var owner = _root.gameObject.GetComponent<MeshOwner>();
            if (owner == null) owner = _root.gameObject.AddComponent<MeshOwner>();
            owner.meshes.Add(mesh);
        }
    }

    /// <summary>Keeps the sky ring centred on the camera (level only), like a sky box.</summary>
    public sealed class FollowCamera : MonoBehaviour
    {
        void LateUpdate()
        {
            var cam = App.I != null ? App.I.Cam : Camera.main;
            if (cam == null) return;
            var p = cam.transform.position;
            transform.position = new Vector3(p.x, p.y, p.z);
        }
    }
}
