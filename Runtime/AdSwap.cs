using UnityEngine;
using System;
using System.Collections;

// Nota per lo sviluppatore: Assicurati di aver importato https://github.com/gree/unity-webview prima di usare questo script.
namespace AdSwapNetwork
{
    public class AdSwap : MonoBehaviour
    {
        private static string _pubId;
        // Indirizzo finale: nessun redirect da seguire.
        private static string _baseUrl = "https://adswap.dev/ad";

        /// <summary>Se l'interstitial non e' pronto entro questo tempo, viene annullato.</summary>
        private const float LoadTimeoutSeconds = 5f;

        private static AdSwapInterstitial _current;

        // JS INJECTION: ci presentiamo come il bridge Android, cosi' adswap-sdk.js
        // sa come parlare con la WebView di Unity. Va eseguito a pagina CARICATA.
        private const string BridgeScript = @"
            (function () {
                if (window.webkit && window.webkit.messageHandlers && window.webkit.messageHandlers.unityControl) {
                    window.Unity = { call: function (m) { window.webkit.messageHandlers.unityControl.postMessage(m); } };
                }
                if (window.__adSwapBridge) return;
                window.__adSwapBridge = true;
                window.AdSwapAndroid = {
                    closeAd: function () { Unity.call('close'); },
                    adLoaded: function () { Unity.call('loaded'); },
                    adFailed: function (reason) { Unity.call('failed:' + reason); },
                    reportAd: function (id) { Unity.call('report:' + id); },
                    showInfoDialog: function (msg) { Unity.call('info:' + msg); }
                };
                window.open = function (url) { Unity.call('open:' + url); };
                // L'annuncio puo' essere gia' disegnato
                if (document.querySelector('[id^=""adswap-fs-""]')) Unity.call('loaded');
            })();
        ";

        public static void Initialize(string publisherId)
        {
            _pubId = publisherId;
            Debug.Log("[AdSwap SDK] Initialized");
        }

        // =========================================================
        // INTERSTITIAL CON CALLBACK
        // =========================================================
        /// <summary>
        /// onAdClosed viene chiamata SEMPRE, una volta sola: alla chiusura, oppure
        /// se l'annuncio non puo' essere mostrato (offline, no-fill, media rotto,
        /// timeout). E' quindi sicuro mettere in pausa il gioco prima della chiamata.
        /// </summary>
        public static void ShowInterstitial(string category = "any", string geo = null, Action onAdClosed = null)
        {
            if (string.IsNullOrEmpty(_pubId))
            {
                Debug.LogError("[AdSwap SDK] Error: You must call Initialize() first.");
                if (onAdClosed != null) onAdClosed(); // Rilascia il blocco del gioco anche in caso di errore
                return;
            }

            // Chiude un eventuale interstitial precedente (eseguendo la sua callback)
            if (_current != null) _current.Finish();

            // Crea un GameObject invisibile per ospitare la WebView
            GameObject adObject = new GameObject("AdSwap_Interstitial");
            DontDestroyOnLoad(adObject);
            AdSwapInterstitial ad = adObject.AddComponent<AdSwapInterstitial>();
            ad.OnClosed = onAdClosed;
            _current = ad;


            // Gestisce le callback in uscita dal JS
            ad.StartLoadTimeout(LoadTimeoutSeconds);
            try
            {
                WebViewObject webView = adObject.AddComponent<WebViewObject>();
                webView.Init(
                    cb: (msg) => {
                        if (ad.Finished || string.IsNullOrEmpty(msg)) return;
                        if (msg == "close") {
                            ad.Finish();
                        }
                        else if (msg == "loaded") {
                            // La dissolvenza è gestita dal CSS web.
                            ad.Loaded = true;
                        }
                        else if (msg.StartsWith("failed:")) {
                            Debug.LogWarning("[AdSwap SDK] Ad not shown: " + msg.Substring(7));
                            ad.Finish();
                        }
                        else if (msg.StartsWith("open:")) {
                            // SICUREZZA CLICK: Apre il link sul browser esterno del telefono
                            Application.OpenURL(msg.Substring(5));
                        }
                        else if (msg.StartsWith("info:")) {
                            // Unity non ha alert() nativi. Stampiamo in console per sicurezza
                            Debug.Log("[AdSwap SDK] About this Ad: " + msg.Substring(5));
                        }
                        else if (msg.StartsWith("report:")) {
                            // Ricevuto il tap sulla bandierina. Simula la conferma ed esegue il report.
                            string adId = msg.Substring(7);
                            webView.EvaluateJS("window.AdSwapSDK.executeReport('" + adId + "');");
                            Debug.Log("[AdSwap SDK] Report submitted for ad: " + adId);
                        }
                    },
                    err: (msg) => { if (!ad.Loaded) ad.Finish(); },
                    httpErr: (msg) => { if (!ad.Loaded) ad.Finish(); },
                    ld: (loadedUrl) => { if (!ad.Finished) webView.EvaluateJS(BridgeScript); },
                    enableWKWebView: true,
                    transparent: true
                );

                if (ad.Finished) return;
                // Il server filtra gli annunci per sistema operativo
                string platform = Application.platform == RuntimePlatform.IPhonePlayer ? "ios" : "android";

                // Costruisci URL (Il geo è opzionale: se è null, l'SDK JS ricaverà da solo la lingua del device!)
                string url = _baseUrl + "?pubId=" + Uri.EscapeDataString(_pubId) +
                    "&format=interstitial&category=" + Uri.EscapeDataString(category ?? "any") +
                    "&platform=" + platform + "&hostSdk=unity-1.0.4-rc.2";
                if (!string.IsNullOrEmpty(geo)) {
                    url += "&geo=" + Uri.EscapeDataString(geo);
                }

                // Riempi lo schermo intero
                webView.SetMargins(0, 0, 0, 0);
                webView.SetVisibility(true);
                if (!ad.Finished) webView.LoadURL(url);
            }
            catch (Exception)
            {
                if (ad.Finished) throw;
                ad.Finish();
                Debug.LogWarning("[AdSwap SDK] WebView initialization failed.");
            }
        }

        // =========================================================
        // BANNER (STUB TEMPORANEO)
        // =========================================================
        public static void ShowBanner(string category = "any", string geo = null)
        {
            Debug.LogWarning("[AdSwap SDK] Unity Native Banners coming soon. Please use ShowInterstitial() for now.");
        }
    }

    /// <summary>Stato di un interstitial: chiusura una sola volta e timeout di caricamento.</summary>
    internal class AdSwapInterstitial : MonoBehaviour
    {
        public Action OnClosed;
        public bool Loaded;
        public bool Finished { get; private set; }

        public void StartLoadTimeout(float seconds)
        {
            StartCoroutine(LoadTimeout(seconds));
        }

        private IEnumerator LoadTimeout(float seconds)
        {
            // Realtime: il gioco di solito ha Time.timeScale = 0
            yield return new WaitForSecondsRealtime(seconds);
            if (!Loaded) Finish();
        }

        public void Finish()
        {
            if (Finished) return;
            Finished = true;
            Action callback = OnClosed;
            OnClosed = null;
            Destroy(gameObject);
            // 🔥 LANCIA IL CALLBACK PER FAR RIPARTIRE IL GIOCO
            if (callback != null) callback();
        }
    }
}
