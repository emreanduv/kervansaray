using System.Collections.Generic;
using UnityEngine;

namespace Kervansaray
{
    // The inn in Göreme: stone floor, low cut-away tuff walls, six rooms, the desk, tea corner, balloon desk,
    // fairy chimneys, Erciyes on the horizon and balloons in the sky.
    // Layout is written in plan coordinates (h): +hz is toward the entrance; world z = -hz.
    public partial class Game
    {
        public static Vector3 V(float hx, float hz, float y = 0) => new Vector3(hx, y, -hz);

        // 0 = Göreme (Cappadocia), 1 = Pamukkale (Denizli)
        int loc = -1;
        string WallMat => loc == 1 ? "WallWhite" : "Wall";
        string CapMat => loc == 1 ? "Marble" : "WallCap";

        public class Box2 { public float x0, x1, z0, z1; public string id; public bool off; }
        readonly List<Box2> walls = new List<Box2>();

        // collider given in plan coordinates
        Box2 Col(float hx0, float hx1, float hz0, float hz1, string id = null)
        {
            var b = new Box2 { x0 = Mathf.Min(hx0, hx1), x1 = Mathf.Max(hx0, hx1), z0 = -Mathf.Max(hz0, hz1), z1 = -Mathf.Min(hz0, hz1), id = id };
            walls.Add(b); return b;
        }

        public class Room
        {
            public int i, s; public float zc; public bool unlocked, dirty, hkLock; public Guest reserved; public float prog;
            public GameObject furn, mess, locked, blanket, deluxe; public Box2 bed; public bool lux;
            public Vector3 Center => V(s * 5.4f, zc);
        }
        public static readonly int[] RoomS = { -1, 1, -1, 1, -1, 1 };
        public static readonly float[] RoomZ = { -2.6f, -2.6f, -7.5f, -7.5f, -12.4f, -12.4f };
        readonly List<Room> rooms = new List<Room>();
        GameObject teaStation, balStation, hkCart, kahGo, hamGo, kilGo;
        public static readonly Vector2[] Tables = { new Vector2(-10.2f, 17.2f), new Vector2(-6.6f, 17.2f), new Vector2(-10.2f, 20.8f), new Vector2(-6.6f, 20.8f) };
        readonly List<Transform> skyBalloons = new List<Transform>();
        readonly List<Transform> launches = new List<Transform>();

        static Mesh QuadUV(float w, float d, float ru, float rv)
        {
            var m = new Mesh();
            m.vertices = new[] { new Vector3(-w / 2, 0, -d / 2), new Vector3(w / 2, 0, -d / 2), new Vector3(w / 2, 0, d / 2), new Vector3(-w / 2, 0, d / 2) };
            m.uv = new[] { new Vector2(0, 0), new Vector2(ru, 0), new Vector2(ru, rv), new Vector2(0, rv) };
            m.triangles = new[] { 0, 2, 1, 0, 3, 2 };
            m.normals = new[] { Vector3.up, Vector3.up, Vector3.up, Vector3.up };
            m.RecalculateTangents(); m.RecalculateBounds(); return m;
        }

        GameObject Rug(Transform p, Vector3 pos, float w, float d, int kilim, float rotY = 0, float rv = 1)
        {
            var g = Art.Part(p, Art.Cached("rug" + w + "_" + d + "_" + rv, () => QuadUV(w, d, 1, rv)), Art.M("Kilim" + kilim), pos + Vector3.up * 0.015f, new Vector3(0, rotY, 0), false);
            g.GetComponent<MeshRenderer>().receiveShadows = true;
            return g;
        }

        // wall segment in plan coordinates (axis-aligned), with a lighter stone cap
        void Wall(float hx0, float hz0, float hx1, float hz1, float h = 1.25f, float t = 0.3f)
        {
            float w = Mathf.Abs(hx1 - hx0); if (w < t) w = t;
            float d = Mathf.Abs(hz1 - hz0); if (d < t) d = t;
            var c = V((hx0 + hx1) / 2, (hz0 + hz1) / 2);
            Art.Box(world, c + Vector3.up * h / 2, new Vector3(w, h, d), Art.M(WallMat), default, 1.6f);
            Art.Box(world, c + Vector3.up * (h + 0.05f), new Vector3(w + 0.08f, 0.1f, d + 0.08f), Art.M(CapMat), default, 1.2f);
            Col((hx0 + hx1) / 2 - w / 2, (hx0 + hx1) / 2 + w / 2, (hz0 + hz1) / 2 - d / 2, (hz0 + hz1) / 2 + d / 2);
        }

        GameObject Lantern(Transform p, Vector3 pos, float s = 1f)
        {
            var g = new GameObject("fener"); g.transform.SetParent(p, false); g.transform.position = pos; g.transform.localScale = Vector3.one * s;
            Art.Cyl(g.transform, Vector3.zero, 0.14f, 0.16f, 0.06f, Art.M("Brass"), 8);
            Art.Cyl(g.transform, new Vector3(0, 0.06f, 0), 0.13f, 0.1f, 0.3f, Art.M("Lamp"), 6);
            Art.Cone(g.transform, new Vector3(0, 0.36f, 0), 0.17f, 0.2f, Art.M("Brass"), 6);
            Art.Ball(g.transform, new Vector3(0, 0.58f, 0), 0.04f, Art.M("Brass"));
            var gl = Art.Part(g.transform, Art.Cached("haloq", () => Billboard.QuadMesh()), Art.Tint("FxAdd", new Color(1f, 0.6f, 0.25f, 0.45f)), new Vector3(0, 0.22f, 0), default, false);
            gl.transform.localScale = Vector3.one * 1.3f; gl.AddComponent<Billboard>();
            return g;
        }

