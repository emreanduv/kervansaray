using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

namespace Kervansaray
{
    [System.Serializable]
    public class SaveData
    {
        public int v = 1; public string mode = "free";
        public float money, xp; public int served, carry;
        public float[] paid = new float[18];
        public int upSpeed, upCap, upPrice, carryKind; public bool done;
        public float pileDesk, pileBal, pileKah, pileHam, pileKil;
    }

    public class Guest
    {
        public Unit u; public string state = "queue"; public readonly List<Vector3> path = new List<Vector3>();
        public Game.Room room; public float wait, stay, t, teaAt = -1, speed = 2.6f, bubT = -1; public bool tea, teaDone; public readonly List<string> stops = new List<string>(); public int table = -1;
        public GameObject bub, suitcase; public string bubType;
    }

    // Language -> menu (Free / Career / Settings) -> run the inn: check guests in, collect payments,
    // clean rooms, serve tea, sell balloon tours, unlock rooms and staff.
    public partial class Game : MonoBehaviour
    {
        public static string Lang = "tr";
        static string L(string tr, string en) => Lang == "tr" ? tr : en;
        static string Fmt(float n)
        {
            long v = (long)Mathf.Floor(n); bool neg = v < 0; if (neg) v = -v;
            string d = v.ToString(), sep = Lang == "tr" ? "." : ",", o = "";
            for (int i = 0; i < d.Length; i++) { if (i > 0 && (d.Length - i) % 3 == 0) o += sep; o += d[i]; }
            return (neg ? "-" : "") + o + " TL";
        }

        // ---------- scene ----------
        Camera cam; Font font; Transform world, dyn; float time;
        string state = "lang"; SaveData S; bool camInit; Vector3 camPos;

        // ---------- unlocks ----------
        static readonly string[] UId = { "r1", "tea", "r2", "hk", "r3", "bal", "r4", "rec", "r5", "kah", "d0", "ham", "d1", "kil", "d2", "d3", "d4", "d5" };
        const int BaseUnlocks = 9;
        static readonly int[] UCost = { 6000, 9000, 14000, 20000, 26000, 34000, 42000, 52000, 64000, 80000, 60000, 95000, 70000, 110000, 80000, 90000, 100000, 110000 };
        static readonly Vector2[] UPos = { new Vector2(5.4f, -2.6f), new Vector2(-7.0f, 2.6f), new Vector2(-5.4f, -7.5f), new Vector2(-6.2f, 7.7f), new Vector2(5.4f, -7.5f), new Vector2(6.8f, 2.6f), new Vector2(-5.4f, -12.4f), new Vector2(-3.6f, 0.9f), new Vector2(5.4f, -12.4f),
            new Vector2(-8.4f, 18.8f), new Vector2(-5.4f, -2.6f), new Vector2(10.5f, 13.6f), new Vector2(5.4f, -2.6f), new Vector2(-5.2f, 14.2f), new Vector2(-5.4f, -7.5f), new Vector2(5.4f, -7.5f), new Vector2(-5.4f, -12.4f), new Vector2(5.4f, -12.4f) };
        bool Open(string id) { int i = System.Array.IndexOf(UId, id); return S != null && i >= 0 && S.paid[i] >= UCost[i]; }
        string ULabel(int i)
        {
            string id = UId[i];
            if (id[0] == 'r' && id != "rec") return L("Oda ", "Room ") + (int.Parse(id.Substring(1)) + 1);
            if (id[0] == 'd') return L("Oda ", "Room ") + (int.Parse(id.Substring(1)) + 1) + L(" Suit", " Suite");
            switch (id) { case "tea": return L("Çay Ocağı", "Tea Corner"); case "hk": return L("Kat Görevlisi", "Housekeeper"); case "bal": return loc == 1 ? L("Yamaç Paraşütü Masası", "Paragliding Desk") : L("Balon Turu Masası", "Balloon Tour Desk"); case "rec": return L("Resepsiyonist", "Receptionist"); case "kah": return L("Kahvaltı Terası", "Breakfast Terrace"); case "ham": return loc == 1 ? L("Termal Havuz", "Thermal Pool") : L("Hamam", "Turkish Bath"); case "kil": return loc == 1 ? L("Havlu Dükkânı", "Towel Shop") : L("Kilim Dükkânı", "Kilim Shop"); }
            return id;
        }

        // ---------- economy (2026 Cappadocia prices) ----------
        // 2026 prices: Cappadocia cave inn vs. a Pamukkale thermal hotel (paragliding commission, antique-pool entry, Denizli towels)
        float RoomBase => loc == 1 ? 3900 : 4800; float BalCom => loc == 1 ? 1100 : 1440; float HamPrice => loc == 1 ? 1000 : 1200; float KilPrice => loc == 1 ? 600 : 900;
        const float TeaTip = 250, KahPrice = 750; const int GoalGuests = 60;
        static int LocOf(string m) => m == "freep" || m == "career2" ? 1 : 0;
        static bool IsCareer(string m) => m != null && m.StartsWith("career");
        static string PlaceName(int l) => l == 1 ? L("Pamukkale, Denizli", "Pamukkale, Denizli") : L("Göreme, Kapadokya", "Göreme, Cappadocia");
        static readonly int[] UpMax = { 5, 5, 8 }; static readonly float[] UpBase = { 3000, 2500, 7000 }, UpMul = { 1.85f, 1.75f, 1.7f };
        int UpLv(int k) => k == 0 ? S.upSpeed : k == 1 ? S.upCap : S.upPrice;
        float UpCost(int k) => Mathf.Round(UpBase[k] * Mathf.Pow(UpMul[k], UpLv(k)) / 100f) * 100f;
        float RoomPrice => Mathf.Round(RoomBase * (1 + 0.12f * S.upPrice) / 50f) * 50f;
        int Capacity => 2 + S.upCap;
        float PSpeed => 4.3f + 0.55f * S.upSpeed;
        static int LevelOf(float xp) => 1 + Mathf.FloorToInt(Mathf.Sqrt(xp / 30f));

        // ---------- dynamic ----------
        Unit player, recU, hkU; Transform tray; readonly List<GameObject> trayGlasses = new List<GameObject>();
        readonly List<Guest> guests = new List<Guest>(), queue = new List<Guest>();
        float spawnT, checkProg, teaT, payFx, saveT;
        class Pile { public Vector3 pos; public float amount; public GameObject root; public readonly List<GameObject> bills = new List<GameObject>(); }
        Pile pileDesk, pileBal, pileKah, pileHam, pileKil; Pile[] AllPiles => new[] { pileDesk, pileBal, pileKah, pileHam, pileKil };
        readonly List<GameObject> trayPlates = new List<GameObject>(); readonly Guest[] tableGuest = new Guest[4];
        class PadV { public int i; public GameObject go; public Transform fill; public Text label, cost; public int last = -1; }
        readonly List<PadV> pads = new List<PadV>();
        class Fly { public GameObject go; public Vector3 a; public Transform to; public float t; }
        readonly List<Fly> flies = new List<Fly>();
        class Pop { public Transform t; public float k; }
        readonly List<Pop> pops = new List<Pop>();
        string hkState = "idle"; Room hkTarget; readonly List<Vector3> hkPath = new List<Vector3>(); float hkT;
        GameObject deskZone, teaZone, kahZone;

