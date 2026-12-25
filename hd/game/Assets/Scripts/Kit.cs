using System; using System.Collections.Generic; using UnityEngine;
namespace TwinPenguin
{
    /// <summary>Every model used in the world, with near and far meshes and its snow and jungle materials. Filled by the editor builder.</summary>
    public class Kit : ScriptableObject
    {
        [Serializable] public class Item { public string name; public Mesh near, far, mid; public Material[] nearSnow, farSnow, nearJungle, farJungle; public bool shadow = true; public Material[] Mats(bool isNear, Biome b) => b == Biome.Alpine ? (isNear ? nearSnow : farSnow) : (isNear ? nearJungle : farJungle); }
        public List<Item> items = new List<Item>(); public Material terrainAlpine, terrainJungle, waterAlpine, waterJungle, peaksAlpine, peaksJungle, isleGround, isleWater, isleCards, sky, rope, blob, fxSoft, fxSpark, fxFlake, bubble, ring; public Cubemap skyDay, skySunset; public GameObject penguin; public Material[] penguinMats; public Material feathers, gear, wool; public Font font, fontBold, fontIcons; public Sprite[] sprites; public AudioClip[] sounds;
        Dictionary<string, int> map; public int Id(string n) { if (map == null || map.Count != items.Count) { map = new Dictionary<string, int>(); for (int i = 0; i < items.Count; i++) map[items[i].name] = i; } return map.TryGetValue(n, out var k) ? k : throw new Exception("Kit has no " + n); }
        public Item Get(string n) => items[Id(n)];
        static Kit inst; public static Kit I => inst ? inst : inst = Resources.Load<Kit>("Kit");
        /// <summary>A plain object for something that moves or gets hit.</summary>
        public GameObject Spawn(string n, Biome b, Transform parent, bool near = true, bool shadows = true)
        {
            var it = Get(n); var g = new GameObject(n); g.transform.SetParent(parent, false); g.AddComponent<MeshFilter>().sharedMesh = near ? it.near : it.far; var r = g.AddComponent<MeshRenderer>(); r.sharedMaterials = it.Mats(near, b); r.shadowCastingMode = shadows ? UnityEngine.Rendering.ShadowCastingMode.On : UnityEngine.Rendering.ShadowCastingMode.Off; r.lightProbeUsage = UnityEngine.Rendering.LightProbeUsage.Off; return g;
        }
    }
}
