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
            TabBar = new Color(0.33f, 0.42f, 0.55f), THead = new Color(0.29f, 0.37f, 0.51f), Go = new Color(0.18f, 0.6f, 0.4f), Blue = new Color(0.27f, 0.37f, 0.53f),
            Buy = new Color(0.9f, 0.7f, 0.25f), Deep = new Color(0.07f, 0.09f, 0.14f, 0.8f);
        static Color Body = new Color(0.9f, 0.92f, 0.94f), Row1 = new Color(0.96f, 0.97f, 0.98f), Row2 = new Color(0.87f, 0.89f, 0.92f), Ink = new Color(0.1f, 0.14f, 0.2f), ParaInk = new Color(0.2f, 0.26f, 0.36f);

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
            body = bd.transform; bodyImgs.Add(bd);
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
            var t = Label(body, s, size, new Vector2(0.5f, 1), Vector2.zero, ParaInk, w, TextAnchor.UpperLeft, FontStyle.Normal, false);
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
            menuBtn = Btn(hudPanel.transform, "II", new Vector2(1, 1), new Vector2(-90, -110), new Vector2(104, 104), Navy2, Color.white, () => OpenPanel(upHint.text.Length > 0 ? "up" : "mola"), 44);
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
            BuildGuideUI();
            SetTheme(PlayerPrefs.GetInt("ks_theme", 1));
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

        // ---------- shared settings (main menu "Ayarlar" tab and the pause screen) ----------
        int eraseTaps; float eraseT;
        void DrawSettings(Transform body, System.Action redraw)
        {
            float[] w = { 0.55f, 0.45f };
            Row(body, new[] { L("Ayarlar", "Settings"), null }, w, true, 0);
            Row(body, new[] { L("Müzik", "Music"), null }, w, false, 0, Btn(body, Sfx.MusicOn ? L("Açık", "On") : L("Kapalı", "Off"), Vector2.zero, Vector2.zero, new Vector2(300, 64), Blue, Color.white, () => { Sfx.I.SetMusic(!Sfx.MusicOn); redraw(); }, 30));
            Row(body, new[] { L("Efektler", "Effects"), null }, w, false, 1, Btn(body, Sfx.FxOn ? L("Açık", "On") : L("Kapalı", "Off"), Vector2.zero, Vector2.zero, new Vector2(300, 64), Blue, Color.white, () => { Sfx.I.SetFx(!Sfx.FxOn); redraw(); }, 30));
            Row(body, new[] { L("Dil", "Language"), null }, w, false, 2, Btn(body, Lang == "tr" ? "Türkçe" : "English", Vector2.zero, Vector2.zero, new Vector2(300, 64), Blue, Color.white, () => { Lang = Lang == "tr" ? "en" : "tr"; PlayerPrefs.SetString("ks_lang", Lang); foreach (var pd in pads) pd.last = -1; redraw(); }, 30));
            string[] tn = { L("Otomatik (gece koyu)", "Auto (dark at night)"), L("Aydınlık", "Light"), L("Koyu", "Dark") };
            Row(body, new[] { L("Tema", "Theme"), null }, w, false, 3, Btn(body, tn[theme], Vector2.zero, Vector2.zero, new Vector2(300, 64), Blue, Color.white, () => { SetTheme((theme + 1) % 3); redraw(); }, 30));
            Row(body, new[] { L("Oyunu beğendin mi?", "Enjoying the game?"), null }, w, false, 4, Btn(body, L("Puan ver", "Rate"), Vector2.zero, Vector2.zero, new Vector2(300, 64), Buy, new Color(0.17f, 0.11f, 0.02f), RateNow, 30));
            Row(body, new[] { L("Arkadaşına öner", "Tell a friend"), null }, w, false, 5, Btn(body, L("Paylaş", "Share"), Vector2.zero, Vector2.zero, new Vector2(300, 64), Blue, Color.white, () => Share(false), 30));
            Row(body, new[] { L("Görüşünü yaz", "Send feedback"), null }, w, false, 6, Btn(body, L("Bize yaz", "Write to us"), Vector2.zero, Vector2.zero, new Vector2(300, 64), Blue, Color.white, Feedback, 30));
            Row(body, new[] { L("Rehber", "Guide"), null }, w, false, 7, Btn(body, L("Baştan göster", "Show again"), Vector2.zero, Vector2.zero, new Vector2(300, 64), Blue, Color.white, () => { PlayerPrefs.SetInt("ks_guide", 0); guideStep = 0; Toast(L("Rehber oyunda yeniden açılacak", "The guide will show again in game")); }, 30));
            string er = eraseTaps == 1 ? L("Emin misin? Tekrar dokun", "Sure? Tap again") : L("Sil", "Erase");
            Row(body, new[] { L("Verilerimi sil", "Erase my data"), null }, w, false, 8, Btn(body, er, Vector2.zero, Vector2.zero, new Vector2(300, 64), new Color(0.65f, 0.25f, 0.22f), Color.white, () =>
            {
                if (eraseTaps == 0) { eraseTaps = 1; eraseT = 4f; redraw(); return; }
                eraseTaps = 0;
                foreach (var m in new[] { "free", "freep", "career", "career2" }) PlayerPrefs.DeleteKey("ks_" + m);
                PlayerPrefs.DeleteKey("ks_guide"); PlayerPrefs.DeleteKey("ks_rated"); PlayerPrefs.DeleteKey("ks_rateAsks"); // Tam Sürüm hakkı (ks_full) korunur
                PlayerPrefs.Save(); guideStep = 0; Toast(L("Veriler silindi", "Data erased"));
                if (state == "menu" || state == "lang") ShowState(MenuState()); else { state = "menu"; ShowState(MenuState()); Show(menuPanel); RenderMenu(); return; }
                redraw();
            }, 26));
            Row(body, new[] { L("Sürüm", "Version"), Application.version }, w, false, 9);
        }

        // ---------- theme: System / Light / Dark (light is the default) ----------
        int theme; readonly List<Image> bodyImgs = new List<Image>();
        void SetTheme(int t)
        {
            theme = t; PlayerPrefs.SetInt("ks_theme", t);
            bool dark = t == 2 || (t == 0 && System.DateTime.Now.Hour >= 21 || t == 0 && System.DateTime.Now.Hour < 6);
            Body = dark ? new Color(0.13f, 0.16f, 0.21f) : new Color(0.9f, 0.92f, 0.94f);
            Row1 = dark ? new Color(0.17f, 0.2f, 0.26f) : new Color(0.96f, 0.97f, 0.98f);
            Row2 = dark ? new Color(0.21f, 0.25f, 0.32f) : new Color(0.87f, 0.89f, 0.92f);
            Ink = dark ? new Color(0.9f, 0.92f, 0.95f) : new Color(0.1f, 0.14f, 0.2f);
            ParaInk = dark ? new Color(0.78f, 0.82f, 0.88f) : new Color(0.2f, 0.26f, 0.36f);
            foreach (var im in bodyImgs) if (im != null) im.color = Body;
        }

        // ---------- rate / share / feedback ----------
        string StoreUrl()
        {
#if UNITY_ANDROID
            return "https://play.google.com/store/apps/details?id=com.anduv.kervansaray";
#else
            return "https://emreanduv.github.io/kervansaray/";
#endif
        }
        void RateNow()
        {
            PlayerPrefs.SetInt("ks_rated", 1);
#if UNITY_IOS && !UNITY_EDITOR
            UnityEngine.iOS.Device.RequestStoreReview();
#else
            Application.OpenURL(StoreUrl());
#endif
        }
        void Share(bool achievement)
        {
            string text = achievement ? L("Kervansaray'da " + PlaceName(loc) + " hanını doldurdum! ", "I filled my inn in " + PlaceName(loc) + " in Kervansaray! ")
                                      : L("Kervansaray: Kapadokya'da han, Pamukkale'de termal otel işlet! ", "Kervansaray: run a cave inn in Cappadocia and a thermal hotel in Pamukkale! ");
            GUIUtility.systemCopyBuffer = text + StoreUrl();
            Toast(L("Bağlantı kopyalandı", "Link copied"));
        }
        void Feedback()
        {
            string to = Contact.Mail;
            string sub = "Kervansaray " + Application.version + " - " + L("Görüş", "Feedback");
            string body = L("Merhaba,\n\n\n\n- Bilgi (silmeyin) -\n", "Hi,\n\n\n\n- Info (please keep) -\n") + "Version: " + Application.version + "\nPlatform: " + Application.platform + " · " + SystemInfo.deviceModel
                + (S != null ? "\nMode: " + S.mode + " · Level " + LevelOf(S.xp) + " · Guests " + S.served : "");
            Application.OpenURL("mailto:" + to + "?subject=" + System.Uri.EscapeDataString(sub) + "&body=" + System.Uri.EscapeDataString(body));
        }
        // ask once a real success happened, at most twice ever
        void MaybeAskRate()
        {
            if (PlayerPrefs.GetInt("ks_rated", 0) == 1 || PlayerPrefs.GetInt("ks_rateAsks", 0) >= 2) return;
            PlayerPrefs.SetInt("ks_rateAsks", PlayerPrefs.GetInt("ks_rateAsks", 0) + 1); askRate = true;
        }
        bool askRate;

        // ---------- Full Version (one-time, not a subscription) ----------
        public static bool FullVersion => PlayerPrefs.GetInt("ks_full", 0) == 1;
        bool showFull;
        void RenderFull(Transform body)
        {
            Para(body, L("Tam Sürüm", "Full Version"), 46);
            Para(body, L("Serbest mod ve ilk iki bölüm (Göreme, Pamukkale) ücretsizdir. Tam Sürüm, 1923 seviyelik kariyerin geri kalan bütün bölümlerini açar: Uzungöl, Ölüdeniz, Safranbolu, Semerkant ve sonrakiler.",
                         "Free mode and the first two chapters (Göreme, Pamukkale) are free. The Full Version unlocks every other chapter of the 1923-level career: Uzungöl, Ölüdeniz, Safranbolu, Samarkand and more."));
            Para(body, L("Tek seferlik ödeme: 1,99 $. Abonelik değildir, otomatik yenileme yoktur. Fiyat, mağazanda kendi para biriminle gösterilir.", "One-time payment: $1.99. Not a subscription, no automatic renewal. The store shows the price in your own currency."), 36);
            Wide(body, FullVersion ? L("Tam Sürüm açık", "Full Version unlocked") : L("Tam Sürümü aç — 1,99 $", "Unlock Full Version — $1.99"), Go, Color.white, BuyFull);
            Wide(body, L("Satın alımı geri yükle", "Restore purchase"), Blue, Color.white, RestoreFull);
            Wide(body, L("Geri", "Back"), Row2, Ink, () => { showFull = false; RenderMenu(); });
        }
        void BuyFull()
        {
            if (FullVersion) return;
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            Store.Buy(ok => { if (ok) { PlayerPrefs.SetInt("ks_full", 1); PlayerPrefs.Save(); Toast(L("Tam Sürüm açıldı!", "Full Version unlocked!")); } RenderMenu(); });
#else
            Toast(L("Satın alma mağaza sürümünde açılır", "Purchases open in the store version"));
#endif
        }
        void RestoreFull()
        {
#if (UNITY_IOS || UNITY_ANDROID) && !UNITY_EDITOR
            Store.Restore(ok => { if (ok) { PlayerPrefs.SetInt("ks_full", 1); PlayerPrefs.Save(); Toast(L("Satın alım geri yüklendi", "Purchase restored")); } else Toast(L("Geri yüklenecek satın alım yok", "Nothing to restore")); RenderMenu(); });
#else
            Toast(L("Geri yükleme mağaza sürümünde açılır", "Restore works in the store version"));
#endif
        }

        void RenderMenu()
        {
            menuSub.text = L("Kapadokya'dan Pamukkale'ye", "From Cappadocia to Pamukkale");
            Tabs(menuTabs, new[] { "free", "career", "set" }, new[] { L("Serbest Mod", "Free Mode"), L("Kariyer", "Career"), L("Ayarlar", "Settings") }, menuTab, k => { menuTab = k; showFull = false; eraseTaps = 0; RenderMenu(); });
            Clear(menuBody); cy = 24;
            if (showFull) { RenderFull(menuBody); return; }
            float[] w4 = { 0.42f, 0.2f, 0.38f };
            if (menuTab == "free")
            {
                Para(menuBody, L("Hedef yok, acele yok, misafir sabırla bekler. Hanını dilediğin yerde dilediğin gibi büyüt, seviye topla.", "No goals, no rush, guests wait patiently. Grow your inn wherever you like and level up."));
                for (int l = 0; l < 2; l++)
                {
                    string m = l == 0 ? "free" : "freep"; var sv = Load(m);
                    Row(menuBody, new[] { PlaceName(l), L("Seviye", "Level"), L("Kasa", "Cash") }, w4, true, 0);
                    Row(menuBody, new[] { sv != null ? sv.served + L(" misafir", " guests") : L("Yeni han", "New inn"), sv != null ? Mathf.Min(LevelOf(sv.xp), 1923) + "/1923" : "-", sv != null ? Fmt(sv.money) : "-" }, w4, false, 0);
                    cy += 6;
                    if (sv != null) { Wide(menuBody, L("Kaldığın yerden devam et", "Continue where you left off"), Go, Color.white, () => Play(m, false)); }
                    else Wide(menuBody, L("Bu hanı aç", "Open this inn"), Go, Color.white, () => Play(m, true));
                    cy += 10;
                }
                var f0 = Load("free");
                if (f0 != null) Wide(menuBody, L("Göreme'yi baştan başlat", "Restart Göreme"), Row2, Ink, () => Play("free", true));
            }
            else if (menuTab == "career")
            {
                Para(menuBody, L("Bölüm bölüm Anadolu'nun ve Türk yurtlarının en güzel köşelerinde han işlet. Misafirlerin sabrı sınırlı; her bölümün hedefini tuttur.", "Run inns chapter by chapter in the most beautiful corners of Anatolia and the Turkic lands. Guests have limited patience; hit each chapter's goal."));
                string[] tr = { "Göreme, Kapadokya", "Pamukkale, Denizli", "Uzungöl, Trabzon", "Ölüdeniz, Fethiye", "Safranbolu, Karabük", "Semerkant" };
                string[] en = { "Göreme, Cappadocia", "Pamukkale, Denizli", "Uzungöl, Trabzon", "Ölüdeniz, Fethiye", "Safranbolu, Karabük", "Samarkand" };
                var c1 = Load("career"); var c2 = Load("career2");
                bool done1 = c1 != null && c1.done, done2 = c2 != null && c2.done;
                float[] w = { 0.1f, 0.5f, 0.4f };
                Row(menuBody, new[] { "#", L("Yer", "Place"), L("Durum", "Status") }, w, true, 0);
                for (int i = 0; i < tr.Length; i++)
                {
                    string st; Button b = null; int ii = i;
                    if (i == 0) { st = done1 ? L("Tamamlandı", "Completed") : L("Açık", "Open"); }
                    else if (i == 1) { st = done2 ? L("Tamamlandı", "Completed") : done1 ? L("Açık", "Open") : L("Göreme'yi bitir", "Finish Göreme"); }
                    else
                    {
                        st = L("Yakında", "Coming soon");
                        if (!FullVersion) b = Btn(menuBody, L("Tam Sürüm", "Full Version"), Vector2.zero, Vector2.zero, new Vector2(250, 60), Buy, new Color(0.17f, 0.11f, 0.02f), () => { showFull = true; RenderMenu(); }, 26);
                    }
                    Row(menuBody, new[] { (i + 1).ToString(), L(tr[i], en[i]), b == null ? st : null }, w, false, i, b);
                }
                cy += 10;
                // chapter 1
                if (c1 != null && !done1) Wide(menuBody, L("Göreme: kaldığın yerden devam et", "Göreme: continue"), Go, Color.white, () => Play("career", false));
                else if (c1 == null) Wide(menuBody, L("1. bölümü oyna: Göreme", "Play chapter 1: Göreme"), Go, Color.white, () => Play("career", true));
                // chapter 2 opens after Göreme
                if (done1)
                {
                    if (c2 != null && !done2) Wide(menuBody, L("Pamukkale: kaldığın yerden devam et", "Pamukkale: continue"), Go, Color.white, () => Play("career2", false));
                    else if (c2 == null) Wide(menuBody, L("2. bölümü oyna: Pamukkale", "Play chapter 2: Pamukkale"), Go, Color.white, () => Play("career2", true));
                }
                Wide(menuBody, L("Tam Sürüm hakkında", "About the Full Version"), Row2, Ink, () => { showFull = true; RenderMenu(); });
            }
            else DrawSettings(menuBody, RenderMenu);
        }

        void OpenPanel(string tab)
        {
            panelTab = tab; state = "pause"; joyOn = false; joyD = Vector2.zero; eraseTaps = 0;
            SetBool(player, "Work", false); if (guideCard != null) guideCard.gameObject.SetActive(false);
            Show(panelPanel); RenderPanel();
        }
        void ClosePanel() { if (panelTab == "done") panelTab = "mola"; state = "play"; Show(hudPanel); Sfx.I.Resume(); }

        void RenderPanel()
        {
            panelSub.text = (IsCareer(S.mode) ? L("Kariyer", "Career") : L("Serbest Mod", "Free Mode")) + " · " + PlaceName(loc);
            panelBack.GetComponentInChildren<Text>().text = L("Ana menü", "Main menu");
            panelGo.GetComponentInChildren<Text>().text = panelTab == "done" ? L("Tamam", "OK") : L("Devam et", "Resume");
            Clear(panelBody); cy = 24;
            if (panelTab == "done")
            {
                Clear(panelTabs);
                Label(panelTabs, L("Bölüm tamamlandı!", "Chapter complete!"), 40, new Vector2(0.5f, 0.5f), Vector2.zero, Color.white, 900, TextAnchor.MiddleCenter, FontStyle.Bold);
                Para(panelBody, loc == 0 ? L("Göreme'deki hanın dolup taşıyor. Sıradaki durak: Pamukkale. Ana menüde Kariyer'den 2. bölümü açabilirsin.", "Your Göreme inn is fully booked. Next stop: Pamukkale. Open chapter 2 from Career in the main menu.")
                                         : L("Pamukkale'deki otelin dolup taşıyor. Sıradaki bölümler Tam Sürüm'le gelecek.", "Your Pamukkale hotel is fully booked. The next chapters come with the Full Version."), 36);
                float[] w2 = { 0.6f, 0.4f };
                Row(panelBody, new[] { L("Ağırlanan misafir", "Guests hosted"), S.served.ToString() }, w2, false, 0);
                Row(panelBody, new[] { L("Seviye", "Level"), Mathf.Min(LevelOf(S.xp), 1923) + "/1923" }, w2, false, 1);
                cy += 10;
                Wide(panelBody, L("Başarını paylaş", "Share your success"), Blue, Color.white, () => Share(true));
                if (askRate) { askRate = false; Wide(panelBody, L("Hoşuna gittiyse puan ver", "Enjoying it? Rate us"), Buy, new Color(0.17f, 0.11f, 0.02f), RateNow); }
                return;
            }
            Tabs(panelTabs, new[] { "mola", "up", "inn", "how", "set" }, new[] { L("Mola", "Pause"), L("Geliştir", "Upgrade"), L("Han", "Inn"), L("Nasıl?", "How?"), L("Ayarlar", "Settings") }, panelTab, k => { panelTab = k; eraseTaps = 0; RenderPanel(); });
            if (panelTab == "mola")
            {
                Para(panelBody, L("Oyun durdu. Misafirler bekliyor ama sabırları azalmıyor.", "The game is paused. Guests are waiting, but their patience isn't running out."), 36);
                Wide(panelBody, L("Devam et", "Resume"), Go, Color.white, ClosePanel);
                Wide(panelBody, L("Ana menü (kaydedilir)", "Main menu (saved)"), Blue, Color.white, ToMenu);
                float[] w = { 0.55f, 0.45f };
                Row(panelBody, new[] { L("Müzik", "Music"), null }, w, false, 0, Btn(panelBody, Sfx.MusicOn ? L("Açık", "On") : L("Kapalı", "Off"), Vector2.zero, Vector2.zero, new Vector2(300, 64), Blue, Color.white, () => { Sfx.I.SetMusic(!Sfx.MusicOn); RenderPanel(); }, 30));
                Row(panelBody, new[] { L("Efektler", "Effects"), null }, w, false, 1, Btn(panelBody, Sfx.FxOn ? L("Açık", "On") : L("Kapalı", "Off"), Vector2.zero, Vector2.zero, new Vector2(300, 64), Blue, Color.white, () => { Sfx.I.SetFx(!Sfx.FxOn); RenderPanel(); }, 30));
            }
            else if (panelTab == "up")
            {
                float[] w = { 0.62f, 0.38f };
                Row(panelBody, new[] { L("Geliştirmeler", "Upgrades"), L("Kasa: ", "Cash: ") + Fmt(S.money) }, w, true, 0);
                string[] names = { L("Yürüyüş hızı", "Walking speed"), L("Tepsi kapasitesi", "Tray capacity"), L("Oda fiyatı (gece)", "Room price (night)") };
                for (int k = 0; k < 3; k++)
                {
                    int kk = k, lv = UpLv(k); float c = UpCost(k);
                    string val = k == 0 ? PSpeed.ToString("0.0") + " m/s" : k == 1 ? Capacity + L(" tabak/bardak", " plates/glasses") : Fmt(RoomPrice);
                    string bar = L("Seviye ", "Level ") + lv + "/" + UpMax[k];
                    Button b = lv < UpMax[k] ? Btn(panelBody, Fmt(c), Vector2.zero, Vector2.zero, new Vector2(330, 64), Buy, new Color(0.17f, 0.11f, 0.02f), () => BuyUp(kk), 30) : null;
                    if (b != null && S.money < c) b.interactable = false;
                    Row(panelBody, new[] { names[k] + "  " + val + "\n" + bar, lv < UpMax[k] ? null : L("Son seviye", "Max level") }, w, false, k, b);
                }
            }
            else if (panelTab == "inn")
            {
                float[] w = { 0.62f, 0.38f }; int open = 0; foreach (var r in rooms) if (r.unlocked) open++;
                Row(panelBody, new[] { L("Han", "Inn") + " · " + PlaceName(loc), null }, w, true, 0);
                Row(panelBody, new[] { L("Açık oda", "Open rooms"), open + "/6" }, w, false, 0);
                Row(panelBody, new[] { L("Gecelik", "Per night"), Fmt(RoomPrice) }, w, false, 1);
                Row(panelBody, new[] { L("Çay + bahşiş", "Tea + tip"), Open("tea") ? Fmt(TeaTip) : "-" }, w, false, 2);
                Row(panelBody, new[] { loc == 1 ? L("Yamaç paraşütü komisyonu", "Paragliding commission") : L("Balon turu komisyonu", "Balloon tour commission"), Open("bal") ? Fmt(BalCom) : "-" }, w, false, 3);
                Row(panelBody, new[] { L("Serpme kahvaltı", "Turkish breakfast"), Open("kah") ? Fmt(KahPrice) : "-" }, w, false, 4);
                Row(panelBody, new[] { loc == 1 ? L("Termal havuz girişi", "Thermal pool entry") : L("Hamam", "Turkish bath"), Open("ham") ? Fmt(HamPrice) : "-" }, w, false, 5);
                Row(panelBody, new[] { loc == 1 ? L("Denizli havlusu", "Denizli towel") : L("Kilim", "Kilim"), Open("kil") ? Fmt(KilPrice) : "-" }, w, false, 6);
                Row(panelBody, new[] { L("Ağırlanan misafir", "Guests hosted"), S.served.ToString() }, w, false, 7);
                Row(panelBody, new[] { L("Seviye", "Level"), Mathf.Min(LevelOf(S.xp), 1923) + "/1923" }, w, false, 8);
            }
            else if (panelTab == "how")
            {
                Para(panelBody, L("Nasıl oynanır", "How to play"), 42);
                Para(panelBody, L("• Ekrana dokun ve sürükle: hancı o yöne yürür. İki parmakla yakınlaştır.\n• Masanın arkasında dur: sıradaki misafirin kaydı yapılır, gecelik masadaki desteye düşer.\n• Destenin üstüne yürü: para kasana geçer.\n• Misafir çıkınca odaya gir: halka dolunca oda temizlenir.\n• Yerdeki karelere basınca paran oraya akar: oda, çay ocağı, personel, avlu açılır.\n• Çay ocağından ya da mutfaktan tepsiye al, isteyen misafire götür.\n• Sağ üstteki düğme oyunu durdurur; geliştirmeler ve ayarlar oradadır.",
                                       "• Touch and drag: the innkeeper walks that way. Pinch to zoom.\n• Stand behind the desk: the next guest checks in and pays onto the desk.\n• Walk over a cash stack to collect it.\n• When a guest leaves, step into the room: it's clean when the ring fills.\n• Stand on a floor square to spend money there: rooms, tea corner, staff, the yard.\n• Take tea or breakfast onto your tray and bring it to whoever asks.\n• The top-right button pauses the game; upgrades and settings are there."), 32);
                Wide(panelBody, L("Rehberi baştan göster", "Show the guide again"), Blue, Color.white, () => { PlayerPrefs.SetInt("ks_guide", 0); guideStep = 0; ClosePanel(); });
            }
            else DrawSettings(panelBody, RenderPanel);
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
            if (eraseTaps > 0) { eraseT -= dt; if (eraseT <= 0) { eraseTaps = 0; if (state == "menu") RenderMenu(); else if (state == "pause") RenderPanel(); } }
            if (state != "play" && state != "pause") return;
            coinText.text = Fmt(S.money);
            coinPulse = Mathf.Max(0, coinPulse - dt * 3f); coinIcon.localScale = Vector3.one * (1f + coinPulse * 0.25f);
            int lv = LevelOf(S.xp); float a = 30f * (lv - 1) * (lv - 1), b = 30f * lv * lv;
            lvlText.text = L("Seviye ", "Level ") + Mathf.Min(lv, 1923) + "/1923";
            xpFill.rectTransform.sizeDelta = new Vector2(270f * Mathf.Clamp01((S.xp - a) / (b - a)), 14);
            bool career = IsCareer(S.mode); goalBox.gameObject.SetActive(career);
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
