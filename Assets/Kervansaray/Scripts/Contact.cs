using UnityEngine;

namespace Kervansaray
{
    // "Bize yaz" address, written into Resources/contact.txt by the build from the FEEDBACK_MAIL repo variable.
    public static class Contact
    {
        static string mail;
        public static string Mail
        {
            get { if (mail == null) { var t = Resources.Load<TextAsset>("contact"); mail = t != null ? t.text.Trim() : ""; } return mail; }
        }
    }

    // In-app purchase of the one-time Full Version. The store builds wire this to the platform store
    // (StoreKit / Play Billing); until then it reports "not bought" and never unlocks anything by itself.
    public static class Store
    {
        public const string ProductId = "com.anduv.kervansaray.tamsurum";
        public static void Buy(System.Action<bool> done) { done?.Invoke(false); }
        public static void Restore(System.Action<bool> done) { done?.Invoke(false); }
    }
}
