using System; using System.Collections.Concurrent; using System.Threading; using UnityEngine;
namespace TwinPenguin
{
    /// <summary>Voice chat of a room: everybody can talk and listen at the same time. Sits on the listener, so it hears what the phone plays (to take it out of the microphone sound) and adds the friends' voices. Nothing is recorded or stored.</summary>
    public class Voice : MonoBehaviour
    {
        public enum Mic { Off, Asking, On, Denied, Broken } public static Voice I; public Mic mic; /// <summary>How much the friends are talking right now, 0 to 1: the music gets quieter.</summary>
        public static float Duck; readonly VoicePlayer[] who = new VoicePlayer[Net.Most]; readonly ConcurrentQueue<byte[]> inbox = new ConcurrentQueue<byte[]>(); readonly SoundPipe heard = new SoundPipe(15), played = new SoundPipe(15); Thread work; volatile bool run, open, fresh; volatile int rate = 48000; float[] mix = new float[0]; float sum, step; int cnt; float quiet; int lastCount; public bool Running => run;
        /// <summary>True while the own voice is being sent.</summary>
        public bool Talking => open && talks; volatile bool talks; public int sentPackets; public string Info => $"mic {mic} {how} talks {talks} sent {sentPackets} echo {echoSeen:0.00} delay {echoAt} ms work {cost:0.0}% problem '{problem}'"; volatile string how = "", problem = ""; volatile float echoSeen, cost; volatile int echoAt;
        public static Voice Get() { if (!I) { I = Game.I.cam.gameObject.AddComponent<Voice>(); } return I; }
        void Awake() { rate = AudioSettings.outputSampleRate; AudioSettings.OnAudioConfigurationChanged += Config; } void OnDestroy() { AudioSettings.OnAudioConfigurationChanged -= Config; End(); if (I == this) I = null; } void Config(bool device) => rate = AudioSettings.outputSampleRate;