        GameObject TeaGlass(Transform p, Vector3 pos, float s = 1f)
        {
            var g = new GameObject("cay"); g.transform.SetParent(p, false); g.transform.localPosition = pos; g.transform.localScale = Vector3.one * s;
            var glass = new[] { new Vector2(0.001f, 0), new Vector2(0.07f, 0), new Vector2(0.075f, 0.012f), new Vector2(0.052f, 0.08f), new Vector2(0.045f, 0.13f), new Vector2(0.062f, 0.22f), new Vector2(0.068f, 0.26f) };
            var tea = new[] { new Vector2(0.001f, 0.015f), new Vector2(0.065f, 0.015f), new Vector2(0.048f, 0.08f), new Vector2(0.04f, 0.13f), new Vector2(0.056f, 0.2f), new Vector2(0.001f, 0.2f) };
            Art.Part(g.transform, Art.Cached("teaLiq", () => MeshGen.Lathe(tea, 14, 1f)), Art.M("Tea"), new Vector3(0, 0.02f, 0), default, false);
            Art.Part(g.transform, Art.Cached("teaGlass", () => MeshGen.Lathe(glass, 14, 1f)), Art.M("Glass"), new Vector3(0, 0.02f, 0), default, false);
            Art.Cyl(g.transform, Vector3.zero, 0.12f, 0.1f, 0.02f, Art.M("Marble"), 14);
            return g;
        }

        void Plant(Transform p, Vector3 pos, bool tall)
        {
            Art.Cyl(p, pos, 0.28f, 0.2f, 0.45f, Art.Tint("Flat", new Color(0.72f, 0.38f, 0.22f)), 14);
            if (tall) Art.Part(p, Art.Cached("cypress", () => MeshGen.Conifer(8f, 1.4f, 31)), Art.M("NeedlesDark"), pos + Vector3.up * 0.2f).transform.localScale = new Vector3(0.32f, 0.3f, 0.32f);
            else Art.Nature("shrub_02", p, pos + Vector3.up * 0.42f, 0.8f, Random.Range(0, 360f));
        }

        void Sedir(Transform p, Vector3 c, float len, bool alongZ, int kilim)
        {
            var g = new GameObject("sedir"); g.transform.SetParent(p, false); g.transform.position = c; if (alongZ) g.transform.rotation = Quaternion.Euler(0, 90, 0);
            Art.Box(g.transform, new Vector3(0, 0.2f, 0), new Vector3(len, 0.4f, 0.75f), Art.M("Wood"));
            Art.Box(g.transform, new Vector3(0, 0.47f, 0), new Vector3(len - 0.05f, 0.14f, 0.7f), Art.M("Kilim" + kilim), default, 0.7f);
            for (int i = 0; i < Mathf.FloorToInt(len / 0.8f); i++)
            {
                var cu = Art.Box(g.transform, new Vector3(-len / 2 + 0.45f + i * 0.8f, 0.72f, 0.26f), new Vector3(0.6f, 0.45f, 0.18f), Art.M(i % 2 == 0 ? "ClothRed" : "ClothTq"));
                cu.transform.localRotation = Quaternion.Euler(14, 0, 0);
            }
        }

        void Poster(Vector3 pos, float yaw, string a, string b, Color bg, Color fg)
        {
            var g = new GameObject("pano"); g.transform.SetParent(world, false); g.transform.position = pos; g.transform.rotation = Quaternion.Euler(0, yaw, 0);
            Art.Box(g.transform, Vector3.zero, new Vector3(1.0f, 1.2f, 0.06f), Art.M("Wood"));
            Art.Box(g.transform, new Vector3(0, 0, -0.035f), new Vector3(0.88f, 1.08f, 0.01f), Art.Tint("Flat", bg));
            Art.WorldText(g.transform, a, new Vector3(0, 0.22f, -0.05f), Quaternion.identity, 0.34f, fg, font);
            Art.WorldText(g.transform, b, new Vector3(0, -0.18f, -0.05f), Quaternion.identity, 0.26f, fg, font);
        }

        // switch between inns: the whole static world is rebuilt for the chosen place
        void SetLocation(int l)
        {
            if (l == loc) return;
            if (world != null) Destroy(world.gameObject);
            walls.Clear(); rooms.Clear(); skyBalloons.Clear(); launches.Clear();
            BuildWorld(l);
        }

