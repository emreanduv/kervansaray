using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

namespace Kervansaray
{
    // Screens in the classic manager-game line: navy title bar with a gold rule, tab strip, light table body.
    public partial class Game
    {
        Canvas canvas; Sprite round, sq, circle, coinSpr, ringSpr, grad;
        GameObject langPanel, menuPanel, hudPanel, panelPanel;
        Text coinText, lvlText, goalText, toastText, hint; Image xpFill, ring; RectTransform joyBase, joyKnob, coinIcon, goalBox, toastBox;
        Transform menuTabs, menuBody, panelTabs, panelBody; Text menuSub, panelSub; Button panelBack, panelGo;
        float toastT, coinPulse; Button menuBtn; Text upHint; string menuTab = "free", panelTab = "up";
        class Floating { public Text t; public Vector3 w; public float life; }
        readonly List<Floating> floats = new List<Floating>();

        static readonly Color Navy = new Color(0.13f, 0.2f, 0.3f), Navy2 = new Color(0.23f, 0.33f, 0.47f), GoldC = new Color(0.79f, 0.64f, 0.29f),
            Body = new Color(0.9f, 0.92f, 0.94f), Row1 = new Color(0.96f, 0.97f, 0.98f), Row2 = new Color(0.87f, 0.89f, 0.92f), Ink = new Color(0.1f, 0.14f, 0.2f),
            TabBar = new Color(0.33f, 0.42f, 0.55f), THead = new Color(0.29f, 0.37f, 0.51f), Go = new Color(0.18f, 0.6f, 0.4f), Blue = new Color(0.27f, 0.37f, 0.53f),
            Buy = new Color(0.9f, 0.7f, 0.25f), Deep = new Color(0.07f, 0.09f, 0.14f, 0.8f);

        RectTransform RT(GameObject g) => (RectTransform)g.transform;
        GameObject Node(Transform p, string n) { var g = new GameObject(n, typeof(RectTransform)); g.transform.SetParent(p, false); return g; }
        void Stretch(RectTransform rt) { rt.anchorMin = Vector2.zero; rt.anchorMax = Vector2.one; rt.offsetMin = rt.offsetMax = Vector2.zero; }

        Text Label(Transform p, string s, int size, Vector2 anchor, Vector2 pos, Color c, float w = 900, TextAnchor al = TextAnchor.MiddleCenter, FontStyle st = FontStyle.Normal, bool shadow = true)
        {
            var go = Node(p, "t");
            var t = go.AddComponent<Text>(); t.font = font; t.text = s; t.fontSize = size; t.color = c; t.alignment = al; t.fontStyle = st;
            t.horizontalOverflow = HorizontalWrapMode.Wrap; t.verticalOverflow = VerticalWrapMode.Overflow; t.raycastTarget = false;
            var rt = RT(go); rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = new Vector2(w, size * 1.4f);
            if (shadow) { var sh = go.AddComponent<Shadow>(); sh.effectColor = new Color(0, 0, 0, 0.6f); sh.effectDistance = new Vector2(2, -3); }
            return t;
        }

        Image Box(Transform p, Vector2 anchor, Vector2 pos, Vector2 size, Color c, Sprite sp = null)
        {
            var go = Node(p, "box"); var img = go.AddComponent<Image>(); img.color = c; img.raycastTarget = false;
            if (sp != null) { img.sprite = sp; img.type = (sp == round || sp == sq) ? Image.Type.Sliced : Image.Type.Simple; }
            var rt = RT(go); rt.anchorMin = rt.anchorMax = anchor; rt.anchoredPosition = pos; rt.sizeDelta = size;
            return img;
        }

