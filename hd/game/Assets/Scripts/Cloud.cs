using System; using System.Collections; using System.Collections.Generic; using System.Globalization; using System.Text; using UnityEngine; using UnityEngine.Networking;
namespace TwinPenguin
{
    /// <summary>Saves play numbers to the same Firebase project as the first version: one guest account per install and one record per player. It adds up on the phone and sends in batches, and never blocks the game.</summary>
    public class Cloud : MonoBehaviour
    {
        // These name the project, they are not secrets. The Firestore rules decide who may write what.
        const string Project = "twin-penguin-rush", Key = "AIzaSyCelIuGZdZ_JksuEmaksWoO4HREyKTyNw4", Package = "com.twinpenguin.twin_penguin_rush", Cert = "D5062C9FB67DAA19AC3B19A7593F71D32F1EE762";
        /// <summary>The first version of the game (Flutter) kept its guest account in this phone's app settings. Reading it keeps an updating player the same player.</summary>
        public static string Old(string key)
        {
#if UNITY_ANDROID && !UNITY_EDITOR
            try { using var u = new AndroidJavaClass("com.unity3d.player.UnityPlayer"); using var a = u.GetStatic<AndroidJavaObject>("currentActivity"); using var s = a.Call<AndroidJavaObject>("getSharedPreferences", "FlutterSharedPreferences", 0); return s.Call<string>("getString", "flutter." + key, "") ?? ""; } catch (Exception) { }
#endif
            return "";
        }
        public const string OldUid = "cloud.uid", OldRefresh = "cloud.refresh";
        [Serializable] class Pending { public int sessions, runs, meters, food, online, best, combo; public int[] maps = new int[3]; public string lastMap = ""; public bool isNew; }
        [Serializable] class Token { public string idToken, refreshToken, expiresIn, localId, id_token, refresh_token, expires_in, user_id; }
        static readonly string[] Maps = { "alpine", "jungle", "split" }; static Cloud I; Pending p; string uid, refresh, token; float until, wait; bool busy, ok;
        public static void Boot() { if (!Application.isMobilePlatform || I) return; I = new GameObject("Cloud").AddComponent<Cloud>(); DontDestroyOnLoad(I.gameObject); }
        void Awake() { uid = PlayerPrefs.GetString("cloud.uid", ""); refresh = PlayerPrefs.GetString("cloud.refresh", ""); if (uid.Length == 0) { uid = Old(OldUid); refresh = Old(OldRefresh); } try { p = JsonUtility.FromJson<Pending>(PlayerPrefs.GetString("cloud.pending", "")); } catch { } if (p == null || p.maps == null || p.maps.Length != 3) p = new Pending(); p.sessions++; Keep(); wait = 4; }
        void Keep() => PlayerPrefs.SetString("cloud.pending", JsonUtility.ToJson(p));
        /// <summary>One finished run, alone or in a race.</summary>
        public static void Run(int metres, int best, int coins, int combo, int map, bool online) { if (!I) return; var p = I.p; p.runs++; p.meters += Mathf.Max(0, metres); p.food += Mathf.Max(0, coins); if (online) p.online++; p.best = Mathf.Max(p.best, best, metres); p.combo = Mathf.Max(p.combo, combo); p.maps[map]++; p.lastMap = Maps[map]; I.Keep(); }
        void Update() { if ((wait -= Time.unscaledDeltaTime) > 0 || busy || p.sessions + p.runs == 0 || Game.I && Game.I.phase == Game.Phase.Play) return; wait = 60; StartCoroutine(Send()); }
        void OnApplicationPause(bool away) { if (away && !busy && p.sessions + p.runs > 0) StartCoroutine(Send()); }
        IEnumerator Send()
        {
            busy = true; ok = true; if (token == null || Time.realtimeSinceStartup > until) yield return SignIn(); if (ok)
            {
                var s = p; p = new Pending(); yield return Post($"https://firestore.googleapis.com/v1/projects/{Project}/databases/(default)/documents:commit", Commit(s), "application/json", true, null);
                if (!ok) { s.sessions += p.sessions; s.runs += p.runs; s.meters += p.meters; s.food += p.food; s.online += p.online; s.best = Mathf.Max(s.best, p.best); s.combo = Mathf.Max(s.combo, p.combo); for (int i = 0; i < 3; i++) s.maps[i] += p.maps[i]; if (p.lastMap.Length > 0) s.lastMap = p.lastMap; s.isNew |= p.isNew; p = s; } Keep(); PlayerPrefs.Save();
            }
            busy = false;
        }
        IEnumerator SignIn()
        {
            string got = null; if (uid.Length > 0 && refresh.Length > 0) { yield return Post($"https://securetoken.googleapis.com/v1/token?key={Key}", "grant_type=refresh_token&refresh_token=" + UnityWebRequest.EscapeURL(refresh), "application/x-www-form-urlencoded", false, t => got = t); if (ok) { var a = JsonUtility.FromJson<Token>(got); Take(a.id_token, a.refresh_token, a.expires_in, a.user_id); yield break; } if (code != 400 && code != 401 && code != 403) yield break; }
            yield return Post($"https://identitytoolkit.googleapis.com/v1/accounts:signUp?key={Key}", "{\"returnSecureToken\":true}", "application/json", false, t => got = t); if (!ok) yield break; var b = JsonUtility.FromJson<Token>(got); Take(b.idToken, b.refreshToken, b.expiresIn, b.localId); p.isNew = true;
        }
        void Take(string id, string re, string sec, string user) { token = id; refresh = re; uid = user; int.TryParse(sec, out int n); until = Time.realtimeSinceStartup + Mathf.Max(60, n - 120); PlayerPrefs.SetString("cloud.uid", uid); PlayerPrefs.SetString("cloud.refresh", refresh); }
        long code; IEnumerator Post(string url, string body, string type, bool auth, Action<string> done)
        {
            using var r = new UnityWebRequest(url, "POST") { uploadHandler = new UploadHandlerRaw(Encoding.UTF8.GetBytes(body)), downloadHandler = new DownloadHandlerBuffer(), timeout = 15 }; r.SetRequestHeader("Content-Type", type); r.SetRequestHeader("X-Android-Package", Package); r.SetRequestHeader("X-Android-Cert", Cert); if (auth) r.SetRequestHeader("Authorization", "Bearer " + token);
            yield return r.SendWebRequest(); code = r.responseCode; ok = r.result == UnityWebRequest.Result.Success; if (code == 401) token = null; if (ok) done?.Invoke(r.downloadHandler.text); else Debug.Log("cloud: sync postponed " + code);
        }
        static string Q(string s) { s = s ?? ""; if (s.Length > 60) s = s.Substring(0, 60); var b = new StringBuilder("\""); foreach (char c in s) if (c == '"' || c == '\\') b.Append('\\').Append(c); else if (c >= ' ') b.Append(c); return b.Append('"').ToString(); }
        string Commit(Pending s)
        {
            var f = new List<(string, string)> { ("appVersion", Application.version), ("locale", CultureInfo.CurrentCulture.Name), ("device", SystemInfo.deviceModel), ("android", SystemInfo.operatingSystem), ("leftSkin", Rpg.Fits[Rpg.D.outfit[0]].name), ("rightSkin", Rpg.Fits[Rpg.D.outfit[1]].name) }; if (s.lastMap.Length > 0) f.Add(("lastMap", s.lastMap)); string fields = string.Join(",", f.ConvertAll(x => $"\"{x.Item1}\":{{\"stringValue\":{Q(x.Item2)}}}")), mask = string.Join(",", f.ConvertAll(x => $"\"{x.Item1}\""));
            var t = new List<string> { "{\"fieldPath\":\"lastSeen\",\"setToServerValue\":\"REQUEST_TIME\"}" }; if (s.isNew) t.Add("{\"fieldPath\":\"createdAt\",\"setToServerValue\":\"REQUEST_TIME\"}"); void N(string k, int v, string how = "increment") { if (v > 0) t.Add($"{{\"fieldPath\":\"{k}\",\"{how}\":{{\"integerValue\":\"{v}\"}}}}"); } N("sessions", s.sessions); N("runs", s.runs); N("totalMeters", s.meters); N("totalFood", s.food); N("onlineMatches", s.online); N("bestScore", s.best, "maximum"); N("bestCombo", s.combo, "maximum"); for (int i = 0; i < 3; i++) N("mapRuns." + Maps[i], s.maps[i]);
            return $"{{\"writes\":[{{\"update\":{{\"name\":\"projects/{Project}/databases/(default)/documents/players/{uid}\",\"fields\":{{{fields}}}}},\"updateMask\":{{\"fieldPaths\":[{mask}]}},\"updateTransforms\":[{string.Join(",", t)}]}}]}}";
        }
    }
}