        void BuildWorld(int place)
        {
            loc = place;
            world = new GameObject("World").transform;
            Random.InitState(1923);
            // ground: Cappadocian tuff all around, warm stone courtyard, tiled inn floor
            var ground = Art.Part(world, MeshGen.Quad(520, 520, 7f), Art.M(loc == 1 ? "Travertine" : "TuffGround"), new Vector3(0, -0.02f, 0), default, false);
            ground.GetComponent<MeshRenderer>().receiveShadows = true;
            Art.Part(world, MeshGen.Quad(19f, 25.6f, 4f), Art.M("Floor"), V(0, -2.6f, 0.003f), default, false);
            Art.Part(world, MeshGen.Quad(4.6f, 9f, 3f), Art.M("Court"), V(0, 14.5f, 0.004f), default, false);
            Rug(world, V(0, -7.6f), 1.7f, 14.6f, 0, 0, 4f);
            Rug(world, V(0, 6.4f), 3.2f, 6.4f, 4, 0, 1f);

            // outer walls, back wall with niches, low front parapet
            Wall(-9.35f, -15.1f, -9.35f, 10.1f); Wall(9.35f, -15.1f, 9.35f, 10.1f);
            Wall(-9.5f, -15.15f, 9.5f, -15.15f, 2.8f, 0.35f);
            for (int i = -4; i <= 4; i++)
            {
                Art.Box(world, V(i * 2f, -14.95f, 1.2f), new Vector3(0.9f, 1.4f, 0.06f), Art.Tint("Flat", new Color(0.42f, 0.3f, 0.2f)));
                Art.Cyl(world, V(i * 2f, -14.95f, 1.9f), 0.45f, 0.45f, 0.06f, Art.Tint("Flat", new Color(0.42f, 0.3f, 0.2f)), 16, 1f, new Vector3(90, 0, 0));
                if (i % 2 == 0) Lantern(world, V(i * 2f, -14.85f, 2.9f), 1.1f);
            }
            Wall(-9.5f, 10f, -2.3f, 10f, 0.6f); Wall(2.3f, 10f, 9.5f, 10f, 0.6f);
            // rooms: front walls, dividers, corridor walls with doorways
            float[] div = { -0.15f, -5.05f, -9.95f };
            foreach (int s in new[] { -1, 1 })
            {
                foreach (var z in div) Wall(s * 2f, z, s * 9.2f, z);
                for (int r = 0; r < 3; r++)
                {
                    float a = div[r], b = r < 2 ? div[r + 1] : -15f, c = RoomZ[r * 2];
                    Wall(s * 2f, a, s * 2f, c + 0.85f); Wall(s * 2f, c - 0.85f, s * 2f, b);
                    foreach (var dz in new[] { -0.85f, 0.85f }) Art.Box(world, V(s * 2f, c + dz, 0.8f), new Vector3(0.36f, 1.6f, 0.36f), Art.M("Wood"));
                    Art.Box(world, V(s * 2f, c, 1.62f), new Vector3(0.36f, 0.14f, 2.06f), Art.M("Wood"));
                    Lantern(world, V(s * 2f, c + 1.2f, 1.36f), 0.9f);
                }
            }
            // reception desk
            var desk = new GameObject("resepsiyon").transform; desk.SetParent(world, false);
            Art.Box(desk, V(0, 2.5f, 0.5f), new Vector3(4.6f, 1.0f, 1.0f), Art.M("Wood"));
            Art.Box(desk, V(0, 2.5f, 1.05f), new Vector3(4.85f, 0.09f, 1.2f), Art.M("Marble"));
            for (int i = -1; i <= 1; i++) Art.Box(desk, V(i * 1.45f, 3.02f, 0.5f), new Vector3(1.2f, 0.62f, 0.05f), Art.M("Planks"));
            Art.Ball(desk, V(0.9f, 2.75f, 1.12f), 0.12f, Art.M("Brass"));
            Art.Box(desk, V(-0.6f, 2.6f, 1.13f), new Vector3(0.55f, 0.06f, 0.4f), Art.M("ClothRed"));
            Art.Box(desk, V(-0.6f, 2.6f, 1.17f), new Vector3(0.5f, 0.02f, 0.36f), Art.M("Linen"));
            Lantern(desk, V(-2.1f, 2.4f, 1.1f)); Lantern(desk, V(2.1f, 2.4f, 1.1f));
            Col(-2.35f, 2.35f, 1.95f, 3.05f);
            // lobby furniture
            Sedir(world, V(-8.75f, 7.4f), 2.4f, true, 1); Col(-9.15f, -8.35f, 6.2f, 8.6f);
            Sedir(world, V(8.75f, 7.4f), 2.4f, true, 3); Col(8.35f, 9.15f, 6.2f, 8.6f);
            Plant(world, V(-2.9f, 9.5f), true); Plant(world, V(2.9f, 9.5f), true); Plant(world, V(-8.6f, 9.3f), false); Plant(world, V(8.6f, 9.3f), false);
            Plant(world, V(-1.6f, -14.4f), true); Plant(world, V(1.6f, -14.4f), true);
            foreach (var pp in new[] { new Vector2(-2.9f, 9.5f), new Vector2(2.9f, 9.5f), new Vector2(-8.6f, 9.3f), new Vector2(8.6f, 9.3f), new Vector2(-1.6f, -14.4f), new Vector2(1.6f, -14.4f) }) Col(pp.x - 0.3f, pp.x + 0.3f, pp.y - 0.3f, pp.y + 0.3f);
            // boards show only Mr. Anduv! games and brand
            Poster(V(-9.17f, 4.6f, 0.8f), -90f, "Mr. Anduv!", "FM", new Color(0.12f, 0.18f, 0.34f), new Color(0.95f, 0.76f, 0.19f));
            Poster(V(9.17f, 4.5f, 0.8f), 90f, "Kervan", "Yolu", new Color(0.64f, 0.19f, 0.17f), new Color(0.97f, 0.91f, 0.79f));
            Poster(V(9.17f, 5.6f, 0.8f), 90f, "Yokuş", "Yolu", new Color(0.11f, 0.42f, 0.43f), new Color(0.97f, 0.91f, 0.79f));
            foreach (var lp in new[] { V(-9.1f, 1.2f, 1.36f), V(9.1f, 1.2f, 1.36f), V(-9.1f, 8.8f, 1.36f), V(9.1f, 8.8f, 1.36f) }) Lantern(world, lp);
            foreach (var lp in new[] { V(0, 2.2f, 2.3f), V(0, -8f, 2.3f), V(0, -13f, 2.3f) })
            {
                var l = new GameObject("lamba").AddComponent<Light>(); l.transform.SetParent(world, false); l.transform.position = lp;
                l.type = LightType.Point; l.color = new Color(1f, 0.66f, 0.38f); l.intensity = 2.2f; l.range = 7.5f; l.shadows = LightShadows.None;
            }

            // rooms
            for (int i = 0; i < 6; i++) rooms.Add(BuildRoom(i));

            // tea corner
            teaStation = new GameObject("cayocagi"); teaStation.transform.SetParent(world, false);
            var tt = teaStation.transform;
            Art.Box(tt, V(-8.5f, 2.6f, 0.48f), new Vector3(1.15f, 0.95f, 2.3f), Art.M("Wood"));
            Art.Box(tt, V(-8.5f, 2.6f, 0.98f), new Vector3(1.25f, 0.07f, 2.45f), Art.M("Copper"));
            var sam = new[] { new Vector2(0.001f, 0), new Vector2(0.22f, 0), new Vector2(0.2f, 0.1f), new Vector2(0.16f, 0.18f), new Vector2(0.28f, 0.35f), new Vector2(0.3f, 0.55f), new Vector2(0.24f, 0.72f), new Vector2(0.12f, 0.78f), new Vector2(0.16f, 0.9f), new Vector2(0.1f, 1.0f), new Vector2(0.001f, 1.02f) };
            Art.Part(tt, Art.Cached("semaver", () => MeshGen.Lathe(sam, 22, 1f)), Art.M("Brass"), V(-8.55f, 2.0f, 1.01f));
            Art.Ball(tt, V(-8.55f, 2.0f, 2.1f), 0.15f, Art.Tint("Flat", new Color(0.92f, 0.9f, 0.86f)));
            for (int k = 0; k < 5; k++) TeaGlass(tt, V(-8.3f + (k % 2) * 0.18f - 0.1f, 2.6f + k * 0.17f, 1.02f), 1.3f);
            Col(-9.1f, -7.9f, 1.4f, 3.8f, "tea");
            // balloon tour desk
            balStation = new GameObject("balon"); balStation.transform.SetParent(world, false);
            var bt = balStation.transform;
            Art.Box(bt, V(8.5f, 2.6f, 0.48f), new Vector3(1.15f, 0.95f, 2.3f), Art.Tint("Flat", new Color(0.11f, 0.42f, 0.43f)));
            Art.Box(bt, V(8.5f, 2.6f, 0.98f), new Vector3(1.25f, 0.07f, 2.45f), Art.M("Marble"));
            if (loc == 1)
            {
                var m1 = Paraglider(bt, V(8.5f, 2.1f, 1.5f), "ClothRed"); m1.transform.localScale = Vector3.one * 0.22f;
                var m2 = Paraglider(bt, V(8.6f, 3.1f, 1.4f), "ClothYel"); m2.transform.localScale = Vector3.one * 0.18f;
            }
            else
            {
                var mini = Art.Balloon(bt, V(8.5f, 2.1f, 1.1f), "ClothRed", font, null); mini.transform.localScale = Vector3.one * 0.16f;
                var mini2 = Art.Balloon(bt, V(8.6f, 3.1f, 1.05f), "ClothTq", font, null); mini2.transform.localScale = Vector3.one * 0.12f;
            }
            Col(7.9f, 9.1f, 1.4f, 3.8f, "bal");
            // housekeeping cart
            hkCart = new GameObject("arabasi"); hkCart.transform.SetParent(world, false);
            Art.Box(hkCart.transform, V(-7.7f, 8.6f, 0.45f), new Vector3(0.9f, 0.7f, 0.6f), Art.M("Iron"));
            for (int k = 0; k < 3; k++) Art.Box(hkCart.transform, V(-7.7f, 8.6f, 0.86f + k * 0.13f), new Vector3(0.7f, 0.12f, 0.45f), Art.M(k == 1 ? "ClothRed" : "Linen"));

            if (loc == 0) BuildCappadocia(); else BuildPamukkale();
            BuildOutside();
        }