        // ---------- input ----------
        bool joyOn; int joyId = -99; Vector2 joyO, joyD; float zoom = 0.82f, pinch0;

        void Start()
        {
            Application.targetFrameRate = 60;
            Screen.sleepTimeout = SleepTimeout.NeverSleep;
            font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            BuildCamera();
            gameObject.AddComponent<Sfx>();
            Fx.Init();
            SetLocation(0);
            BuildDynamic();
            BuildUI();
            Sfx.I.LoadPrefs();
            ShowState(MenuState());
            Show(langPanel); state = "lang";
        }

        void BuildCamera()
        {
            var go = new GameObject("Main Camera"); go.tag = "MainCamera";
            cam = go.AddComponent<Camera>(); cam.fieldOfView = 40f; cam.nearClipPlane = 0.3f; cam.farClipPlane = 500f;
            cam.clearFlags = CameraClearFlags.Skybox;
            var ucd = cam.GetUniversalAdditionalCameraData(); ucd.renderPostProcessing = true; ucd.antialiasing = AntialiasingMode.SubpixelMorphologicalAntiAliasing;
            go.AddComponent<AudioListener>();
            var sun = new GameObject("Sun").AddComponent<Light>();
            sun.type = LightType.Directional; sun.color = new Color(1f, 0.84f, 0.66f); sun.intensity = 1.7f;
            sun.shadows = LightShadows.Soft; sun.shadowStrength = 0.8f; sun.shadowBias = 0.04f; sun.shadowNormalBias = 0.3f;
            sun.transform.rotation = Quaternion.Euler(48f, 28f, 0f);
            RenderSettings.sun = sun;
            var sky = Resources.Load<Material>("Mats/Sky"); if (sky != null) RenderSettings.skybox = sky;
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.9f, 0.86f, 0.9f);
            RenderSettings.ambientEquatorColor = new Color(0.85f, 0.72f, 0.6f);
            RenderSettings.ambientGroundColor = new Color(0.4f, 0.3f, 0.22f);
            RenderSettings.fog = true; RenderSettings.fogMode = FogMode.Linear; RenderSettings.fogStartDistance = 70f; RenderSettings.fogEndDistance = 260f;
            RenderSettings.fogColor = new Color(0.93f, 0.78f, 0.64f);
            var vgo = new GameObject("Volume"); var volume = vgo.AddComponent<Volume>(); volume.isGlobal = true;
            var prof = Resources.Load<VolumeProfile>("Look"); if (prof != null) volume.profile = prof;
        }

        Unit SpawnUnit(string look, Vector3 pos, float scale)
        {
            var go = new GameObject(look); go.transform.SetParent(dyn, false); go.transform.position = pos;
            var u = go.AddComponent<Unit>(); u.Setup(look, scale * 1.12f, false, false); return u;
        }

        static void SetBool(Unit u, string p, bool v) { if (u != null && u.anim != null && u.anim.runtimeAnimatorController != null) u.anim.SetBool(p, v); }

        void BuildDynamic()
        {
            dyn = new GameObject("Dynamic").transform;
            player = SpawnUnit("hanci", V(0, 1.2f), 1f); player.yaw = 0f;
            Art.Glow(player.transform, new Color(1f, 0.78f, 0.35f, 0.5f), 1.8f);
            tray = new GameObject("tepsi").transform; tray.SetParent(player.transform, false); tray.localPosition = new Vector3(0, 1.05f, 0.42f);
            Art.Cyl(tray, Vector3.zero, 0.34f, 0.34f, 0.03f, Art.M("Brass"), 24);
            for (int k = 0; k < 7; k++) { float a = k * Mathf.PI * 2f / 7f; trayGlasses.Add(TeaGlass(tray, k == 0 ? new Vector3(0, 0.03f, 0) : new Vector3(Mathf.Cos(a) * 0.2f, 0.03f, Mathf.Sin(a) * 0.2f), 1.2f)); }
            for (int k = 0; k < 7; k++)
            {
                var pl = new GameObject("tabak"); pl.transform.SetParent(tray, false); pl.transform.localPosition = new Vector3(0, 0.03f + k * 0.045f, 0);
                Art.Cyl(pl.transform, Vector3.zero, 0.2f, 0.18f, 0.03f, Art.M("Marble"), 16);
                Art.Ball(pl.transform, new Vector3(-0.07f, 0.04f, 0.04f), 0.045f, Art.Tint("Flat", new Color(0.85f, 0.15f, 0.1f)));
                Art.Ball(pl.transform, new Vector3(0.07f, 0.04f, 0.03f), 0.04f, Art.Tint("Flat", new Color(0.35f, 0.62f, 0.25f)));
                trayPlates.Add(pl);
            }
            tray.gameObject.SetActive(false);
            recU = SpawnUnit("resepsiyon", V(-1.25f, 1.15f), 0.97f); recU.yaw = 180f;
            hkU = SpawnUnit("katgorevlisi", V(-7f, 7.8f), 0.97f); hkU.yaw = 180f;
            pileDesk = MakePile(V(3.05f, 1.1f)); pileBal = MakePile(V(7.05f, 0.85f));
            pileKah = MakePile(V(-9.2f, 13.4f)); pileHam = MakePile(V(13.0f, 14.6f)); pileKil = MakePile(V(-7.4f, 13.2f));
            deskZone = Zone(V(0, 1.15f), 1.7f, new Color(0.25f, 0.85f, 0.55f, 0.35f));
            teaZone = Zone(V(-7.3f, 2.6f), 1.5f, new Color(0.95f, 0.7f, 0.25f, 0.4f));
            kahZone = Zone(V(-12.2f, 15.1f), 1.6f, new Color(0.95f, 0.7f, 0.25f, 0.4f));
            Zone(V(3.05f, 1.1f), 1.6f, new Color(0.5f, 0.8f, 0.65f, 0.3f));
            for (int i = 0; i < UId.Length; i++) pads.Add(MakePad(i));
        }

        GameObject Zone(Vector3 p, float size, Color c)
        {
            var g = Art.Part(dyn, Art.Cached("padq", () => MeshGen.Quad(1f, 1f)), Art.Tint("Pad", c), p + Vector3.up * 0.03f, default, false);
            g.transform.localScale = new Vector3(size, 1, size); return g;
        }