        // ------------------------------------------------------------ switches
        /// <summary>Called when a room was entered. The microphone comes back only when the player switched it on before and the phone still allows it.</summary>
        public void Begin() { if (!run) { while (inbox.TryDequeue(out _)) { } for (int i = 0; i < who.Length; i++) who[i] = new VoicePlayer { volume = Rpg.D.voice }; run = true; Link.Voice = p => { if (inbox.Count < 400) inbox.Enqueue(p); }; work = new Thread(Work) { IsBackground = true, Name = "voice", Priority = System.Threading.ThreadPriority.AboveNormal }; work.Start(); } if (mic == Mic.Off && Rpg.D.mic && Allowed) Open(); }
        public string LastInfo = ""; public void End() { if (run) { LastInfo = Info; for (int i = 0; i < who.Length; i++) if (who[i] != null && who[i].packets > 0) LastInfo += $"; friend {i}: {Friend(i)}"; } Link.Voice = null; Close(); mic = Mic.Off; run = false; if (work != null && work.IsAlive) work.Join(300); work = null; for (int i = 0; i < who.Length; i++) who[i] = null; Duck = 0; }
        public void Fresh(int id) { if (run && id >= 0 && id < who.Length) who[id] = new VoicePlayer { volume = Volume(id) }; } float Volume(int id) { var m = Net.I ? Net.I.Find(id) : null; return m != null && m.muted ? 0 : Rpg.D.voice; } public void Volumes() { for (int i = 0; i < who.Length; i++) if (who[i] != null) who[i].volume = Volume(i); } public void Mute(Mate m) { m.muted = !m.muted; Volumes(); }
        /// <summary>How loud a friend talks right now.</summary>
        public float Level(int id) => run && who[id] != null && !(Net.I.Find(id)?.muted ?? true) ? who[id].level : 0; public string Friend(int id) => who[id] == null ? "" : $"packets {who[id].packets} broke {who[id].late} reserve {who[id].Reserve:0} ms";
        public void Toggle() { if (mic == Mic.On || mic == Mic.Asking) { Close(); mic = Mic.Off; Rpg.D.mic = false; Rpg.Save(); return; } Rpg.D.mic = true; Rpg.Save(); if (Allowed) Open(); else Ask(); }
#if UNITY_ANDROID && !UNITY_EDITOR
        static bool Allowed => UnityEngine.Android.Permission.HasUserAuthorizedPermission(UnityEngine.Android.Permission.Microphone);
        void Ask() { mic = Mic.Asking; var c = new UnityEngine.Android.PermissionCallbacks(); c.PermissionGranted += _ => { if (mic == Mic.Asking) { if (run) Open(); else mic = Mic.Off; } }; c.PermissionDenied += _ => { if (mic == Mic.Asking) mic = Mic.Denied; Rpg.D.mic = false; }; UnityEngine.Android.Permission.RequestUserPermission(UnityEngine.Android.Permission.Microphone, c); }
        AndroidJavaClass java; IntPtr cls, idCount, idState; Unity.Collections.NativeArray<byte> ring; int took; float[] file; double t0; int gave; bool Native => java != null;
        void OpenMic() { string f = App.Arg("-say"); if (!string.IsNullOrEmpty(f) && f.EndsWith(".wav")) { if (file == null) file = Wav.Load(f); t0 = Clock64.Ms; gave = 0; return; } /* only in the speed-test build */ try { if (java == null) { var j = new AndroidJavaClass("com.twinpenguin.voice.VoiceMic"); cls = AndroidJNI.NewGlobalRef(j.GetRawClass()); idCount = AndroidJNI.GetStaticFieldID(cls, "count", "I"); idState = AndroidJNI.GetStaticFieldID(cls, "state", "I"); using var b = j.GetStatic<AndroidJavaObject>("buf"); ring = AndroidJNI.GetDirectByteBuffer(b.GetRawObject()); java = j; } java.CallStatic("start"); took = 0; } catch (Exception e) { Debug.LogWarning("microphone: " + e.Message); mic = Mic.Broken; } }
        void CloseMic() { try { java?.CallStatic("stop"); } catch (Exception) { } }
        void Grab() { if (!open) return; if (file != null) { int n = (int)((Clock64.Ms - t0) * 16); if (n - gave > 8000) gave = n - 1600; for (; gave < n; gave++) heard.Put(file[gave % file.Length]); return; } if (java == null) return; int c = AndroidJNI.GetStaticIntField(cls, idCount); if (c < took) took = 0; if (c - took > 8000) took = c - 1600; var s = ring.Reinterpret<short>(1); for (; took < c; took++) heard.Put(s[took & 16383] / 32768f); }
        bool Dead => java != null && java.GetStatic<int>("state") == 2; string How => java?.GetStatic<string>("how"); static void Attach() => AndroidJNI.AttachCurrentThread(); static void Detach() => AndroidJNI.DetachCurrentThread();
        void Poll() { }
#else
        // on a computer: the normal microphone, or a sound file for tests
        static bool Allowed => true; void Ask() { } AudioClip clip; float[] tmp = new float[4096]; int at; float[] file; double t0; int gave; static void Attach() { } static void Detach() { } bool Dead => file == null && !clip; string How => file != null ? "file" : "computer";
        void OpenMic() { string f = App.Arg("-say"); if (f != null) { if (file == null) file = Wav.Load(f); t0 = Clock64.Ms; gave = 0; return; } if (App.Arg("-test") != null) { file = new float[16000]; t0 = Clock64.Ms; gave = 0; return; } /* tests never use the real microphone */ clip = Microphone.devices.Length > 0 ? Microphone.Start(null, true, 1, 16000) : null; at = 0; }
        void CloseMic() { if (clip) { Microphone.End(null); Destroy(clip); clip = null; } }
        void Grab() { if (!open || file == null) return; int c = (int)((Clock64.Ms - t0) * 16); if (c - gave > 8000) gave = c - 1600; for (; gave < c; gave++) heard.Put(file[gave % file.Length]); }
        void Poll() { if (!open || !clip) return; int p = Microphone.GetPosition(null); int n = (p - at + clip.samples) % clip.samples; if (n <= 0) return; if (tmp.Length < n) tmp = new float[n]; var part = n == tmp.Length ? tmp : new float[n]; clip.GetData(part, at); at = p; heard.Put(part, 0, n); }
#endif
        void Open() { Close(); mic = Mic.On; fresh = true; OpenMic(); if (mic != Mic.On) return; lastCount = 0; quiet = 0; open = true; }
        void Close() { if (open) { open = false; CloseMic(); } talks = false; }
        void OnApplicationPause(bool p) { if (!run) return; if (p) Close(); else if (mic == Mic.On) Open(); }   // never listens while the game is in the background

        void Update()
        {
            if (!run) { Duck = 0; return; } Poll(); float top = 0; for (int i = 0; i < who.Length; i++) top = Mathf.Max(top, Level(i)); Duck = Mathf.MoveTowards(Duck, top > .012f ? 1 : 0, Time.unscaledDeltaTime * (top > .012f ? 6 : 1.4f));
            if (open && (quiet += Time.unscaledDeltaTime) > 2) { quiet = 0; bool still = frames == lastCount; lastCount = frames; how = How ?? ""; if (Dead || still) { Close(); if (tries++ < 3) Open(); else { mic = Mic.Broken; tries = 0; } } else tries = 0; }
        }
        int tries; volatile int frames;