        void BuildCappadocia()
        {
            // Cappadocia around the inn
            int n = 0, tries = 0;
            while (n < 46 && tries < 3000)
            {
                tries++;
                float a = Random.Range(0, Mathf.PI * 2), r = Random.Range(17f, 95f);
                var p = new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r + 2f);
                if (Mathf.Abs(p.x) < 25f && p.z > -34f && p.z < 19f) continue; // the inn and its yard
                float s = r < 35f ? Random.Range(2.4f, 3.6f) : Random.Range(3.4f, 6.5f);
                Art.FairyChimney(world, p, s, n);
                if (Random.value < 0.4f) Art.FairyChimney(world, p + new Vector3(Random.Range(-3f, 3f), 0, Random.Range(-3f, 3f)), s * Random.Range(0.55f, 0.8f), n + 100);
                n++;
            }
            for (int i = 0; i < 24; i++)
            {
                var p = new Vector3(Random.Range(-40f, 40f), 0, Random.Range(-44f, 34f));
                if (Mathf.Abs(p.x) < 25f && p.z > -34f && p.z < 19f) continue;
                if (i % 3 == 0) Art.Nature("namaqualand_boulder_02", world, p, Random.Range(1.2f, 2.4f), Random.Range(0, 360f));
                else Art.Nature(i % 2 == 0 ? "shrub_01" : "shrub_02", world, p, Random.Range(0.9f, 1.6f), Random.Range(0, 360f));
            }
            // Erciyes, far behind
            var erc = new GameObject("erciyes").transform; erc.SetParent(world, false); erc.position = new Vector3(-70, 0, 210);
            Art.Cone(erc, Vector3.zero, 70f, 58f, Art.Tint("Flat", new Color(0.55f, 0.45f, 0.42f)), 40, 20f);
            Art.Cone(erc, new Vector3(0, 37f, 0), 25.3f, 21.2f, Art.Tint("Flat", new Color(0.97f, 0.96f, 0.98f)), 40, 20f);
            // balloons drifting over the valley
            string[] cm = { "ClothRed", "ClothTq", "Cloth", "ClothRed", "ClothTq", "Cloth", "ClothRed", "ClothTq" };
            for (int i = 0; i < 8; i++)
            {
                float a = Random.Range(0.1f, Mathf.PI - 0.1f), r = Random.Range(28f, 80f);
                var b = Art.Balloon(world, new Vector3(Mathf.Cos(a) * r, Random.Range(12f, 32f), Mathf.Sin(a) * r), cm[i], font, i == 0 ? "Mr. Anduv!" : (i == 3 ? "1923" : null));
                b.transform.localScale = Vector3.one * Random.Range(1f, 1.5f);
                skyBalloons.Add(b.transform);
            }
        }