        Pile MakePile(Vector3 pos)
        {
            var p = new Pile { pos = pos }; p.root = new GameObject("deste"); p.root.transform.SetParent(dyn, false); p.root.transform.position = pos;
            for (int i = 0; i < 40; i++)
            {
                int c = i % 4;
                var b = Art.Box(p.root.transform, new Vector3((c % 2) * 0.56f - 0.28f, 0.04f + (i / 4) * 0.075f, (c / 2) * 0.31f - 0.155f), new Vector3(0.5f, 0.07f, 0.27f), Art.M("Bill"), new Vector3(0, Random.Range(-5f, 5f), 0), 0.5f);
                b.SetActive(false); p.bills.Add(b);
            }
            return p;
        }
        void PileVis(Pile p) { int n = Mathf.Min(40, Mathf.CeilToInt(p.amount / 700f)); for (int i = 0; i < p.bills.Count; i++) p.bills[i].SetActive(i < n); }

        PadV MakePad(int i)
        {
            var p = new PadV { i = i };
            p.go = new GameObject("pad" + i); p.go.transform.SetParent(dyn, false); p.go.transform.position = V(UPos[i].x, UPos[i].y, 0.05f);
            Art.Part(p.go.transform, Art.Cached("padb", () => MeshGen.Quad(2.4f, 2.4f)), Art.M("Pad"), Vector3.zero, default, false);
            p.fill = new GameObject("fill").transform; p.fill.SetParent(p.go.transform, false); p.fill.localPosition = new Vector3(0, 0.01f, -1.1f);
            Art.Part(p.fill, Art.Cached("padf3", () => { var m = MeshGen.Quad(2.2f, 2.2f); var v = m.vertices; for (int k = 0; k < v.Length; k++) v[k].z += 1.1f; m.vertices = v; m.RecalculateBounds(); return m; }), Art.M("PadFill"), Vector3.zero, default, false);
            p.fill.localScale = new Vector3(1, 1, 0.001f);
            p.cost = Art.WorldText(p.go.transform, "", new Vector3(0, 0.03f, -0.15f), Quaternion.Euler(90, 0, 0), 0.9f, new Color(1f, 0.86f, 0.4f), font);
            p.label = Art.WorldText(p.go.transform, "", new Vector3(0, 0.03f, 0.62f), Quaternion.Euler(90, 0, 0), 0.6f, Color.white, font);
            p.go.SetActive(false);
            return p;
        }

        // ================= session =================
        void ShowState(SaveData s)
        {
            S = s;
            foreach (var g in guests) { if (g.bub != null) Destroy(g.bub); Destroy(g.u.gameObject); }
            guests.Clear(); queue.Clear(); checkProg = 0;
            foreach (var r in rooms) { r.reserved = null; r.dirty = false; r.prog = 0; r.hkLock = false; }
            pileDesk.amount = S.pileDesk; pileBal.amount = S.pileBal; pileKah.amount = S.pileKah; pileHam.amount = S.pileHam; pileKil.amount = S.pileKil;
            foreach (var pl in AllPiles) PileVis(pl);
            for (int i = 0; i < tableGuest.Length; i++) tableGuest[i] = null;
            Apply(-1);
            player.transform.position = V(0, 1.2f); player.yaw = 0;
            hkU.transform.position = V(-7f, 7.8f); hkState = "idle"; hkPath.Clear(); hkTarget = null;
            foreach (var p in pads) p.last = -1;
            camInit = false;
        }

        void Apply(int anim)
        {
            foreach (var r in rooms)
            {
                r.unlocked = r.i == 0 || Open("r" + r.i);
                r.furn.SetActive(r.unlocked); r.locked.SetActive(!r.unlocked);
                r.mess.SetActive(r.unlocked && r.dirty); r.blanket.SetActive(!r.dirty);
                r.lux = r.unlocked && Open("d" + r.i); r.deluxe.SetActive(r.lux);
            }
            teaStation.SetActive(Open("tea")); teaZone.SetActive(Open("tea")); kahZone.SetActive(Open("kah"));
            balStation.SetActive(Open("bal")); pileBal.root.SetActive(Open("bal"));
            kahGo.SetActive(Open("kah")); pileKah.root.SetActive(Open("kah")); hamGo.SetActive(Open("ham")); pileHam.root.SetActive(Open("ham")); kilGo.SetActive(Open("kil")); pileKil.root.SetActive(Open("kil"));
            hkCart.SetActive(Open("hk")); hkU.gameObject.SetActive(Open("hk")); recU.gameObject.SetActive(Open("rec"));
            foreach (var w in walls) if (w.id == "tea" || w.id == "bal" || w.id == "kah" || w.id == "ham" || w.id == "kil") w.off = !Open(w.id);
            if (anim >= 0)
            {
                string id = UId[anim];
                Transform t = id == "tea" ? teaStation.transform : id == "bal" ? balStation.transform : id == "hk" ? hkCart.transform : id == "rec" ? recU.transform
                    : id == "kah" ? kahGo.transform : id == "ham" ? hamGo.transform : id == "kil" ? kilGo.transform : id[0] == 'd' ? rooms[int.Parse(id.Substring(1))].deluxe.transform : rooms[int.Parse(id.Substring(1))].furn.transform;
                t.localScale = Vector3.one * 0.02f; pops.Add(new Pop { t = t, k = 0 });
            }
        }

        void Play(string m, bool fresh)
        {
            SaveData s = fresh ? null : Load(m);
            if (s == null) s = new SaveData();
            s.mode = m;
            SetLocation(LocOf(m));
            ShowState(s);
            spawnT = 1f; state = "play"; Show(hudPanel);
            hint.gameObject.SetActive(S.served == 0); hint.text = L("Ekrana dokun ve sürükle", "Touch and drag to walk");
            Sfx.I.StartAmbience();
        }

        SaveData Load(string m)
        {
            var js = PlayerPrefs.GetString("ks_" + m, ""); SaveData s = null;
            if (js.Length > 0) { try { s = JsonUtility.FromJson<SaveData>(js); } catch { s = null; } }
            if (s != null && (s.paid == null || s.paid.Length != UId.Length)) { var np = new float[UId.Length]; if (s.paid != null) for (int i = 0; i < Mathf.Min(np.Length, s.paid.Length); i++) np[i] = s.paid[i]; s.paid = np; }
            return s;
        }
        // the inn behind the menu: the player's free-mode inn, or a lively finished one for first-timers
        SaveData MenuState()
        {
            SetLocation(0);
            var s = Load("free");
            if (s == null) { s = new SaveData(); for (int i = 0; i < UId.Length; i++) s.paid[i] = UCost[i]; }
            return s;
        }

