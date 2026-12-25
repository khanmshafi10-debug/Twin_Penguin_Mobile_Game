using System.IO; using System.Xml; using UnityEditor.Android;
/// <summary>Adds what the voice chat needs to the Android manifest. The microphone is optional: phones and TVs without one can still install the game, and the game asks before it is used.</summary>
public class VoicePermission : IPostGenerateGradleAndroidProject
{
    public int callbackOrder => 50; const string A = "http://schemas.android.com/apk/res/android";
    public void OnPostGenerateGradleAndroidProject(string path)
    {
        string f = Path.Combine(path, "src/main/AndroidManifest.xml"); var d = new XmlDocument(); d.Load(f); var root = d.DocumentElement;
        void Add(string tag, string name, string required) { foreach (XmlNode x in root.ChildNodes) if (x is XmlElement e && e.Name == tag && e.GetAttribute("name", A) == name) { if (required != null) e.SetAttribute("required", A, required); return; } var n = d.CreateElement(tag); n.SetAttribute("name", A, name); if (required != null) n.SetAttribute("required", A, required); root.AppendChild(n); }
        Add("uses-permission", "android.permission.RECORD_AUDIO", null); Add("uses-permission", "android.permission.MODIFY_AUDIO_SETTINGS", null); Add("uses-feature", "android.hardware.microphone", "false"); d.Save(f);
    }
}