        Room BuildRoom(int i)
        {
            int s = RoomS[i]; float zc = RoomZ[i];
            var r = new Room { i = i, s = s, zc = zc };
            r.furn = new GameObject("oda" + i); r.furn.transform.SetParent(world, false);
            var f = r.furn.transform;
            var rug = Rug(f, V(s * 4.6f, zc), 2.4f, 3.6f, i % 6, 90f);
            // bed with a carved headboard
            Art.Box(f, V(s * 7.55f, zc, 0.24f), new Vector3(2.5f, 0.42f, 1.6f), Art.M("Wood"));
            Art.Box(f, V(s * 8.85f, zc, 0.6f), new Vector3(0.18f, 1.2f, 1.72f), Art.M("Planks"));
            Art.Cyl(f, V(s * 8.85f, zc, 1.15f), 0.6f, 0.6f, 0.2f, Art.M("Wood"), 20, 1f, new Vector3(0, 0, 90));
            Art.Box(f, V(s * 7.6f, zc, 0.56f), new Vector3(2.35f, 0.22f, 1.45f), Art.M("Linen"));
            foreach (var dz in new[] { -0.36f, 0.36f }) Art.Box(f, V(s * 8.4f, zc + dz, 0.74f), new Vector3(0.38f, 0.18f, 0.6f), Art.M("Linen"));
            r.blanket = Art.Box(f, V(s * 7.05f, zc, 0.7f), new Vector3(1.5f, 0.12f, 1.55f), Art.M("Kilim" + ((i + 2) % 6)), default, 1.6f);
            // nightstand and lamp
            Art.Box(f, V(s * 8.6f, zc + 1.35f, 0.28f), new Vector3(0.55f, 0.55f, 0.5f), Art.M("Wood"));
            Art.Cyl(f, V(s * 8.6f, zc + 1.35f, 0.55f), 0.09f, 0.1f, 0.3f, Art.M("Brass"), 10);
            Art.Cone(f, V(s * 8.6f, zc + 1.35f, 0.82f), 0.24f, 0.28f, Art.M("Lamp"), 14);
            // sedir, plant, little table with a ceramic bowl
            Sedir(f, V(s * 4.6f, zc - 1.95f), 1.7f, false, i % 6);
            Plant(f, V(s * 2.65f, zc + 1.85f), false);
            Art.Box(f, V(s * 4.6f, zc + 2.0f, 0.23f), new Vector3(0.8f, 0.45f, 0.45f), Art.M("Planks"));
            Art.Cyl(f, V(s * 4.6f, zc + 2.0f, 0.45f), 0.13f, 0.1f, 0.14f, Art.Tint("Flat", new Color(0.17f, 0.43f, 0.56f)), 12);
            // deluxe: carved canopy bed, a fireplace niche and a brass tray table
            r.deluxe = new GameObject("lux"); r.deluxe.transform.SetParent(f, false);
            var lx = r.deluxe.transform;
            foreach (var px in new[] { 6.35f, 8.75f }) foreach (var pz in new[] { -0.8f, 0.8f }) Art.Box(lx, V(s * px, zc + pz, 1.1f), new Vector3(0.12f, 2.2f, 0.12f), Art.M("Wood"));
            Art.Box(lx, V(s * 7.55f, zc, 2.2f), new Vector3(2.6f, 0.08f, 1.8f), Art.M("ClothRed"));
            Art.Box(lx, V(s * 7.55f, zc, 2.27f), new Vector3(2.7f, 0.08f, 1.9f), Art.M("Gold"));
            Art.Box(lx, V(s * 8.9f, zc - 1.75f, 0.6f), new Vector3(0.4f, 1.2f, 0.9f), Art.M("WallCap"));
            Art.Box(lx, V(s * 8.75f, zc - 1.75f, 0.35f), new Vector3(0.2f, 0.5f, 0.55f), Art.Tint("Flat", new Color(0.1f, 0.06f, 0.04f)));
            Fx.Fire(lx, V(s * 8.68f, zc - 1.75f, 0.2f));
            Art.Cyl(lx, V(s * 3.4f, zc + 0.2f, 0), 0.05f, 0.05f, 0.45f, Art.M("Wood"), 8);
            Art.Cyl(lx, V(s * 3.4f, zc + 0.2f, 0.45f), 0.45f, 0.45f, 0.04f, Art.M("Brass"), 20);
            r.deluxe.SetActive(false);
            // the mess a guest leaves behind
            r.mess = new GameObject("daginik"); r.mess.transform.SetParent(f, false);
            for (int k = 0; k < 5; k++) { var b = Art.Ball(r.mess.transform, V(s * Random.Range(6.6f, 8f), zc + Random.Range(-0.6f, 0.6f), 0.74f), 0.26f, Art.M("Linen")); b.transform.localScale = new Vector3(1, 0.45f, 0.8f); }
            Color[] tc = { new Color(0.75f, 0.22f, 0.17f), new Color(0.16f, 0.5f, 0.73f), new Color(0.95f, 0.77f, 0.06f), new Color(0.5f, 0.55f, 0.55f) };
            for (int k = 0; k < 4; k++) Art.Box(r.mess.transform, V(s * Random.Range(3f, 6f), zc + Random.Range(-1.3f, 1.3f), 0.05f), new Vector3(0.16f, 0.1f, 0.12f), Art.Tint("Flat", tc[k]), new Vector3(0, Random.Range(0, 180f), 0));
            var spot = Art.Part(r.mess.transform, Art.Cached("glowq", () => MeshGen.Quad(1f, 1f)), Art.Tint("FxAlpha", new Color(0.45f, 0.38f, 0.3f, 0.45f)), V(s * 5f, zc + 0.4f, 0.02f), default, false);
            spot.transform.localScale = new Vector3(1.2f, 1, 1.2f);
            r.mess.SetActive(false);
            // locked look: dusty floor and crates
            r.locked = new GameObject("kilitli"); r.locked.transform.SetParent(world, false);
            var cov = Art.Part(r.locked.transform, MeshGen.Quad(7.1f, 4.8f), Art.Tint("FxAlpha", new Color(0.3f, 0.22f, 0.16f, 0.6f)), V(s * 5.6f, zc, 0.03f), default, false);
            for (int k = 0; k < 3; k++) Art.Nature("wooden_crate_01", r.locked.transform, V(s * Random.Range(3.2f, 8f), zc + Random.Range(-1.6f, 1.6f)), Random.Range(0.6f, 0.9f), Random.Range(0, 360f));
            r.bed = new Box2 { x0 = s > 0 ? 6.25f : -8.95f, x1 = s > 0 ? 8.95f : -6.25f, z0 = -(zc + 0.85f), z1 = -(zc - 0.85f), id = "bed" + i };
            return r;
        }