        void SaveGame()
        {
            if (S == null || state == "lang" || state == "menu") return;
            S.pileDesk = pileDesk.amount; S.pileBal = pileBal.amount; S.pileKah = pileKah.amount; S.pileHam = pileHam.amount; S.pileKil = pileKil.amount;
            PlayerPrefs.SetString("ks_" + S.mode, JsonUtility.ToJson(S)); PlayerPrefs.Save();
        }
        // G128: going to the background (notification, call, lock screen, another app) pauses the game
        void OnApplicationPause(bool p) { if (p) AutoPause(); }
        void OnApplicationFocus(bool f) { if (!f) AutoPause(); else Sfx.I.Resume(); }
        void AutoPause() { SaveGame(); if (state == "play") OpenPanel("mola"); }
        public void WebHidden(string _) { AutoPause(); }   // web page: visibilitychange -> hidden
        public void WebVisible(string _) { Sfx.I.Resume(); }
        void OnApplicationQuit() { SaveGame(); }

        void AddXp(float n)
        {
            int a = LevelOf(S.xp); S.xp += n; int b = LevelOf(S.xp);
            if (b > a) { Toast(L("Seviye ", "Level ") + Mathf.Min(b, 1923) + "!"); Sfx.I.Play("win", 0.6f); player.Trigger("Cheer"); }
        }

        // ================= loop =================
        void Update()
        {
            float dt = Mathf.Min(Time.deltaTime, 0.05f);
            time += dt;
            UpdateSky(dt);
            for (int i = pops.Count - 1; i >= 0; i--)
            {
                var p = pops[i]; p.k += dt / 0.55f; float k = Mathf.Clamp01(p.k);
                p.t.localScale = Vector3.one * Mathf.Max(0.02f, 1 + 2.7f * Mathf.Pow(k - 1, 3) + 1.7f * Mathf.Pow(k - 1, 2));
                if (p.k >= 1) { p.t.localScale = Vector3.one; pops.RemoveAt(i); }
            }
            for (int i = flies.Count - 1; i >= 0; i--)
            {
                var f = flies[i]; f.t += dt / 0.4f;
                if (f.t < 0) { f.go.SetActive(false); continue; }
                f.go.SetActive(true);
                if (f.t >= 1f || f.to == null) { Destroy(f.go); flies.RemoveAt(i); continue; }
                var b = f.to.position + Vector3.up * (f.to == player.transform ? 1.3f : 0.1f);
                f.go.transform.position = Vector3.Lerp(f.a, b, f.t) + Vector3.up * Mathf.Sin(f.t * Mathf.PI) * 1.8f;
                f.go.transform.rotation = Quaternion.Euler(0, time * 720f, 0);
            }
            if ((Input.GetKeyDown(KeyCode.Escape) || Input.GetKeyDown(KeyCode.P)) && (state == "play" || state == "pause"))
            { if (state == "play") OpenPanel("mola"); else ClosePanel(); }
            if (state == "play")
            {
                ReadInput();
                UpdateGuide(dt);
                UpdatePlayer(dt);
                UpdateGuests(dt);
                UpdateHK(dt);
                saveT += dt; if (saveT > 5) { saveT = 0; SaveGame(); CheckGoal(); }
            }
            else
            {
                player.Animate(0, dt);
                foreach (var p in pads) p.go.SetActive(false);
            }
            if (recU.gameObject.activeSelf) { recU.Animate(0, dt); SetBool(recU, "Talk", queue.Count > 0 && queue[0].path.Count == 0); }
            UpdateCamera(dt);
            UpdateHud(dt);
        }

        void ReadInput()
        {
            if (Input.touchCount >= 2)
            {
                float d = Vector2.Distance(Input.GetTouch(0).position, Input.GetTouch(1).position);
                if (Input.GetTouch(1).phase == TouchPhase.Began || pinch0 <= 0) pinch0 = d;
                else { zoom = Mathf.Clamp(zoom * pinch0 / Mathf.Max(1f, d), 0.55f, 1.15f); pinch0 = d; }
                joyOn = false; joyD = Vector2.zero; return;
            }
            pinch0 = 0;
            if (Mathf.Abs(Input.mouseScrollDelta.y) > 0.01f) zoom = Mathf.Clamp(zoom * (1f - Input.mouseScrollDelta.y * 0.08f), 0.55f, 1.15f);
            bool any = false;
            for (int i = 0; i < Input.touchCount; i++)
            {
                var t = Input.GetTouch(i);
                if (t.phase == TouchPhase.Began && !joyOn && !OverUI(t.position)) { joyOn = true; joyId = t.fingerId; joyO = t.position; joyD = Vector2.zero; }
                if (joyOn && t.fingerId == joyId)
                {
                    any = true;
                    if (t.phase == TouchPhase.Ended || t.phase == TouchPhase.Canceled) { joyOn = false; joyD = Vector2.zero; }
                    else joyD = t.position - joyO;
                }
            }
            if (Input.touchCount == 0)
            {
                if (Input.GetMouseButtonDown(0) && !OverUI(Input.mousePosition)) { joyOn = true; joyId = -1; joyO = Input.mousePosition; }
                if (joyOn && joyId == -1) { any = true; if (Input.GetMouseButton(0)) joyD = (Vector2)Input.mousePosition - joyO; else { joyOn = false; joyD = Vector2.zero; } }
            }
            if (!any && joyOn && joyId >= 0) { joyOn = false; joyD = Vector2.zero; }
            float maxR = Screen.height * 0.07f;
            if (joyD.magnitude > maxR) { joyO += joyD.normalized * (joyD.magnitude - maxR); joyD = joyD.normalized * maxR; }
        }

        static bool OverUI(Vector2 pos)
        {
            if (EventSystem.current == null) return false;
            var data = new PointerEventData(EventSystem.current) { position = pos };
            var res = new List<RaycastResult>(); EventSystem.current.RaycastAll(data, res);
            return res.Count > 0;
        }

        void Collide(Transform t, float r = 0.36f)
        {
            var p = t.position;
            void One(Box2 c)
            {
                if (c.off) return;
                float cx = Mathf.Clamp(p.x, c.x0, c.x1), cz = Mathf.Clamp(p.z, c.z0, c.z1);
                float dx = p.x - cx, dz = p.z - cz, d2 = dx * dx + dz * dz;
                if (d2 >= r * r) return;
                if (d2 > 1e-6f) { float d = Mathf.Sqrt(d2); p.x = cx + dx / d * r; p.z = cz + dz / d * r; }
                else
                {
                    float a = p.x - c.x0, b = c.x1 - p.x, e = p.z - c.z0, f = c.z1 - p.z, m = Mathf.Min(Mathf.Min(a, b), Mathf.Min(e, f));
                    if (m == a) p.x = c.x0 - r; else if (m == b) p.x = c.x1 + r; else if (m == e) p.z = c.z0 - r; else p.z = c.z1 + r;
                }
            }
            foreach (var c in walls) One(c);
            foreach (var rm in rooms) if (rm.unlocked) One(rm.bed);
            p.x = Mathf.Clamp(p.x, HZ(t) > 10.2f ? -17.8f : -9f, HZ(t) > 10.2f ? 17.8f : 9f); p.z = Mathf.Clamp(p.z, -27.6f, 14.7f); p.y = 0;
            t.position = p;
        }