        // ------------------------------------------------------------ the voice thread
        void Work()
        {
            Attach(); try
            {
                var c = new VoiceCleaner(); var s = new VoiceSender { Send = p => { sentPackets++; Net.I?.Live(p); } }; var a = new float[VoiceCodec.N]; var b = new float[VoiceCodec.N]; bool was = false, sync = false; var watch = new System.Diagnostics.Stopwatch(); long since = Clock64.Ms; while (run)
                {
                    watch.Start(); try
                    {
                        while (inbox.TryDequeue(out var p)) if (p[0] < who.Length) who[p[0]]?.Push(p, 2, p.Length - 2); if (fresh) { fresh = false; heard.Drop(1 << 20); played.Drop(1 << 20); c = new VoiceCleaner { gain = c.gain }; sync = false; } Grab(); if (!open) { if (was) { s.Stop(); was = false; } heard.Drop(1 << 20); played.Drop(1 << 20); }
                        else while (heard.Count >= VoiceCodec.N) { was = true; if (!sync) { if (played.Count < 640) { if (heard.Count < 3200) break; } else played.Drop(played.Count - 640); sync = true; } else if (played.Count > 6400) played.Drop(played.Count - 640); int k = heard.Take(a, VoiceCodec.N); if (played.Count >= VoiceCodec.N) played.Take(b, VoiceCodec.N); else { Array.Clear(b, 0, b.Length); sync = false; } bool t = c.Frame(a, b, s.Next); s.Done(t); talks = t; echoSeen = c.echo; echoAt = c.delay * 20; frames++; }
                    }
                    catch (Exception e) { problem = e.GetType().Name + " " + e.Message; } watch.Stop(); if (Clock64.Ms - since > 1000) { cost = watch.ElapsedMilliseconds * 100f / (Clock64.Ms - since); since = Clock64.Ms; watch.Reset(); } Thread.Sleep(5);
                }
            }
            finally { Detach(); }
        }

        // ------------------------------------------------------------ the sound thread: everything the phone plays comes through here
        void OnAudioFilterRead(float[] d, int channels)
        {
            if (!run) { if (mute) Array.Clear(d, 0, d.Length); return; } if (mix.Length != d.Length) mix = new float[d.Length]; else Array.Clear(mix, 0, mix.Length); float k = 16000f / rate; for (int i = 0; i < who.Length; i++) who[i]?.Mix(mix, channels, k); ear?.Put(mix, channels, k); bool o = open;
            for (int i = 0; i < d.Length; i += channels) { float m = 0; for (int c = 0; c < channels; c++) { float x = d[i + c] + mix[i + c], a = x < 0 ? -x : x; if (a > .8f) { a = .8f + (a - .8f) / (1 + (a - .8f) * 4); x = x < 0 ? -a : a; } d[i + c] = x; m += x; } if (!o) continue; sum += m / channels; cnt++; step += k; if (step >= 1) { step -= 1; played.Put(sum / cnt); sum = 0; cnt = 0; } } if (mute) Array.Clear(d, 0, d.Length);
        }
        /// <summary>For tests: writes down only the friends' voices, or keeps the computer silent.</summary>
        public static Wav ear; public static bool mute;
        public class Wav
        {
            readonly SoundPipe p = new SoundPipe(21); float s; public void Put(float[] m, int ch, float k) { for (int i = 0; i < m.Length; i += ch) { s += k; if (s >= 1) { s -= 1; p.Put(m[i]); } } }
            public static float[] Load(string f) { var b = System.IO.File.ReadAllBytes(f); int i = 12; while (!(b[i] == 'd' && b[i + 1] == 'a' && b[i + 2] == 't')) i += 8 + BitConverter.ToInt32(b, i + 4); int n = Math.Min(BitConverter.ToInt32(b, i + 4), b.Length - i - 8) / 2; var x = new float[n]; for (int k = 0; k < n; k++) x[k] = BitConverter.ToInt16(b, i + 8 + 2 * k) / 32768f; return x; }
            public void Save(string f) { int n = p.Count; using var w = new System.IO.BinaryWriter(System.IO.File.Create(f)); w.Write(System.Text.Encoding.ASCII.GetBytes("RIFF")); w.Write(36 + n * 2); w.Write(System.Text.Encoding.ASCII.GetBytes("WAVEfmt ")); w.Write(16); w.Write((short)1); w.Write((short)1); w.Write(16000); w.Write(32000); w.Write((short)2); w.Write((short)16); w.Write(System.Text.Encoding.ASCII.GetBytes("data")); w.Write(n * 2); for (int i = 0; i < n; i++) w.Write((short)Mathf.Clamp(p.Look(i) * 32767, -32768, 32767)); }
        }
    }
}