        // Outside the gate: breakfast terrace, hamam and a kilim stall in the stone yard.
        void BuildOutside()
        {
            Art.Part(world, MeshGen.Quad(36f, 18f, 3f), Art.M("Court"), V(0, 19f, 0.002f), default, false);
            Art.Part(world, MeshGen.Quad(4.6f, 12f, 3f), Art.M("Court"), V(0, 34f, 0.002f), default, false);
            // low yard wall around the outer court
            Wall(-18.2f, 10f, -18.2f, 28f, 0.55f); Wall(18.2f, 10f, 18.2f, 28f, 0.55f);
            Wall(-18.2f, 28f, -2.3f, 28f, 0.55f); Wall(2.3f, 28f, 18.2f, 28f, 0.55f);
            Wall(-18.2f, 10f, -9.5f, 10f, 0.55f); Wall(9.5f, 10f, 18.2f, 10f, 0.55f);
            for (int i = 0; i < 6; i++) Lantern(world, V(i < 3 ? -18.2f : 18.2f, 13f + (i % 3) * 6f, 0.7f), 0.9f);
            Plant(world, V(-2.9f, 27.4f), true); Plant(world, V(2.9f, 27.4f), true);

            // breakfast terrace: wooden deck, kitchen counter, four tables with cushions
            kahGo = new GameObject("kahvalti"); kahGo.transform.SetParent(world, false); var k = kahGo.transform;
            Art.Part(k, MeshGen.Quad(9f, 10f, 2f), Art.M("Planks"), V(-8.4f, 18.6f, 0.02f), default, false);
            Art.Box(k, V(-12.2f, 13.9f, 0.48f), new Vector3(3.2f, 0.95f, 1.0f), Art.M("Wood"));
            Art.Box(k, V(-12.2f, 13.9f, 0.98f), new Vector3(3.3f, 0.07f, 1.1f), Art.M("Marble"));
            for (int i = 0; i < 4; i++)
            {
                var pl = new GameObject("tabak").transform; pl.SetParent(k, false); pl.position = V(-13.3f + i * 0.7f, 13.9f, 1.02f);
                Art.Cyl(pl, Vector3.zero, 0.22f, 0.2f, 0.03f, Art.M("Marble"), 18);
                Art.Ball(pl, new Vector3(-0.08f, 0.05f, 0.05f), 0.05f, Art.Tint("Flat", new Color(0.85f, 0.15f, 0.1f)));
                Art.Ball(pl, new Vector3(0.08f, 0.05f, 0.05f), 0.045f, Art.Tint("Flat", new Color(0.35f, 0.62f, 0.25f)));
                Art.Box(pl, new Vector3(0, 0.05f, -0.07f), new Vector3(0.14f, 0.05f, 0.09f), Art.Tint("Flat", new Color(0.98f, 0.96f, 0.86f)));
            }
            Art.Cyl(k, V(-13.6f, 13.9f, 1.02f), 0.16f, 0.14f, 0.3f, Art.M("Copper"), 14);
            Col(-13.85f, -10.55f, 13.4f, 14.4f, "kah");
            foreach (var t in Tables)
            {
                Art.Cyl(k, V(t.x, t.y), 0.08f, 0.08f, 0.7f, Art.M("Wood"), 8);
                Art.Cyl(k, V(t.x, t.y, 0.7f), 0.7f, 0.7f, 0.06f, Art.M("Wood"), 22);
                Art.Cyl(k, V(t.x, t.y, 0.76f), 0.62f, 0.62f, 0.01f, Art.M("Linen"), 22);
                Art.Box(k, V(t.x + 1.05f, t.y, 0.18f), new Vector3(0.6f, 0.35f, 0.6f), Art.M("ClothRed"));
                Col(t.x - 0.7f, t.x + 0.7f, t.y - 0.7f, t.y + 0.7f, "kah");
            }
            for (int i = 0; i < 3; i++) Lantern(k, V(-12.5f + i * 3.6f, 22.9f, 0), 1.2f);

            hamGo = new GameObject("hamam"); hamGo.transform.SetParent(world, false); var h = hamGo.transform;
            Col(6.5f, 14.5f, 15.5f, 23.5f, "ham");
            kilGo = new GameObject("kilimci"); kilGo.transform.SetParent(world, false); var kl = kilGo.transform;
            Col(-6.6f, -3.8f, 11.3f, 12.4f, "kil");
            if (loc == 1) { BuildThermalPool(h); BuildTowelShop(kl); return; }
            // hamam: stone bath house with domes and steam
            Art.Box(h, V(10.5f, 19.5f, 1.3f), new Vector3(8f, 2.6f, 8f), Art.M(WallMat), default, 1.6f);
            Art.Box(h, V(10.5f, 19.5f, 2.65f), new Vector3(8.2f, 0.12f, 8.2f), Art.M("WallCap"));
            var dome = new[] { new Vector2(0.001f, 0), new Vector2(2.4f, 0), new Vector2(2.3f, 0.6f), new Vector2(1.95f, 1.3f), new Vector2(1.35f, 1.85f), new Vector2(0.6f, 2.15f), new Vector2(0.001f, 2.2f) };
            Art.Part(h, Art.Cached("kubbe", () => MeshGen.Lathe(dome, 28, 1.2f)), Art.M("Marble"), V(10.5f, 19.5f, 2.7f));
            var small = Art.Part(h, Art.Cached("kubbe", () => MeshGen.Lathe(dome, 28, 1.2f)), Art.M("Marble"), V(7.6f, 22.6f, 2.7f)); small.transform.localScale = Vector3.one * 0.45f;
            var small2 = Art.Part(h, Art.Cached("kubbe", () => MeshGen.Lathe(dome, 28, 1.2f)), Art.M("Marble"), V(13.4f, 22.6f, 2.7f)); small2.transform.localScale = Vector3.one * 0.45f;
            Art.Cyl(h, V(10.5f, 19.5f, 4.9f), 0.06f, 0.02f, 0.5f, Art.M("Gold"), 8);
            for (int i = 0; i < 5; i++) Art.Ball(h, V(9.3f + i * 0.6f, 19.5f, 4.2f), 0.08f, Art.M("Glass"));
            Art.Box(h, V(10.5f, 15.45f, 1.0f), new Vector3(1.4f, 2.0f, 0.12f), Art.Tint("Flat", new Color(0.3f, 0.18f, 0.1f)));
            Art.Cyl(h, V(10.5f, 15.45f, 2.0f), 0.7f, 0.7f, 0.14f, Art.M("WallCap"), 18, 1f, new Vector3(90, 0, 0));
            Fx.Smoke(h, V(10.5f, 19.5f, 4.9f)); Fx.Smoke(h, V(7.6f, 22.6f, 3.7f)); Fx.Smoke(h, V(13.4f, 22.6f, 3.7f));

            // kilim stall under a striped awning
            Art.Box(kl, V(-5.2f, 11.9f, 0.45f), new Vector3(2.8f, 0.9f, 1.0f), Art.M("Wood"));
            for (int i = 0; i < 4; i++) Art.Cyl(kl, V(-6.3f + i * 0.72f, 11.9f, 1.05f), 0.2f, 0.2f, 0.9f, Art.M("Kilim" + i), 14, 1f, new Vector3(90, 0, 0));
            foreach (var x in new[] { -6.6f, -3.8f }) Art.Box(kl, V(x, 11.3f, 1.1f), new Vector3(0.1f, 2.2f, 0.1f), Art.M("Wood"));
            Art.Box(kl, V(-5.2f, 11.3f, 2.25f), new Vector3(3.2f, 0.08f, 1.5f), Art.M("ClothTq"), new Vector3(-12, 0, 0));
            Art.Box(kl, V(-5.2f, 11.25f, 1.5f), new Vector3(2.4f, 1.0f, 0.04f), Art.M("Kilim5"));
        }