        Button Btn(Transform p, string s, Vector2 anchor, Vector2 pos, Vector2 size, Color bg, Color fg, UnityEngine.Events.UnityAction a, int fs = 40)
        {
            var img = Box(p, anchor, pos, size, bg, sq); img.raycastTarget = true;
            var sh = Box(img.transform, new Vector2(0.5f, 1f), new Vector2(0, -size.y * 0.25f), new Vector2(size.x - 8, size.y * 0.5f - 4), new Color(1, 1, 1, 0.12f), null);
            var b = img.gameObject.AddComponent<Button>(); b.targetGraphic = img; b.onClick.AddListener(() => { Sfx.I.Play("pay", 0.5f, 1.3f); a(); });
            var t = Label(img.transform, s, fs, new Vector2(0.5f, 0.5f), Vector2.zero, fg, size.x - 16, TextAnchor.MiddleCenter, FontStyle.Bold, fg == Color.white);
            return b;
        }

        GameObject Panel(string n, Color c)
        {
            var g = Node(canvas.transform, n); Stretch(RT(g));
            if (c.a > 0) { var img = g.AddComponent<Image>(); img.color = c; }
            return g;
        }

        // FM-style window: title bar, gold rule, tab strip, body, footer
        void Window(Transform p, Vector2 anchor, Vector2 size, out Text sub, out Transform tabs, out Transform body, out Transform foot, bool withTabs = true)
        {
            var win = Box(p, anchor, Vector2.zero, size, new Color(0.05f, 0.08f, 0.13f), sq);
            var shade = win.gameObject.AddComponent<Shadow>(); shade.effectColor = new Color(0, 0, 0, 0.5f); shade.effectDistance = new Vector2(0, -14);
            var t = win.transform; float W = size.x - 6, top = size.y / 2 - 3;
            var head = Box(t, new Vector2(0.5f, 0.5f), new Vector2(0, top - 60), new Vector2(W, 120), Navy2, sq);
            Box(head.transform, new Vector2(0.5f, 0), new Vector2(0, 30), new Vector2(W, 60), Navy, null);
            Label(head.transform, "KERVANSARAY", 58, new Vector2(0, 0.5f), new Vector2(36 + 230, 0), Color.white, 460, TextAnchor.MiddleLeft, FontStyle.Bold);
            sub = Label(head.transform, "", 30, new Vector2(1, 0.5f), new Vector2(-30 - 220, -2), new Color(0.85f, 0.9f, 0.97f), 440, TextAnchor.MiddleRight);
            Box(t, new Vector2(0.5f, 0.5f), new Vector2(0, top - 123), new Vector2(W, 6), GoldC, null);
            float y = top - 126;
            tabs = null;
            if (withTabs)
            {
                var tb = Box(t, new Vector2(0.5f, 0.5f), new Vector2(0, y - 46), new Vector2(W, 92), TabBar, null);
                tabs = tb.transform; y -= 92;
            }
            float footH = 110;
            var bd = Box(t, new Vector2(0.5f, 0.5f), new Vector2(0, (y + (-size.y / 2 + 3 + footH)) / 2), new Vector2(W, y - (-size.y / 2 + 3 + footH)), Body, null);
            body = bd.transform;
            var ft = Box(t, new Vector2(0.5f, 0.5f), new Vector2(0, -size.y / 2 + 3 + footH / 2), new Vector2(W, footH), new Color(0.8f, 0.83f, 0.87f), sq);
            foot = ft.transform;
        }