        static float HX(Transform t) => t.position.x;
        static float HZ(Transform t) => -t.position.z;
        bool AtDesk(Transform t) => Mathf.Abs(HX(t)) < 2.1f && HZ(t) > 0.35f && HZ(t) < 1.9f;
        Room FreeRoom() { foreach (var r in rooms) if (r.unlocked && !r.dirty && r.reserved == null) return r; return null; }

        float ringP;
        void UpdatePlayer(float dt)
        {
            Vector2 mv = joyD / (Screen.height * 0.055f);
            float kx = (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow) ? -1 : 0) + (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow) ? 1 : 0);
            float kz = (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow) ? -1 : 0) + (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow) ? 1 : 0);
            if (kx != 0 || kz != 0) mv = new Vector2(kx, kz);
            if (mv.magnitude > 1) mv.Normalize();
            bool moving = mv.magnitude > 0.1f;
            var P = player.transform;
            if (moving)
            {
                var v = new Vector3(mv.x, 0, mv.y) * PSpeed;
                P.position += v * dt;
                player.yaw = Mathf.LerpAngle(player.yaw, Mathf.Atan2(v.x, v.z) * Mathf.Rad2Deg, dt * 14f);
                hint.gameObject.SetActive(false);
            }
            Collide(P);
            player.Animate(moving ? PSpeed * mv.magnitude : 0f, dt);
            tray.gameObject.SetActive(S.carry > 0);
            for (int i = 0; i < trayGlasses.Count; i++) trayGlasses[i].SetActive(S.carryKind == 0 && i < S.carry);
            for (int i = 0; i < trayPlates.Count; i++) trayPlates[i].SetActive(S.carryKind == 1 && i < S.carry);
            ringP = 0; bool working = false;
            if (AtDesk(P) && queue.Count > 0 && queue[0].path.Count == 0 && FreeRoom() != null) ringP = checkProg;
            // collect money
            foreach (var pl in AllPiles)
            {
                if (!pl.root.activeSelf || pl.amount <= 0) continue;
                if (Vector3.Distance(Flat(P.position), Flat(pl.pos)) < 0.95f)
                {
                    int n = Mathf.Min(10, Mathf.CeilToInt(pl.amount / 800f));
                    for (int i = 0; i < n; i++) FlyBill(pl.pos + new Vector3(Random.Range(-0.2f, 0.2f), 0.3f + i * 0.05f, Random.Range(-0.1f, 0.1f)), P, -i * 0.1f);
                    S.money += pl.amount; Floater("+" + Fmt(pl.amount), P.position, new Color(0.65f, 1f, 0.8f));
                    pl.amount = 0; PileVis(pl); Sfx.I.Play("coin", 0.6f); coinPulse = 1;
                }
            }
            // tea pickup
            bool atKitchen = Open("kah") && Vector3.Distance(Flat(P.position), V(-12.2f, 15.1f)) < 0.95f && S.carry < Capacity && (S.carry == 0 || S.carryKind == 1);
            if (atKitchen)
            {
                teaT += dt; ringP = Mathf.Max(ringP, teaT / 0.4f);
                if (teaT >= 0.4f) { teaT = 0; S.carryKind = 1; S.carry++; Sfx.I.Play("pop", 0.5f); }
            }
            else if (Open("tea") && Vector3.Distance(Flat(P.position), V(-7.3f, 2.6f)) < 0.9f && S.carry < Capacity && (S.carry == 0 || S.carryKind == 0))
            {
                teaT += dt; ringP = Mathf.Max(ringP, teaT / 0.35f);
                if (teaT >= 0.35f) { teaT = 0; S.carryKind = 0; S.carry++; Sfx.I.Play("tea", 0.6f); }
            }
            else teaT = 0;
            // rooms: clean, serve tea
            foreach (var r in rooms)
            {
                if (!r.unlocked) continue;
                bool inR = Mathf.Abs(HX(P) - r.s * 5.6f) < 3.4f && Mathf.Abs(HZ(P) - r.zc) < 2.3f;
                if (!inR) continue;
                if (r.dirty && r.reserved == null)
                {
                    r.prog += dt / 1.5f; ringP = Mathf.Max(ringP, r.prog); working = true;
                    if (r.prog >= 1) FinishClean(r, true);
                }
                var g = r.reserved;
                if (g != null && g.state == "stay" && g.tea && S.carry > 0 && S.carryKind == 0)
                {
                    S.carry--; g.tea = false; g.teaDone = true; SetBubble(g, "happy"); g.bubT = 1.5f;
                    S.money += TeaTip; Floater("+" + Fmt(TeaTip), g.u.transform.position, new Color(1f, 0.88f, 0.45f));
                    Sfx.I.Play("tea", 0.7f); Sfx.I.Play("coin", 0.5f); AddXp(3);
                    Fx.Sparks(g.u.transform.position + Vector3.up * 1.2f, new Color(1f, 0.85f, 0.4f), 10, 3f, 0.15f);
                }
            }
            // serve breakfast at the terrace
            if (S.carryKind == 1 && S.carry > 0)
                foreach (var g in guests)
                    if (g.state == "kahWait" && Vector3.Distance(Flat(P.position), Flat(g.u.transform.position)) < 1.7f)
                    {
                        S.carry--; g.state = "kahEat"; g.t = 0; SetBubble(g, "happy"); g.bubT = 1.5f;
                        Sfx.I.Play("pop", 0.6f); AddXp(3); Fx.Sparks(g.u.transform.position + Vector3.up * 1.2f, new Color(1f, 0.85f, 0.4f), 8, 3f, 0.15f);
                        break;
                    }
            SetBool(player, "Work", working && !moving);
            // pads: pay to unlock
            int shown = 0;
            foreach (var p in pads)
            {
                bool vis = S.paid[p.i] < UCost[p.i] && shown < 2;
                if (vis) shown++;
                if (p.go.activeSelf != vis) p.go.SetActive(vis);
                if (!vis) continue;
                if (Vector3.Distance(Flat(P.position), Flat(p.go.transform.position)) < 1.2f && S.money >= 1)
                {
                    float amt = Mathf.Min(S.money, Mathf.Max(UCost[p.i] / 1.4f, 2500f) * dt, UCost[p.i] - S.paid[p.i]);
                    S.money -= amt; S.paid[p.i] += amt;
                    payFx -= dt; if (payFx <= 0) { payFx = 0.08f; Sfx.I.Play("pay", 0.35f, 0.9f + S.paid[p.i] / UCost[p.i] * 0.5f); FlyBill(P.position + Vector3.up * 1.3f, p.go.transform, 0); }
                    if (S.paid[p.i] >= UCost[p.i] - 0.5f) { S.paid[p.i] = UCost[p.i]; S.money = Mathf.Max(0, Mathf.Round(S.money)); OnUnlock(p.i); }
                }
                int rem = Mathf.CeilToInt(UCost[p.i] - S.paid[p.i]);
                if (rem != p.last) { p.last = rem; p.cost.text = Fmt(rem); p.label.text = ULabel(p.i); }
                p.fill.localScale = new Vector3(1, 1, Mathf.Max(0.001f, S.paid[p.i] / UCost[p.i]));
                float sc = 1f + Mathf.Sin(time * 3f + p.i) * 0.02f; p.go.transform.localScale = new Vector3(sc, 1, sc);
            }
        }

        void OnUnlock(int i)
        {
            Apply(i);
            Sfx.I.Play("build", 0.8f); Sfx.I.Play("win", 0.5f);
            var at = V(UPos[i].x, UPos[i].y);
            Fx.Dust(at, 24, 2f, 2f); Fx.Sparks(at + Vector3.up * 1.5f, new Color(1f, 0.85f, 0.4f), 30, 6f, 0.2f);
            Toast(ULabel(i) + L(" açıldı!", " unlocked!"));
            AddXp(8); SaveGame(); CheckGoal();
        }

        static Vector3 Flat(Vector3 v) { v.y = 0; return v; }

        void FlyBill(Vector3 from, Transform to, float delay)
        {
            var go = Art.Box(dyn, from, new Vector3(0.5f, 0.07f, 0.27f), Art.M("Bill"), default, 0.5f);
            flies.Add(new Fly { go = go, a = from, to = to, t = delay });
        }

        void FinishClean(Room r, bool byPlayer)
        {
            r.dirty = false; r.prog = 0; r.mess.SetActive(false); r.blanket.SetActive(true); if (byPlayer) cleanedByPlayer = true;
            Fx.Sparks(V(r.s * 7f, r.zc, 1f), new Color(1f, 1f, 0.85f), 16, 3f, 0.2f); Fx.Dust(V(r.s * 6f, r.zc), 8, 1.2f, 1f);
            Sfx.I.Play("clean", 0.6f); AddXp(byPlayer ? 3 : 1);
        }

        // ================= guests =================
        static readonly string[] Looks = { "misafir0", "misafir1", "misafir2", "misafir3", "misafir4", "misafir5" };
        static readonly Color[] Bags = { new Color(0.18f, 0.37f, 0.66f), new Color(0.75f, 0.22f, 0.17f), new Color(0.25f, 0.68f, 0.48f), new Color(0.95f, 0.76f, 0.19f), new Color(0.48f, 0.35f, 0.79f), new Color(0.2f, 0.23f, 0.27f) };

        void SpawnGuest()
        {
            var u = SpawnUnit(Looks[Random.Range(0, Looks.Length)], V(Random.Range(-1.2f, 1.2f), 16f), Random.Range(0.92f, 1.02f));
            u.yaw = 180f;
            var g = new Guest { u = u, speed = Random.Range(2.3f, 2.8f) };
            g.suitcase = new GameObject("bavul"); g.suitcase.transform.SetParent(u.transform, false); g.suitcase.transform.localPosition = new Vector3(0.48f, 0, -0.05f);
            Art.Box(g.suitcase.transform, new Vector3(0, 0.34f, 0), new Vector3(0.36f, 0.5f, 0.22f), Art.Tint("Flat", Bags[Random.Range(0, Bags.Length)]), default, 1f);
            Art.Box(g.suitcase.transform, new Vector3(0, 0.66f, 0), new Vector3(0.04f, 0.18f, 0.04f), Art.M("Iron"));
            guests.Add(g); queue.Add(g); SetQueue();
        }

        void SetQueue() { for (int i = 0; i < queue.Count; i++) { queue[i].path.Clear(); queue[i].path.Add(V(0, 4.2f + i * 1.2f)); } }

        bool Follow(Unit u, List<Vector3> path, float speed, float dt)
        {
            if (path.Count == 0) return true;
            var t = path[0]; var p = u.transform.position; var d = Flat(t - p); float dist = d.magnitude, st = speed * dt;
            if (dist <= st) { u.transform.position = new Vector3(t.x, 0, t.z); path.RemoveAt(0); }
            else u.transform.position = p + d / dist * st;
            if (dist > 0.02f) u.yaw = Mathf.LerpAngle(u.yaw, Mathf.Atan2(d.x, d.z) * Mathf.Rad2Deg, dt * 12f);
            return path.Count == 0;
        }

        void CheckIn(Guest g)
        {
            var r = FreeRoom(); if (r == null) return;
            r.reserved = g; g.room = r; queue.Remove(g); SetQueue();
            int s = r.s; float zc = r.zc;
            g.path.Clear(); g.path.AddRange(new[] { V(s * 4.4f, 4.2f), V(s * 4.4f, 0.6f), V(s * 1.2f, 0.2f), V(s * 1.2f, zc), V(s * 3f, zc), V(s * 5.9f, zc) });
            g.state = "toRoom"; SetBubble(g, null);
            float price = Mathf.Round(RoomPrice * (r.lux ? 1.6f : 1f) / 50f) * 50f; pileDesk.amount += price; PileVis(pileDesk);
            Sfx.I.Play("bell", 0.6f); Floater("+" + Fmt(price), pileDesk.pos, new Color(0.65f, 1f, 0.8f));
            AddXp(10); S.served++; hint.gameObject.SetActive(false);
        }

        void Leave(Guest g, bool angry)
        {
            var r = g.room; g.u.lying = false; if (g.suitcase != null) g.suitcase.SetActive(true);
            if (r != null)
            {
                int s = r.s; float zc = r.zc;
                g.u.transform.position = V(s * 5.9f, zc);
                r.reserved = null; r.dirty = true; r.mess.SetActive(true); r.blanket.SetActive(false);
                g.path.Clear(); g.path.AddRange(new[] { V(s * 3f, zc), V(s * 1.2f, zc), V(s * 1.2f, 0.2f), V(s * 4.4f, 0.6f), V(s * 4.4f, 6.2f) });
                g.stops.Clear();
                if (Open("bal") && Random.value < 0.5f) g.stops.Add("bal");
                if (Open("kil") && Random.value < 0.4f) g.stops.Add("kil");
                if (Open("kah") && Random.value < 0.6f) g.stops.Add("kah");
                if (Open("ham") && Random.value < 0.45f) g.stops.Add("ham");
                g.state = "walk";
                SetBubble(g, g.teaDone ? "happy" : null); g.bubT = 2f;
            }
            else
            {
                g.state = "exit"; g.path.Clear(); g.path.Add(V(1.6f, 9.6f)); g.path.Add(V(1.6f, 36f));
                SetBubble(g, angry ? "angry" : null); g.bubT = 3f;
            }
        }

        // after checkout: balloon desk, kilim stall, breakfast, hamam, then out through the yard
        void NextStop(Guest g)
        {
            var u = g.u; bool inside = HZ(u.transform) < 10f;
            while (g.stops.Count > 0)
            {
                string st = g.stops[0]; g.stops.RemoveAt(0);
                if (st == "bal") { g.path.Add(V(6.6f, 5.6f)); g.path.Add(V(7.0f, 4.6f)); g.state = "toBal"; return; }
                if (inside) { g.path.Add(V(0.9f, 9.0f)); g.path.Add(V(0.9f, 11.2f)); }
                if (st == "kil") { g.path.Add(V(-4.4f, 13.6f)); g.state = "toKil"; return; }
                if (st == "ham") { g.path.Add(V(10.5f, 14.8f)); g.state = "toHam"; return; }
                if (st == "kah")
                {
                    int ti = -1; for (int i = 0; i < tableGuest.Length; i++) if (tableGuest[i] == null) { ti = i; break; }
                    if (ti < 0) continue;
                    tableGuest[ti] = g; g.table = ti; g.path.Add(V(Tables[ti].x + 0.95f, Tables[ti].y)); g.state = "toKah"; return;
                }
            }
            if (inside) g.path.Add(V(1.6f, 9.6f));
            g.path.Add(V(1.6f, 27.4f)); g.path.Add(V(1.6f, 36f)); g.state = "exit";
        }

        void FreeTable(Guest g) { if (g.table >= 0 && tableGuest[g.table] == g) tableGuest[g.table] = null; g.table = -1; }

        void UpdateGuests(float dt)
        {
            spawnT -= dt;
            int open = 0; foreach (var r in rooms) if (r.unlocked) open++;
            if (spawnT <= 0 && queue.Count < Mathf.Min(4, 2 + open)) { SpawnGuest(); spawnT = Random.Range(3.2f, 5.2f); }
            var front = queue.Count > 0 ? queue[0] : null;
            bool pIn = AtDesk(player.transform);
            if (front != null && front.state == "queue" && front.path.Count == 0)
            {
                var room = FreeRoom();
                if (room != null)
                {
                    float rate = (pIn ? 1f / 0.75f : 0f) + (Open("rec") ? 1f / 2.4f : 0f);
                    SetBubble(front, "key"); front.wait = 0; checkProg += dt * rate;
                    if (checkProg >= 1) { checkProg = 0; CheckIn(front); }
                }
                else
                {
                    SetBubble(front, "wait"); checkProg = 0;
                    if (IsCareer(S.mode)) { front.wait += dt; if (front.wait > 32f) { queue.Remove(front); SetQueue(); Leave(front, true); Sfx.I.Play("sad", 0.5f); } }
                }
            }
            else if (front == null) checkProg = 0;

            for (int k = guests.Count - 1; k >= 0; k--)
            {
                var g = guests[k]; var u = g.u; bool moving = false;
                if (g.bubT > 0) { g.bubT -= dt; if (g.bubT <= 0) { SetBubble(g, null); g.bubT = -1; } }
                switch (g.state)
                {
                    case "queue": moving = !Follow(u, g.path, g.speed, dt); if (!moving) u.yaw = Mathf.LerpAngle(u.yaw, 0f, dt * 8f); break;
                    case "toRoom":
                        if (Follow(u, g.path, g.speed, dt))
                        {
                            g.state = "stay"; int s = g.room.s;
                            u.lying = true; u.yaw = -s * 90f; u.transform.position = V(s * 6.75f, g.room.zc, 0.82f);
                            g.suitcase.SetActive(false);
                            g.stay = Random.Range(12f, 17f); g.t = 0; g.teaAt = Open("tea") && Random.value < 0.7f ? Random.Range(1.5f, g.stay - 5f) : -1f;
                            g.tea = false; g.teaDone = false; SetBubble(g, "zzz");
                        }
                        else moving = true;
                        break;
                    case "stay":
                        g.t += dt;
                        if (g.teaAt >= 0 && !g.tea && !g.teaDone && g.t > g.teaAt) { g.tea = true; SetBubble(g, "tea"); Sfx.I.Play("pop", 0.5f); }
                        if (g.t >= g.stay) { g.tea = false; Leave(g, false); }
                        break;
                    case "toBal": if (Follow(u, g.path, g.speed, dt)) { g.state = "bal"; g.t = 0; SetBubble(g, "bal"); } else moving = true; break;
                    case "bal":
                        u.yaw = Mathf.LerpAngle(u.yaw, 90f, dt * 8f); g.t += dt;
                        if (g.t > 1.4f)
                        {
                            pileBal.amount += BalCom; PileVis(pileBal); Floater("+" + Fmt(BalCom), pileBal.pos, new Color(0.65f, 1f, 0.8f));
                            Launch(); AddXp(3); Sfx.I.Play("coin", 0.5f);
                            g.path.Clear(); SetBubble(g, "happy"); g.bubT = 2f; NextStop(g);
                        }
                        break;
                    case "walk": if (Follow(u, g.path, g.speed, dt)) NextStop(g); else moving = true; break;
                    case "toKil": if (Follow(u, g.path, g.speed, dt)) { g.state = "kil"; g.t = 0; } else moving = true; break;
                    case "kil":
                        u.yaw = Mathf.LerpAngle(u.yaw, 180f, dt * 8f); g.t += dt;
                        if (g.t > 1.6f) { pileKil.amount += KilPrice; PileVis(pileKil); Floater("+" + Fmt(KilPrice), pileKil.pos, new Color(0.65f, 1f, 0.8f)); Sfx.I.Play("coin", 0.5f); AddXp(2); SetBubble(g, "happy"); g.bubT = 1.5f; NextStop(g); }
                        break;
                    case "toKah":
                        if (Follow(u, g.path, g.speed, dt)) { g.state = "kahWait"; g.wait = 0; SetBubble(g, "plate"); Sfx.I.Play("pop", 0.4f); } else moving = true; break;
                    case "kahWait":
                        u.yaw = Mathf.LerpAngle(u.yaw, -90f, dt * 8f); g.wait += dt;
                        if (IsCareer(S.mode) && g.wait > 40f) { FreeTable(g); SetBubble(g, "angry"); g.bubT = 2f; Sfx.I.Play("sad", 0.4f); NextStop(g); }
                        break;
                    case "kahEat":
                        u.yaw = Mathf.LerpAngle(u.yaw, -90f, dt * 8f); g.t += dt;
                        if (g.t > 5f) { FreeTable(g); pileKah.amount += KahPrice; PileVis(pileKah); Floater("+" + Fmt(KahPrice), pileKah.pos, new Color(0.65f, 1f, 0.8f)); Sfx.I.Play("coin", 0.5f); AddXp(3); NextStop(g); }
                        break;
                    case "toHam":
                        if (Follow(u, g.path, g.speed, dt)) { g.state = "ham"; g.t = 0; SetBubble(g, null); u.gameObject.SetActive(false); } else moving = true; break;
                    case "ham":
                        g.t += dt;
                        if (g.t > 7f) { u.gameObject.SetActive(true); u.yaw = 0f; pileHam.amount += HamPrice; PileVis(pileHam); Floater("+" + Fmt(HamPrice), pileHam.pos, new Color(0.65f, 1f, 0.8f)); Fx.Dust(u.transform.position, 6, 0.8f, 1.2f); Sfx.I.Play("coin", 0.5f); AddXp(3); SetBubble(g, "happy"); g.bubT = 2f; NextStop(g); }
                        break;
                    case "exit":
                        if (Follow(u, g.path, g.speed, dt)) { if (g.bub != null) Destroy(g.bub); Destroy(u.gameObject); guests.RemoveAt(k); continue; }
                        moving = true; break;
                }
                u.Animate(moving ? g.speed : 0f, dt);
                if (g.bub != null)
                {
                    var bp = u.transform.position + (u.lying ? Quaternion.Euler(0, u.yaw, 0) * Vector3.back * 1.0f + Vector3.up * 0.8f : Vector3.up * 2.3f);
                    g.bub.transform.position = bp + Vector3.up * Mathf.Sin(time * 4f + k) * 0.06f;
                }
            }
        }

        void SetBubble(Guest g, string type)
        {
            if (g.bubType == type) return;
            g.bubType = type;
            if (g.bub != null) { Destroy(g.bub); g.bub = null; }
            if (type == null) return;
            var root = new GameObject("balon"); root.transform.SetParent(dyn, false);
            var q = Art.Cached("haloq", () => Billboard.QuadMesh());
            var bg = Art.Part(root.transform, q, Art.M("U_bubble"), Vector3.zero, default, false); bg.transform.localScale = Vector3.one * 0.95f;
            string icon = type == "key" ? "U_ic_key" : type == "tea" ? "U_ic_tea" : type == "bal" ? "U_ic_bal" : type == "happy" ? "U_ic_happy" : type == "plate" ? "U_ic_plate" : null;
            if (icon != null) { var ic = Art.Part(root.transform, q, Art.M(icon), new Vector3(0, 0.05f, -0.01f), default, false); ic.transform.localScale = Vector3.one * 0.6f; }
            else
            {
                string tx = type == "zzz" ? "Zz" : type == "angry" ? "!!" : "...";
                Color c = type == "angry" ? new Color(0.85f, 0.2f, 0.15f) : new Color(0.3f, 0.43f, 0.7f);
                var t = Art.WorldText(root.transform, tx, new Vector3(0, 0.08f, -0.02f), Quaternion.identity, 0.5f, c, font);
                t.GetComponent<Shadow>().enabled = false;
            }
            root.AddComponent<Billboard>();
            root.transform.position = g.u.transform.position + Vector3.up * 2.3f;
            g.bub = root;
        }

        // ================= housekeeper =================
        List<Vector3> PathRoom(Room r) => new List<Vector3> { V(r.s * 1.2f, r.zc), V(r.s * 3f, r.zc), V(r.s * 5f, r.zc + 0.3f) };

        void UpdateHK(float dt)
        {
            if (!hkU.gameObject.activeSelf) return;
            bool moving = false;
            Room Next() { foreach (var q in rooms) if (q.unlocked && q.dirty && q.reserved == null && !q.hkLock) return q; return null; }
            if (hkState == "idle")
            {
                var r = Next();
                if (r != null) { r.hkLock = true; hkTarget = r; hkPath.Clear(); hkPath.AddRange(new[] { V(-4.4f, 7.4f), V(-4.4f, 0.6f), V(-1.2f, 0.2f) }); hkPath.AddRange(PathRoom(r)); hkState = "go"; }
                else hkU.yaw = Mathf.LerpAngle(hkU.yaw, 180f, dt * 6f);
            }
            else if (hkState == "go") { if (Follow(hkU, hkPath, 2.3f, dt)) { hkState = "clean"; hkT = 0; } else moving = true; }
            else if (hkState == "clean")
            {
                var r = hkTarget; if (!r.dirty) hkT = 9f; hkT += dt;
                if (r.dirty) r.prog = Mathf.Max(r.prog, Mathf.Min(1f, hkT / 3.6f));
                SetBool(hkU, "Work", true);
                if (hkT >= 3.6f)
                {
                    SetBool(hkU, "Work", false);
                    if (r.dirty) FinishClean(r, false);
                    r.hkLock = false;
                    var n = Next();
                    hkPath.Clear(); hkPath.Add(V(r.s * 3f, r.zc));
                    if (n != null) { n.hkLock = true; hkTarget = n; hkPath.AddRange(PathRoom(n)); hkState = "go"; }
                    else { hkTarget = null; hkPath.AddRange(new[] { V(r.s * 1.2f, r.zc), V(-1.2f, 0.2f), V(-4.4f, 0.6f), V(-4.4f, 7.4f), V(-7f, 7.8f) }); hkState = "back"; }
                }
            }
            else if (hkState == "back") { if (Follow(hkU, hkPath, 2.3f, dt)) hkState = "idle"; else moving = true; }
            hkU.Animate(moving ? 2.3f : 0f, dt);
        }

        void CheckGoal()
        {
            if (S == null || !IsCareer(S.mode) || S.done) return;
            bool all = true; for (int i = 0; i < BaseUnlocks; i++) if (S.paid[i] < UCost[i]) all = false;
            if (all && S.served >= GoalGuests) { S.done = true; SaveGame(); OpenPanel("done"); Sfx.I.Play("win", 0.8f); }
        }

        // ================= camera =================
        void UpdateCamera(float dt)
        {
            float aspect = Mathf.Max(0.3f, cam.aspect);
            float halfW = 9.5f * zoom;
            float dist = Mathf.Clamp(halfW / (Mathf.Tan(cam.fieldOfView * 0.5f * Mathf.Deg2Rad) * aspect), 16f, 60f);
            Vector3 target; float pitch = 54f, yaw = 0f;
            if (state == "lang" || state == "menu") { target = V(0, -2f); yaw = time * 4f + 200f; pitch = 34f; dist = 36f; }
            else
            {
                var p = player.transform.position;
                float lim = HZ(player.transform) > 10f ? 8f : 2.5f;
                target = new Vector3(Mathf.Clamp(p.x, -lim, lim), 0, Mathf.Clamp(p.z, -21f, 11f));
            }
            var rot = Quaternion.Euler(pitch, yaw, 0);
            var want = target + rot * Vector3.back * dist;
            if (!camInit) { camPos = want; camInit = true; cam.transform.rotation = rot; }
            else camPos = Vector3.Lerp(camPos, want, 1f - Mathf.Exp(-dt * 5f));
            cam.transform.position = camPos;
            cam.transform.rotation = Quaternion.Slerp(cam.transform.rotation, rot, state == "play" || state == "pause" ? 1f - Mathf.Exp(-dt * 6f) : 1f);
        }
    }
}