        void Launch()
        {
            if (launches.Count > 5) return;
            if (loc == 1)
            {
                // a paraglider takes off from the travertine ridge behind the inn and glides down
                var pg = Paraglider(world, new Vector3(Random.Range(-20f, 20f), 22f, 60f), Random.value < 0.5f ? "ClothRed" : "ClothYel");
                launches.Add(pg.transform); return;
            }
            string[] cm = { "ClothRed", "ClothTq", "Cloth" };
            var b = Art.Balloon(world, new Vector3(Random.Range(12f, 15f), 0.5f, Random.Range(-4f, 6f)), cm[Random.Range(0, 3)], font, null);
            b.transform.localScale = Vector3.one * 0.85f;
            launches.Add(b.transform);
        }

        // a paraglider: curved ram-air wing of cells, suspension lines, a pilot in a harness
        GameObject Paraglider(Transform p, Vector3 pos, string mat)
        {
            var g = new GameObject("yamac"); g.transform.SetParent(p, false); g.transform.position = pos;
            int cells = 9;
            for (int i = 0; i < cells; i++)
            {
                float t = (i - (cells - 1) / 2f) / ((cells - 1) / 2f); // -1..1
                float ang = t * 38f;
                var pos2 = new Vector3(Mathf.Sin(ang * Mathf.Deg2Rad) * 3.2f, Mathf.Cos(ang * Mathf.Deg2Rad) * 3.2f - 0.2f, 0);
                Art.Box(g.transform, pos2, new Vector3(0.78f, 0.16f, 1.5f), Art.M(i % 3 == 1 ? "Cloth" : mat), new Vector3(0, 0, -ang), 1f);
            }
            for (int s = -1; s <= 1; s += 2)
            {
                var a = new Vector3(s * 1.6f, 2.6f, 0); var b = new Vector3(0, 0.3f, 0);
                var l = Art.Cyl(g.transform, (a + b) / 2f, 0.012f, 0.012f, (a - b).magnitude, Art.M("Iron"), 4);
                l.transform.localPosition = b; l.transform.localRotation = Quaternion.FromToRotation(Vector3.up, a - b);
            }
            Art.Box(g.transform, new Vector3(0, 0.05f, 0), new Vector3(0.45f, 0.5f, 0.55f), Art.M("ClothBlue"));
            Art.Ball(g.transform, new Vector3(0, 0.42f, 0.05f), 0.16f, Art.M("ClothRed"));
            return g;
        }

        // Pamukkale: white travertine terraces with turquoise pools on the hill behind the inn,
        // Hierapolis columns on both sides, paragliders above
        void BuildPamukkale()
        {
            var pool = Art.M("Pool"); var trav = Art.M("Travertine");
            for (int row = 0; row < 8; row++)
            {
                float z = 26f + row * 7f, top = 0.9f + row * 1.7f;
                float x = -70f + Random.Range(0f, 6f);
                while (x < 70f)
                {
                    float w = Random.Range(8f, 14f);
                    var c = new Vector3(x + w / 2f, top / 2f, z + Random.Range(-1.2f, 1.2f));
                    Art.Box(world, c, new Vector3(w, top, 7.2f), trav, default, 4f);
                    // curved lip drips over the edge
                    Art.Cyl(world, new Vector3(c.x, top - 0.25f, c.z - 3.6f), 0.35f, 0.35f, w * 0.98f, trav, 10, 2f, new Vector3(0, 0, 90));
                    var wq = Art.Part(world, MeshGen.Quad(w - 0.9f, 6.0f, 3f), pool, new Vector3(c.x, top + 0.02f, c.z + 0.2f), default, false);
                    x += w + Random.Range(0.3f, 1.2f);
                }
            }
            // Hierapolis: colonnades of the ancient city on both flanks
            foreach (int side in new[] { -1, 1 })
                for (int i = 0; i < 9; i++)
                {
                    var p = new Vector3(side * (32f + (i % 3) * 7f), 0, -20f + i * 6.5f);
                    float h = (i % 4 == 2) ? Random.Range(1.4f, 2.8f) : 5.2f;
                    Art.Box(world, p + Vector3.up * 0.3f, new Vector3(1.4f, 0.6f, 1.4f), Art.M("Marble"));
                    Art.Cyl(world, p + Vector3.up * 0.6f, 0.45f, 0.4f, h, Art.M("Marble"), 14, 2f);
                    if (h > 5f) Art.Box(world, p + Vector3.up * (0.6f + h + 0.2f), new Vector3(1.2f, 0.4f, 1.2f), Art.M("Marble"));
                    if (i % 3 == 0 && h > 5f) Art.Box(world, p + new Vector3(0, 0.6f + h + 0.6f, 3.25f), new Vector3(1.0f, 0.5f, 7.4f), Art.M("Marble"));
                }
            for (int i = 0; i < 26; i++)
            {
                var p = new Vector3(Random.Range(-55f, 55f), 0, Random.Range(-50f, 22f));
                if (Mathf.Abs(p.x) < 25f && p.z > -34f && p.z < 19f) continue;
                if (i % 2 == 0) Art.Part(world, Art.Cached("cypress", () => MeshGen.Conifer(8f, 1.4f, 31)), Art.M("NeedlesDark"), p).transform.localScale = new Vector3(0.5f, Random.Range(0.6f, 0.9f), 0.5f);
                else Art.Nature("shrub_01", world, p, Random.Range(1f, 1.6f), Random.Range(0, 360f));
            }
            // Çökelez ridge on the horizon
            var ridgeM = Art.Tint("Flat", new Color(0.62f, 0.66f, 0.6f));
            for (int i = 0; i < 9; i++) { var r = Art.Ball(world, new Vector3(-160f + i * 40f, 0, 230f + Random.Range(-20f, 20f)), 1f, ridgeM); r.transform.localScale = new Vector3(Random.Range(40f, 70f), Random.Range(18f, 34f), 30f); }
            string[] cm = { "ClothRed", "ClothYel", "ClothBlue", "ClothRed", "ClothTq", "ClothYel" };
            for (int i = 0; i < 6; i++) skyBalloons.Add(Paraglider(world, new Vector3(0, 30f, 80f), cm[i]).transform);
        }