        void Clear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) Destroy(t.GetChild(i).gameObject); }

        void Tabs(Transform bar, string[] keys, string[] labels, string cur, System.Action<string> pick)
        {
            Clear(bar);
            float w = ((RectTransform)bar).sizeDelta.x / keys.Length;
            for (int i = 0; i < keys.Length; i++)
            {
                string k = keys[i]; bool on = k == cur;
                var b = Btn(bar, labels[i], new Vector2(0, 0.5f), new Vector2(w * i + w / 2, 0), new Vector2(w - 4, 88), on ? Body : TabBar, on ? Ink : new Color(0.9f, 0.93f, 0.97f), () => pick(k), 36);
                if (!on) b.transform.GetChild(0).gameObject.SetActive(false);
            }
        }

        // body layout helpers: y cursor from the top
        float cy;
        Text Para(Transform body, string s, int size = 34)
        {
            float w = ((RectTransform)body).sizeDelta.x - 60;
            var t = Label(body, s, size, new Vector2(0.5f, 1), Vector2.zero, new Color(0.2f, 0.26f, 0.36f), w, TextAnchor.UpperLeft, FontStyle.Normal, false);
            int lines = Mathf.CeilToInt(s.Length * size * 0.5f / w) + 1;
            var rt = t.rectTransform; rt.pivot = new Vector2(0.5f, 1); rt.sizeDelta = new Vector2(w, lines * size * 1.25f); rt.anchoredPosition = new Vector2(0, -cy);
            cy += lines * size * 1.25f + 10; return t;
        }
        void Row(Transform body, string[] cells, float[] widths, bool head, int idx, Button btn = null)
        {
            float W = ((RectTransform)body).sizeDelta.x - 40, h = head ? 62 : 78;
            var bg = Box(body, new Vector2(0.5f, 1), new Vector2(0, -cy - h / 2), new Vector2(W, h), head ? THead : (idx % 2 == 0 ? Row1 : Row2), null);
            float x = -W / 2;
            for (int i = 0; i < cells.Length; i++)
            {
                float cw = W * widths[i]; bool right = i > 0 && i == cells.Length - 1;
                if (cells[i] != null) Label(bg.transform, cells[i], head ? 28 : 31, new Vector2(0.5f, 0.5f), new Vector2(x + cw / 2, 0), head ? Color.white : Ink, cw - 24, right ? TextAnchor.MiddleRight : TextAnchor.MiddleLeft, head ? FontStyle.Bold : FontStyle.Normal, false);
                x += cw;
            }
            if (btn != null) { btn.transform.SetParent(bg.transform, false); var r = (RectTransform)btn.transform; r.anchorMin = r.anchorMax = new Vector2(1, 0.5f); r.anchoredPosition = new Vector2(-r.sizeDelta.x / 2 - 10, 0); }
            cy += h + 2;
        }
        Button Wide(Transform body, string s, Color bg, Color fg, UnityEngine.Events.UnityAction a)
        {
            float W = ((RectTransform)body).sizeDelta.x - 40;
            var b = Btn(body, s, new Vector2(0.5f, 1), new Vector2(0, -cy - 55), new Vector2(W, 104), bg, fg, a, 40);
            cy += 118; return b;
        }

        void BuildUI()
        {
            round = Resources.Load<Sprite>("UI/ui_round"); sq = Resources.Load<Sprite>("UI/ui_sq"); circle = Resources.Load<Sprite>("UI/ui_circle");
            coinSpr = Resources.Load<Sprite>("UI/ui_coin"); ringSpr = Resources.Load<Sprite>("UI/ui_ring");
            new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)).GetComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            var sc = canvas.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1080, 1920); sc.matchWidthOrHeight = Screen.width < Screen.height ? 0f : 1f;

            // ----- HUD -----
            hudPanel = Panel("HUD", Color.clear);
            ring = Box(hudPanel.transform, Vector2.zero, Vector2.zero, new Vector2(190, 190), new Color(0.3f, 0.9f, 0.55f, 0.95f), ringSpr);
            ring.type = Image.Type.Filled; ring.fillMethod = Image.FillMethod.Radial360; ring.fillOrigin = (int)Image.Origin360.Top; ring.fillClockwise = true;
            var pill = Box(hudPanel.transform, new Vector2(0, 1), new Vector2(200, -110), new Vector2(340, 96), Deep, round);
            var ci = Box(pill.transform, new Vector2(0, 0.5f), new Vector2(52, 0), new Vector2(76, 76), Color.white, coinSpr); coinIcon = ci.rectTransform;
            coinText = Label(pill.transform, "0 TL", 44, new Vector2(0, 0.5f), new Vector2(205, 0), new Color(1f, 0.85f, 0.42f), 240, TextAnchor.MiddleLeft, FontStyle.Bold);
            var lp = Box(hudPanel.transform, new Vector2(0, 1), new Vector2(570, -110), new Vector2(380, 96), Deep, round);
            var lc = Box(lp.transform, new Vector2(0, 0.5f), new Vector2(50, 0), new Vector2(70, 70), new Color(1f, 0.78f, 0.3f), circle);
            Label(lc.transform, "1923", 18, new Vector2(0.5f, 0.5f), Vector2.zero, new Color(0.35f, 0.2f, 0.02f), 70, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            lvlText = Label(lp.transform, "", 32, new Vector2(0, 0.5f), new Vector2(225, 14), Color.white, 270, TextAnchor.MiddleLeft, FontStyle.Bold);
            var xb = Box(lp.transform, new Vector2(0, 0.5f), new Vector2(225, -22), new Vector2(270, 14), new Color(1, 1, 1, 0.2f), round);
            xpFill = Box(xb.transform, new Vector2(0, 0.5f), Vector2.zero, new Vector2(270, 14), new Color(0.35f, 0.84f, 0.56f), round); xpFill.rectTransform.pivot = new Vector2(0, 0.5f);
            var gb = Box(hudPanel.transform, new Vector2(0, 1), new Vector2(400, -196), new Vector2(740, 60), new Color(1f, 0.97f, 0.92f, 0.92f), round); goalBox = gb.rectTransform;
            goalText = Label(gb.transform, "", 28, new Vector2(0.5f, 0.5f), Vector2.zero, new Color(0.23f, 0.16f, 0.08f), 720, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            menuBtn = Btn(hudPanel.transform, "II", new Vector2(1, 1), new Vector2(-90, -110), new Vector2(104, 104), Navy2, Color.white, () => OpenPanel("up"), 44);
            upHint = Label(menuBtn.transform, "", 24, new Vector2(0.5f, 0), new Vector2(0, -26), new Color(1f, 0.85f, 0.4f), 260, TextAnchor.MiddleCenter, FontStyle.Bold);
            var tb = Box(hudPanel.transform, new Vector2(0.5f, 0.72f), Vector2.zero, new Vector2(760, 120), new Color(1f, 0.93f, 0.72f, 0.96f), round); toastBox = tb.rectTransform;
            toastText = Label(tb.transform, "", 50, new Vector2(0.5f, 0.5f), Vector2.zero, new Color(0.3f, 0.17f, 0.02f), 740, TextAnchor.MiddleCenter, FontStyle.Bold, false);
            tb.gameObject.SetActive(false);
            hint = Label(hudPanel.transform, "", 44, new Vector2(0.5f, 0), new Vector2(0, 260), Color.white, 1000, TextAnchor.MiddleCenter, FontStyle.Bold);
            joyBase = Box(hudPanel.transform, Vector2.zero, Vector2.zero, new Vector2(240, 240), new Color(1, 1, 1, 0.16f), circle).rectTransform;
            joyKnob = Box(hudPanel.transform, Vector2.zero, Vector2.zero, new Vector2(110, 110), new Color(1f, 1f, 1f, 0.7f), circle).rectTransform;

            // ----- language (asked at every launch) -----
            langPanel = Panel("Lang", new Color(0.03f, 0.04f, 0.07f, 0.35f));
            Window(langPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(760, 620), out var lsub, out _, out var lbody, out var lfoot, false);
            lsub.text = "Dil / Language";
            Btn(lbody, "Türkçe", new Vector2(0.5f, 0.5f), new Vector2(0, 70), new Vector2(620, 120), Blue, Color.white, () => ChooseLang("tr"), 46);
            Btn(lbody, "English", new Vector2(0.5f, 0.5f), new Vector2(0, -70), new Vector2(620, 120), Blue, Color.white, () => ChooseLang("en"), 46);
            Label(lfoot, "Bir Mr. Anduv! yapımıdır.", 30, new Vector2(0.5f, 0.5f), Vector2.zero, new Color(0.24f, 0.29f, 0.37f), 700, TextAnchor.MiddleCenter, FontStyle.Normal, false);

            // ----- menu -----
            menuPanel = Panel("Menu", Color.clear);
            Window(menuPanel.transform, new Vector2(0.5f, 0.47f), new Vector2(1000, 1500), out menuSub, out menuTabs, out menuBody, out var mfoot);
            Label(mfoot, "Bir Mr. Anduv! yapımıdır.", 30, new Vector2(0.5f, 0.5f), Vector2.zero, new Color(0.24f, 0.29f, 0.37f), 900, TextAnchor.MiddleCenter, FontStyle.Normal, false);

            // ----- in-game panel (upgrades / inn / chapter done) -----
            panelPanel = Panel("Panel", new Color(0.03f, 0.04f, 0.07f, 0.5f));
            Window(panelPanel.transform, new Vector2(0.5f, 0.5f), new Vector2(1000, 1240), out panelSub, out panelTabs, out panelBody, out var pfoot);
            panelBack = Btn(pfoot, "", new Vector2(0, 0.5f), new Vector2(200, 0), new Vector2(360, 88), Blue, Color.white, ToMenu, 36);
            panelGo = Btn(pfoot, "", new Vector2(1, 0.5f), new Vector2(-200, 0), new Vector2(360, 88), Go, Color.white, ClosePanel, 36);
        }

        void Show(GameObject p)
        {
            foreach (var g in new[] { langPanel, menuPanel, hudPanel, panelPanel }) g.SetActive(g == p || (g == hudPanel && p == panelPanel));
        }

        void ChooseLang(string l)
        {
            Lang = l; PlayerPrefs.SetString("ks_lang", l);
            Sfx.I.StartAmbience();
            state = "menu"; Show(menuPanel); RenderMenu();
        }

        void ToMenu()
        {
            SaveGame(); joyOn = false; joyD = Vector2.zero;
            state = "menu"; ShowState(MenuState()); Show(menuPanel); RenderMenu();
        }

        void RenderMenu()
        {
            menuSub.text = L("Kapadokya hanı", "Cappadocia inn");
            Tabs(menuTabs, new[] { "free", "career", "set" }, new[] { L("Serbest Mod", "Free Mode"), L("Kariyer", "Career"), L("Ayarlar", "Settings") }, menuTab, k => { menuTab = k; RenderMenu(); });
            Clear(menuBody); cy = 24;
            float[] w3 = { 0.36f, 0.3f, 0.34f };
            if (menuTab == "free" || menuTab == "career")
            {
                bool c = menuTab == "career"; var sv = Load(menuTab);
                Para(menuBody, c ? L("Bölüm bölüm Anadolu'nun ve Türk yurtlarının en güzel köşelerinde han işlet. Misafirlerin sabrı sınırlı.", "Run inns chapter by chapter in the most beautiful corners of Anatolia and the Turkic lands. Guests have limited patience.")
                                 : L("Hedef yok, acele yok, misafir sabırla bekler. Göreme'deki hanını dilediğin gibi büyüt, seviye topla.", "No goals, no rush, guests wait patiently. Grow your Göreme inn as you like and level up."));
                if (sv != null)
                {
                    Row(menuBody, new[] { L("Seviye", "Level"), L("Misafir", "Guests"), L("Kasa", "Cash") }, w3, true, 0);
                    Row(menuBody, new[] { Mathf.Min(LevelOf(sv.xp), 1923) + "/1923", sv.served.ToString(), Fmt(sv.money) }, w3, false, 0);
                    cy += 12;
                }
                if (c)
                {
                    string[] tr = { "Göreme, Kapadokya", "Pamukkale, Denizli", "Uzungöl, Trabzon", "Ölüdeniz, Fethiye", "Safranbolu, Karabük", "Semerkant" };
                    string[] en = { "Göreme, Cappadocia", "Pamukkale, Denizli", "Uzungöl, Trabzon", "Ölüdeniz, Fethiye", "Safranbolu, Karabük", "Samarkand" };
                    float[] w = { 0.14f, 0.52f, 0.34f };
                    Row(menuBody, new[] { L("Bölüm", "Chapter"), L("Yer", "Place"), L("Durum", "Status") }, w, true, 0);
                    for (int i = 0; i < tr.Length; i++)
                        Row(menuBody, new[] { (i + 1).ToString(), L(tr[i], en[i]), i == 0 ? (sv != null && sv.done ? L("Tamamlandı", "Completed") : L("Açık", "Open")) : i == 1 ? L("Hazırlanıyor", "In the works") : L("Tam Sürüm", "Full Version") }, w, false, i);
                    cy += 12;
                }
                string m = menuTab;
                if (sv != null) { Wide(menuBody, L("Kaldığın yerden devam et", "Continue where you left off"), Go, Color.white, () => Play(m, false)); Wide(menuBody, L("Baştan başla", "Start over"), Blue, Color.white, () => Play(m, true)); }
                else Wide(menuBody, c ? L("Bölümü oyna", "Play chapter") : L("Serbest moda gir", "Enter free mode"), Go, Color.white, () => Play(m, true));
            }
            else
            {
                float[] w = { 0.55f, 0.45f };
                Row(menuBody, new[] { L("Ayarlar", "Settings"), null }, w, true, 0);
                bool on = PlayerPrefs.GetInt("ks_sound", 1) == 1;
                Row(menuBody, new[] { L("Ses", "Sound"), null }, w, false, 0, Btn(menuBody, on ? L("Açık", "On") : L("Kapalı", "Off"), Vector2.zero, Vector2.zero, new Vector2(300, 64), Blue, Color.white, () => { PlayerPrefs.SetInt("ks_sound", on ? 0 : 1); AudioListener.volume = on ? 0 : 1; RenderMenu(); }, 30));
                Row(menuBody, new[] { L("Dil", "Language"), null }, w, false, 1, Btn(menuBody, Lang == "tr" ? "Türkçe" : "English", Vector2.zero, Vector2.zero, new Vector2(300, 64), Blue, Color.white, () => { state = "lang"; Show(langPanel); }, 30));
                foreach (var m in new[] { "free", "career" })
                {
                    string mm = m; bool has = Load(m) != null;
                    var b = Btn(menuBody, has ? L("Sil", "Erase") : "—", Vector2.zero, Vector2.zero, new Vector2(300, 64), has ? new Color(0.65f, 0.25f, 0.22f) : Row2, Color.white, () => { if (Load(mm) == null) return; PlayerPrefs.DeleteKey("ks_" + mm); Toast(L("Silindi", "Erased")); if (mm == "free") ShowState(MenuState()); RenderMenu(); }, 30);
                    Row(menuBody, new[] { (m == "free" ? L("Serbest Mod", "Free Mode") : L("Kariyer", "Career")) + L(" ilerlemesi", " progress"), null }, w, false, m == "free" ? 2 : 3, b);
                }
            }
        }

        void OpenPanel(string tab)
        {
            panelTab = tab; state = "pause"; joyOn = false; joyD = Vector2.zero;
            SetBool(player, "Work", false);
            Show(panelPanel); RenderPanel();
        }
        void ClosePanel() { if (panelTab == "done") panelTab = "up"; state = "play"; Show(hudPanel); }

        void RenderPanel()
        {
            panelSub.text = S.mode == "career" ? L("Kariyer", "Career") : L("Serbest Mod", "Free Mode");
            panelBack.GetComponentInChildren<Text>().text = L("Ana menü", "Main menu");
            panelGo.GetComponentInChildren<Text>().text = panelTab == "done" ? L("Tamam", "OK") : L("Devam", "Resume");
            Clear(panelBody); cy = 24;
            if (panelTab == "done")
            {
                Clear(panelTabs);
                Label(panelTabs, L("Bölüm tamamlandı!", "Chapter complete!"), 40, new Vector2(0.5f, 0.5f), Vector2.zero, Color.white, 900, TextAnchor.MiddleCenter, FontStyle.Bold);
                Para(panelBody, L("Göreme'deki hanın dolup taşıyor. Sıradaki durak: Pamukkale.", "Your Göreme inn is fully booked. Next stop: Pamukkale."), 38);
                float[] w2 = { 0.6f, 0.4f };
                Row(panelBody, new[] { L("Ağırlanan misafir", "Guests hosted"), S.served.ToString() }, w2, false, 0);
                Row(panelBody, new[] { L("Seviye", "Level"), Mathf.Min(LevelOf(S.xp), 1923) + "/1923" }, w2, false, 1);
                return;
            }
            Tabs(panelTabs, new[] { "up", "inn" }, new[] { L("Geliştirmeler", "Upgrades"), L("Han", "Inn") }, panelTab, k => { panelTab = k; RenderPanel(); });
            if (panelTab == "up")
            {
                float[] w = { 0.62f, 0.38f };
                Row(panelBody, new[] { L("Geliştirmeler", "Upgrades"), L("Kasa: ", "Cash: ") + Fmt(S.money) }, w, true, 0);
                string[] names = { L("Yürüyüş hızı", "Walking speed"), L("Tepsi kapasitesi", "Tray capacity"), L("Oda fiyatı (gece)", "Room price (night)") };
                for (int k = 0; k < 3; k++)
                {
                    int kk = k, lv = UpLv(k); float c = UpCost(k);
                    string val = k == 0 ? PSpeed.ToString("0.0") + " m/s" : k == 1 ? Capacity + L(" bardak", " glasses") : Fmt(RoomPrice);
                    string bar = L("Seviye ", "Level ") + lv + "/" + UpMax[k];
                    Button b = lv < UpMax[k] ? Btn(panelBody, Fmt(c), Vector2.zero, Vector2.zero, new Vector2(330, 64), Buy, new Color(0.17f, 0.11f, 0.02f), () => BuyUp(kk), 30) : null;
                    if (b != null && S.money < c) b.interactable = false;
                    Row(panelBody, new[] { names[k] + "  " + val + "\n" + bar, lv < UpMax[k] ? null : L("Son seviye", "Max level") }, w, false, k, b);
                }
            }
            else
            {
                float[] w = { 0.62f, 0.38f }; int open = 0; foreach (var r in rooms) if (r.unlocked) open++;
                Row(panelBody, new[] { L("Han", "Inn") + " · " + L("Göreme, Kapadokya", "Göreme, Cappadocia"), null }, w, true, 0);
                Row(panelBody, new[] { L("Açık oda", "Open rooms"), open + "/6" }, w, false, 0);
                Row(panelBody, new[] { L("Gecelik", "Per night"), Fmt(RoomPrice) }, w, false, 1);
                Row(panelBody, new[] { L("Çay + bahşiş", "Tea + tip"), Open("tea") ? Fmt(TeaTip) : "—" }, w, false, 2);
                Row(panelBody, new[] { L("Balon turu komisyonu", "Balloon tour commission"), Open("bal") ? Fmt(BalCom) : "—" }, w, false, 3);
                Row(panelBody, new[] { L("Kat görevlisi", "Housekeeper"), Open("hk") ? L("Var", "Yes") : "—" }, w, false, 4);
                Row(panelBody, new[] { L("Resepsiyonist", "Receptionist"), Open("rec") ? L("Var", "Yes") : "—" }, w, false, 5);
                Row(panelBody, new[] { L("Ağırlanan misafir", "Guests hosted"), S.served.ToString() }, w, false, 6);
                Row(panelBody, new[] { L("Seviye", "Level"), Mathf.Min(LevelOf(S.xp), 1923) + "/1923" }, w, false, 7);
            }
        }

        void BuyUp(int k)
        {
            float c = UpCost(k);
            if (S.money < c || UpLv(k) >= UpMax[k]) return;
            S.money -= c;
            if (k == 0) S.upSpeed++; else if (k == 1) S.upCap++; else S.upPrice++;
            Sfx.I.Play("win", 0.5f); SaveGame(); RenderPanel();
        }

        void Toast(string s) { toastText.text = s; toastT = 1.8f; toastBox.gameObject.SetActive(true); toastBox.localScale = Vector3.one * 0.6f; }

        void Floater(string s, Vector3 w, Color c)
        {
            var t = Label(hudPanel.transform, s, 46, Vector2.zero, Vector2.zero, c, 500, TextAnchor.MiddleCenter, FontStyle.Bold);
            floats.Add(new Floating { t = t, w = w + Vector3.up * 2.2f, life = 0 });
        }

        Vector2 ToCanvas(Vector3 world)
        {
            var sp = cam.WorldToScreenPoint(world);
            var crt = (RectTransform)canvas.transform;
            return new Vector2(sp.x / Screen.width * crt.sizeDelta.x, sp.y / Screen.height * crt.sizeDelta.y);
        }

        void UpdateHud(float dt)
        {
            if (state != "play" && state != "pause") return;
            coinText.text = Fmt(S.money);
            coinPulse = Mathf.Max(0, coinPulse - dt * 3f); coinIcon.localScale = Vector3.one * (1f + coinPulse * 0.25f);
            int lv = LevelOf(S.xp); float a = 30f * (lv - 1) * (lv - 1), b = 30f * lv * lv;
            lvlText.text = L("Seviye ", "Level ") + Mathf.Min(lv, 1923) + "/1923";
            xpFill.rectTransform.sizeDelta = new Vector2(270f * Mathf.Clamp01((S.xp - a) / (b - a)), 14);
            bool career = S.mode == "career"; goalBox.gameObject.SetActive(career);
            if (career)
            {
                int n = 1; for (int i = 0; i < BaseUnlocks; i++) if (S.paid[i] >= UCost[i]) n++;
                goalText.text = S.done ? L("Bölüm tamamlandı", "Chapter complete") : L("Hedef: tüm han (", "Goal: whole inn (") + n + "/10) · " + GoalGuests + L(" misafir (", " guests (") + Mathf.Min(S.served, GoalGuests) + "/" + GoalGuests + ")";
            }
            // affordable upgrade: the menu button glows and says so
            bool can = false; for (int k = 0; k < 3; k++) if (UpLv(k) < UpMax[k] && S.money >= UpCost(k)) can = true;
            upHint.text = can ? L("Geliştir!", "Upgrade!") : "";
            menuBtn.transform.localScale = Vector3.one * (can ? 1f + Mathf.Sin(time * 6f) * 0.07f : 1f);
            menuBtn.GetComponent<Image>().color = can ? new Color(0.85f, 0.6f, 0.15f) : Navy2;
            // joystick
            bool js = joyOn && state == "play";
            joyBase.gameObject.SetActive(js); joyKnob.gameObject.SetActive(js);
            if (js)
            {
                var crt = (RectTransform)canvas.transform; float k = crt.sizeDelta.x / Screen.width;
                joyBase.anchoredPosition = joyO * k; joyKnob.anchoredPosition = (joyO + joyD) * k;
            }
            // progress ring under the innkeeper
            ring.gameObject.SetActive(ringP > 0.001f && state == "play");
            if (ring.gameObject.activeSelf) { ring.fillAmount = Mathf.Clamp01(ringP); ring.rectTransform.anchoredPosition = ToCanvas(player.transform.position + Vector3.up * 0.05f); }
            // toast
            if (toastT > 0)
            {
                toastT -= dt; toastBox.localScale = Vector3.one * Mathf.Lerp(toastBox.localScale.x, 1f, dt * 14f);
                if (toastT <= 0) toastBox.gameObject.SetActive(false);
            }
            for (int i = floats.Count - 1; i >= 0; i--)
            {
                var f = floats[i]; f.life += dt;
                f.t.rectTransform.anchoredPosition = ToCanvas(f.w + Vector3.up * f.life * 1.1f);
                var c = f.t.color; c.a = Mathf.Clamp01(1f - Mathf.Max(0, f.life - 0.7f) / 0.5f); f.t.color = c;
                if (f.life > 1.2f) { Destroy(f.t.gameObject); floats.RemoveAt(i); }
            }
        }
    }
}
