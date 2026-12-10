using UnityEngine;
using UnityEngine.UI;

namespace Kervansaray
{
    // Step-by-step guide for a new innkeeper: a card at the bottom, a bouncing arrow over the spot,
    // "Rehberi atla" on the card. Shown once; Settings / How to play can show it again.
    public partial class Game
    {
        int guideStep = -1; float guideT; bool cleanedByPlayer;
        RectTransform guideCard; Text guideText; Transform guideArrow;

        void BuildGuideUI()
        {
            var card = Box(hudPanel.transform, new Vector2(0.5f, 0), new Vector2(0, 430), new Vector2(980, 190), new Color(0.13f, 0.2f, 0.3f, 0.94f), round);
            guideCard = card.rectTransform;
            Box(card.transform, new Vector2(0, 0.5f), new Vector2(8, 0), new Vector2(10, 160), new Color(0.79f, 0.64f, 0.29f), null);
            guideText = Label(card.transform, "", 34, new Vector2(0.5f, 0.5f), new Vector2(-110, 4), Color.white, 700, TextAnchor.MiddleLeft, FontStyle.Bold);
            guideText.rectTransform.sizeDelta = new Vector2(700, 160);
            var skip = Btn(card.transform, "", new Vector2(1, 0.5f), new Vector2(-120, 0), new Vector2(210, 84), new Color(0.27f, 0.37f, 0.53f), Color.white, EndGuide, 26);
            skip.GetComponentInChildren<Text>().text = "";
            guideSkip = skip;
            card.gameObject.SetActive(false);
            guideStep = PlayerPrefs.GetInt("ks_guide", 0) >= 99 ? 99 : 0;
        }
        Button guideSkip;

        void EndGuide()
        {
            guideStep = 99; PlayerPrefs.SetInt("ks_guide", 99); PlayerPrefs.Save();
            if (guideCard != null) guideCard.gameObject.SetActive(false);
            if (guideArrow != null) guideArrow.gameObject.SetActive(false);
        }

        void UpdateGuide(float dt)
        {
            if (guideStep < 0 || guideStep >= 99 || S == null) { if (guideCard != null) guideCard.gameObject.SetActive(false); if (guideArrow != null) guideArrow.gameObject.SetActive(false); return; }
            if (guideArrow == null)
            {
                var g = new GameObject("rehber-ok"); g.transform.SetParent(dyn, false); guideArrow = g.transform;
                var c = Art.Cone(g.transform, new Vector3(0, 0, 0), 0.45f, 0.9f, Art.Tint("Flat", new Color(1f, 0.78f, 0.2f)), 16);
                c.transform.localRotation = Quaternion.Euler(180, 0, 0); c.transform.localPosition = new Vector3(0, 0.9f, 0);
                Art.Glow(g.transform, new Color(1f, 0.8f, 0.3f, 0.5f), 1.4f);
            }
            guideT += dt;
            string text = null; Vector3? at = null; bool next = false;
            switch (guideStep)
            {
                case 0:
                    text = L("Masanın arkasına geç: sıradaki misafirin kaydını yap.", "Step behind the desk to check in the next guest.");
                    at = V(0, 1.15f); next = S.served >= 1; break;
                case 1:
                    text = L("Misafir geceliği masaya bıraktı. Parayı toplamak için destenin üstüne yürü.", "The guest paid at the desk. Walk over the cash to collect it.");
                    at = pileDesk.pos; next = pileDesk.amount <= 0; break;
                case 2:
                    text = L("Misafir çıkınca oda dağılır. Odaya gir, halka dolunca oda temizlenir.", "When a guest leaves, the room is a mess. Step in; it's clean when the ring fills.");
                    Room dirty = null; foreach (var r in rooms) if (r.dirty) { dirty = r; break; }
                    at = dirty != null ? V(dirty.s * 5.4f, dirty.zc) : V(-5.4f, -2.6f); next = cleanedByPlayer; break;
                case 3:
                    text = L("Paranla yeni yer aç: kareye bas, para oraya aksın.", "Open new places: stand on a square and your money flows in.");
                    PadV pv = null; foreach (var p in pads) if (p.go.activeSelf) { pv = p; break; }
                    if (pv != null) at = pv.go.transform.position;
                    float paid = 0; foreach (var v in S.paid) paid += v; next = paid > 0; break;
                case 4:
                    text = L("Sağ üstteki düğme oyunu durdurur. Geliştirmeler, nasıl oynanır ve ayarlar orada.", "The top-right button pauses the game. Upgrades, how to play and settings are there.");
                    next = guideT > 7f; break;
                default: EndGuide(); return;
            }
            if (next) { guideStep++; guideT = 0; Sfx.I.Play("pop", 0.5f); if (guideStep > 4) { EndGuide(); Toast(L("Hanın hayırlı olsun!", "Good luck with your inn!")); } return; }
            guideCard.gameObject.SetActive(true); hint.gameObject.SetActive(false);
            guideText.text = text;
            guideSkip.GetComponentInChildren<Text>().text = L("Rehberi atla", "Skip guide");
            guideArrow.gameObject.SetActive(at.HasValue);
            if (at.HasValue) guideArrow.position = at.Value + Vector3.up * (2.6f + Mathf.Abs(Mathf.Sin(time * 3f)) * 0.5f);
        }
    }
}