        // Cleopatra's pool style: warm turquoise water with fallen column drums, columns and steam
        void BuildThermalPool(Transform h)
        {
            Art.Box(h, V(10.5f, 19.5f, 0.3f), new Vector3(8f, 0.6f, 8f), Art.M("Marble"));
            Art.Part(h, MeshGen.Quad(7.2f, 7.2f, 3f), Art.M("Pool"), V(10.5f, 19.5f, 0.62f), default, false);
            for (int i = 0; i < 4; i++)
            {
                var d = Art.Cyl(h, V(8.4f + i * 1.3f, 18f + (i % 2) * 2.6f, 0.45f), 0.38f, 0.38f, 1.4f, Art.M("Marble"), 14);
                d.transform.localRotation = Quaternion.Euler(0, i * 40f, 90);
            }
            foreach (var c in new[] { new Vector2(6.8f, 15.8f), new Vector2(14.2f, 15.8f), new Vector2(6.8f, 23.2f), new Vector2(14.2f, 23.2f) })
            {
                Art.Cyl(h, V(c.x, c.y, 0.6f), 0.32f, 0.28f, 3.2f, Art.M("Marble"), 14);
                Art.Box(h, V(c.x, c.y, 3.9f), new Vector3(0.8f, 0.3f, 0.8f), Art.M("Marble"));
            }
            Art.Box(h, V(10.5f, 15.8f, 4.2f), new Vector3(7.8f, 0.4f, 0.7f), Art.M("Marble"));
            Art.Box(h, V(10.5f, 15.3f, 0.5f), new Vector3(1.6f, 1.0f, 0.6f), Art.M("Wood"));
            Fx.Smoke(h, V(9.5f, 19f, 0.8f)); Fx.Smoke(h, V(12f, 20.5f, 0.8f));
        }

        // Denizli towels: folded stacks and hung bath towels under a blue awning
        void BuildTowelShop(Transform kl)
        {
            Art.Box(kl, V(-5.2f, 11.9f, 0.45f), new Vector3(2.8f, 0.9f, 1.0f), Art.M("Wood"));
            string[] m = { "Linen", "ClothBlue", "ClothTq", "ClothYel", "ClothRed" };
            for (int i = 0; i < 5; i++) for (int j = 0; j < 4; j++)
                Art.Box(kl, V(-6.3f + i * 0.55f, 11.9f, 0.95f + j * 0.12f), new Vector3(0.48f, 0.11f, 0.6f), Art.M(m[(i + j) % m.Length]), default, 0.8f);
            foreach (var x in new[] { -6.6f, -3.8f }) Art.Box(kl, V(x, 11.3f, 1.1f), new Vector3(0.1f, 2.2f, 0.1f), Art.M("Wood"));
            Art.Box(kl, V(-5.2f, 11.3f, 2.25f), new Vector3(3.2f, 0.08f, 1.5f), Art.M("ClothBlue"), new Vector3(-12, 0, 0));
            for (int i = 0; i < 4; i++) Art.Box(kl, V(-6.1f + i * 0.6f, 11.25f, 1.55f), new Vector3(0.5f, 0.9f, 0.03f), Art.M(m[i + 1]));
        }

        void UpdateSky(float dt)
        {
            if (loc == 1)
            {
                // paragliders circle in the thermals over the terraces
                for (int i = 0; i < skyBalloons.Count; i++)
                {
                    var b = skyBalloons[i]; float a = time * 0.12f + i * 1.3f, r = 22f + i * 6f;
                    var c = new Vector3(Mathf.Sin(i * 2.1f) * 30f, 26f + i * 2.5f + Mathf.Sin(time * 0.3f + i) * 2f, 70f + i * 8f);
                    var np = c + new Vector3(Mathf.Cos(a) * r, 0, Mathf.Sin(a) * r * 0.6f);
                    var dir = np - b.position; if (dir.sqrMagnitude > 1e-5f) b.rotation = Quaternion.Slerp(b.rotation, Quaternion.LookRotation(new Vector3(dir.x, 0, dir.z)) * Quaternion.Euler(0, 0, 14f), dt * 2f);
                    b.position = np;
                }
                for (int i = launches.Count - 1; i >= 0; i--)
                {
                    var b = launches[i]; b.position += new Vector3(Mathf.Sin(time * 0.3f + i) * 1.2f, -0.55f, -4.2f) * dt;
                    b.rotation = Quaternion.LookRotation(Vector3.back) * Quaternion.Euler(0, 0, Mathf.Sin(time + i) * 10f);
                    if (b.position.y < 1.5f || b.position.z < -60f) { Destroy(b.gameObject); launches.RemoveAt(i); }
                }
                return;
            }
            foreach (var b in skyBalloons)
            {
                b.position += new Vector3(0.5f, Mathf.Sin(time * 0.4f + b.position.x) * 0.15f, 0.15f) * dt;
                if (b.position.x > 110) b.position -= new Vector3(220, 0, 40);
            }
            for (int i = launches.Count - 1; i >= 0; i--)
            {
                var b = launches[i]; b.position += new Vector3(0.45f, 1.6f, 0.35f) * dt;
                if (b.position.y > 60) { Destroy(b.gameObject); launches.RemoveAt(i); }
            }
        }
    }
}
