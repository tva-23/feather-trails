using UnityEngine;
using UnityEngine.InputSystem;
using System.IO;
using System.Collections.Generic;
public class FieldBook : MonoBehaviour
{
    public enum Page
    {
        Welcome,
        Walk,
        Pause,
        Journal,
        Inspect,
        Confirm
    }
    public TimeOfDayManager lighting;
    public Page page;
    public bool playing => page == Page.Walk;
    public Songbird[] birds;
    public AudioClip shutter;
    public Ranger ranger;
    [System.NonSerialized]
    public Dictionary<int, Texture2D> photos = new();
    public string Folder { get; set; }
    void Awake() => Folder = Path.Combine(Application.persistentDataPath, "BirdPhotos");
    string FileOf(int id) => Path.Combine(Folder, id + ".jpg");
    int selected;
    bool credits;
    Page back;
    float flash, until, volume;
    string note = "";
    Vector2 scroll;
    AudioSource sound;
    void Start()
    {
        sound = GetComponent<AudioSource>();
        AudioListener.volume = volume = PlayerPrefs.GetFloat("ReserveVolume", .68f);
        foreach (var b in birds)
            try
            {
                if (!File.Exists(FileOf(b.id)))
                    continue;
                var t = new Texture2D(2, 2);
                if (t.LoadImage(File.ReadAllBytes(FileOf(b.id))))
                    photos[b.id] = t;
                else
                    Destroy(t);
            }
            catch (IOException e)
            {
                Debug.LogWarning(e.Message);
            }
        Open(Page.Welcome);
    }
    void OnDestroy()
    {
        Time.timeScale = 1;
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
        foreach (var t in photos.Values)
            Destroy(t);
    }
    public void Open(Page p)
    {
        if (p == Page.Journal && page != Page.Inspect)
            back = page;
        credits = false;
        page = p;
        Time.timeScale = playing ? 1 : 0;
        Cursor.visible = !playing;
        Cursor.lockState = playing ? CursorLockMode.Locked : CursorLockMode.None;
    }
    void Update()
    {
        flash = Mathf.Max(0, flash - Time.unscaledDeltaTime * 3);
        var k = Keyboard.current;
        if (k == null)
            return;
        if (k.jKey.wasPressedThisFrame && page != Page.Confirm)
            Open(page == Page.Journal || page == Page.Inspect ? back : Page.Journal);
        if (k.escapeKey.wasPressedThisFrame)
            Open(page switch { Page.Pause => Page.Walk, Page.Walk => Page.Pause, Page.Inspect => Page.Journal,
                               Page.Journal => back,
                               _ => Page.Welcome });
    }
    public Songbird Target()
    {
        var cam = ranger.eye;
        Songbird best = null;
        float score = .28f;
        foreach (var b in birds)
        {
            if (!b.Visible || !b.isActiveAndEnabled)
                continue;
            Vector3 p = cam.WorldToViewportPoint(b.Focus);
            if (p.z < .48f || p.z > 27 || Vector3.Distance(cam.transform.position, b.Focus) > 27)
                continue;
            float radius = .24f / (p.z * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * .5f) * 2);
            float err = new Vector2((p.x - .5f) * cam.aspect, p.y - .5f).magnitude;
            if (radius < .012f || err >= score || err + radius > .49f)
                continue;
            var origin = cam.transform.position;
            if (Physics.Linecast(origin, b.Focus) || Physics.Linecast(origin, b.Focus + Vector3.up * .085f))
                continue;
            best = b;
            score = err;
        }
        return best;
    }
    // Compare the subject crop with the same frame rendered without the bird.
    // This also catches alpha-tested leaves and instanced plants with no collider.
    bool VisibleInPhoto(Songbird bird, Texture2D image, RenderTexture rt)
    {
        var cam = ranger.eye;
        var center = cam.WorldToScreenPoint(bird.Focus);
        int radius = Mathf.CeilToInt(.17f * rt.height /
                                     (center.z * 2 * Mathf.Tan(cam.fieldOfView * Mathf.Deg2Rad * .5f)));
        int size = Mathf.Clamp(2 * radius, 8, Mathf.Min(rt.width, rt.height));
        int x = Mathf.Clamp((int)center.x - size / 2, 0, rt.width - size);
        int y = Mathf.Clamp((int)center.y - size / 2, 0, rt.height - size);
        var skin = bird.model.GetComponentInChildren<SkinnedMeshRenderer>();
        if (!skin || !skin.enabled)
            return false;
        var crop = new Texture2D(size, size, TextureFormat.RGB24, false);
        try
        {
            skin.enabled = false;
            RenderTexture.active = null;
            cam.Render();
            RenderTexture.active = rt;
            crop.ReadPixels(new Rect(x, y, size, size), 0, 0);
            var sample = image.GetPixels(x, y, size, size);
            var empty = crop.GetPixels();
            int changed = 0;
            for (int i = 0; i < sample.Length; i++)
            {
                var d = sample[i] - empty[i];
                if (Mathf.Abs(d.r) + Mathf.Abs(d.g) + Mathf.Abs(d.b) > .16f)
                    changed++;
            }
            return changed > sample.Length * .18f;
        }
        finally
        {
            skin.enabled = true;
            Destroy(crop);
        }
    }
    public void Snap()
    {
        var b = Target();
        flash = .63f;
        until = Time.unscaledTime + 2.6f;
        sound.PlayOneShot(shutter);
        if (!b)
        {
            note = "Nothing in focus  •  Aim closer to the centre";
            return;
        }
        if (photos.ContainsKey(b.id))
        {
            note = b.name + "  •  Already in your journal";
            return;
        }
        var cam = ranger.eye;
        var prior = cam.targetTexture;
        var active = RenderTexture.active;
        int width = 1280, height = Mathf.Clamp(Mathf.RoundToInt(width / cam.aspect), 512, 1600);
        var rt = RenderTexture.GetTemporary(width, height, 24);
        var image = new Texture2D(width, height, TextureFormat.RGB24, false);
        try
        {
            cam.targetTexture = rt;
            cam.Render();
            RenderTexture.active = rt;
            image.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            image.Apply();
            if (!VisibleInPhoto(b, image, rt))
            {
                Destroy(image);
                note = "View obstructed  •  Try a different angle";
                return;
            }
            Directory.CreateDirectory(Folder);
            File.WriteAllBytes(FileOf(b.id), image.EncodeToJPG(91));
            photos.Add(b.id, image);
            note = photos.Count == birds.Length ? "Collection complete!" : "New sighting  •  " + b.name;
        }
        catch (System.Exception e)
        {
            Destroy(image);
            note = "Photo could not be saved";
            Debug.LogWarning(e.Message);
        }
        finally
        {
            cam.targetTexture = prior;
            RenderTexture.active = active;
            RenderTexture.ReleaseTemporary(rt);
        }
    }
    void ResetBook()
    {
        try
        {
            foreach (var b in birds)
                if (File.Exists(FileOf(b.id)))
                    File.Delete(FileOf(b.id));
            foreach (var t in photos.Values)
                Destroy(t);
            photos.Clear();
            Open(Page.Welcome);
        }
        catch (IOException e)
        {
            Debug.LogWarning(e.Message);
        }
    }
    readonly Color ink = new(.055f, .19f, .16f), paper = new(.99f, .956f, .84f), gold = new(1, .77f, .35f);
    void Box(Rect r, Color c)
    {
        GUI.color = c;
        GUI.DrawTexture(r, Texture2D.whiteTexture);
        GUI.color = Color.white;
    }
    void Label(Rect r, string value, int size, Color c, bool bold = false, bool center = false)
    {
        var style = new GUIStyle(GUI.skin.label) { fontSize = size,
                                                   alignment = center ? TextAnchor.MiddleCenter
                                                                      : TextAnchor.MiddleLeft,
                                                   fontStyle = bold ? FontStyle.Bold : FontStyle.Normal };
        style.normal.textColor = c;
        GUI.Label(r, value, style);
    }
    bool Btn(Rect r, string text, bool hot = false)
    {
        bool hover = r.Contains(Event.current.mousePosition);
        Box(r, hover ? gold : hot ? new Color(.97f, .71f, .31f) : new Color(.12f, .31f, .25f));
        Label(r, text, 17, hot || hover ? ink : paper, true, true);
        return GUI.Button(r, "", GUIStyle.none);
    }
    void OnGUI()
    {
        float s = Mathf.Min(Screen.width / 1120f, Screen.height / 680f), w = Screen.width / s,
              h = Screen.height / s;
        GUI.matrix = Matrix4x4.Scale(new Vector3(s, s, 1));
        float x = w * .5f, y = h * .5f;
        var full = new Rect(0, 0, w, h);
        var dark = new Color(.025f, .105f, .09f, .87f);
        string count = photos.Count + "  /  " + birds.Length;
        if (playing)
        {
            Box(new Rect(22, 22, 266, 45), dark);
            Label(new Rect(37, 22, 244, 45), "J    FIELD NOTES     " + count, 15, paper, true);
            var b = Target();
            var c = b ? gold : Color.white;
            if (ranger.zoom)
            {
                foreach (int a in new[] { -1, 1 })
                    foreach (int d in new[] { -1, 1 })
                    {
                        Box(new Rect(x + a * 234 - (a > 0 ? 45 : 0), y + d * 154, 48, 3), c);
                        Box(new Rect(x + a * 234, y + d * 154 - (d > 0 ? 45 : 0), 3, 48), c);
                    }
                Label(new Rect(x - 70, y + 170, 140, 30), "3×    •    FOCUS", 15, c, true, true);
            }
            Box(new Rect(x - 8, y - 1, 16, 2), c);
            Box(new Rect(x - 1, y - 8, 2, 16), c);
            if (b || ranger.stealth)
            {
                var status = new Rect(x - 112, y + (ranger.zoom ? -213 : 44), 224, 34);
                Box(status, dark);
                Label(status, b ? (photos.ContainsKey(b.id) ? b.name : "In focus") : "Moving quietly", 17, c,
                      true, true);
            }
            if (Time.unscaledTime < until)
            {
                Box(new Rect(x - 230, h - 85, 460, 48), dark);
                Label(new Rect(x - 230, h - 85, 460, 48), note, 17, paper, true, true);
            }
            if (flash > 0)
                Box(full, new Color(1, 1, 1, flash));
            return;
        }
        Box(full, new Color(.02f, .09f, .08f, .23f));
        if (page == Page.Journal || page == Page.Inspect)
        {
            var left = x - 510;
            Box(new Rect(left, y - 310, 1020, 620), paper);
            Box(new Rect(left + 10, y - 310, 6, 620), gold);
            Label(new Rect(left + 40, y - 288, 650, 55),
                  page == Page.Inspect ? birds[selected].name : "Field journal", 37, ink, true);
            Label(new Rect(left + 630, y - 284, 230, 46), count + "    SPECIES", 17, ink, true);
            if (Btn(new Rect(left + 864, y - 283, 116, 40), "Back"))
            {
                Open(page == Page.Inspect ? Page.Journal : back);
                return;
            }
            Box(new Rect(left + 40, y - 222, 940, 5), new Color(.86f, .83f, .72f));
            Box(new Rect(left + 40, y - 222, 940f * photos.Count / birds.Length, 5), ink);
            if (page == Page.Inspect)
            {
                GUI.DrawTexture(new Rect(left + 40, y - 198, 940, 480), photos[selected],
                                ScaleMode.ScaleToFit);
                return;
            }
            scroll = GUI.BeginScrollView(new Rect(left + 36, y - 200, 962, 486), scroll,
                                         new Rect(0, 0, 940, 3 * 183));
            foreach (var bird in birds)
            {
                int i = bird.id;
                float a = 4 + i % 4 * 236, d = i / 4 * 183;
                Box(new Rect(a, d, 222, 169), Color.white);
                var r = new Rect(a + 7, d + 7, 208, 122);
                Box(r, new Color(.83f, .87f, .77f));
                bool seen = photos.TryGetValue(i, out var t);
                if (seen)
                {
                    GUI.DrawTexture(r, t, ScaleMode.ScaleToFit);
                    if (GUI.Button(new Rect(a, d, 222, 169), "", GUIStyle.none))
                    {
                        selected = i;
                        Open(Page.Inspect);
                    }
                }
                else
                    Label(r, "?", 44, new Color(.47f, .58f, .45f), true, true);
                Label(new Rect(a + 11, d + 130, 205, 36),
                      (i + 1).ToString("00") + "    " + (seen ? bird.name : "Undiscovered"), 16, ink, true);
            }
            GUI.EndScrollView();
            return;
        }
        float l = 52, top = y - 280;
        Box(new Rect(l, top, 400, 560), dark);
        Box(new Rect(l, top, 400, 5), gold);
        l += 30;
        Label(new Rect(l, top + 30, 340, 26), "W I L L O W    V A L L E Y     /     " + count, 14, gold,
              true);
        Label(new Rect(l, top + 55, 360, 68),
              page == Page.Confirm   ? "Clear journal?"
              : page == Page.Welcome ? "Feather Trails"
                                     : "Taking a break",
              40, paper, true);
        if (credits)
        {
            Label(new Rect(l, top + 116, 355, 306),
                  "Nature and lamp  /  Kenney\nBird  /  mess110\nButterfly  /  Čestmír Dammer\nSky  /  " +
                      "NotJ0seph\nWater  /  Chip Dorozhkin\n\nStream Sounds  /  kurt, CC BY " +
                      "3.0\nopengameart.org/content/stream-sounds\ncreativecommons.org/licenses/by/3.0/",
                  15, paper);
            if (Btn(new Rect(l, top + 440, 340, 50), "Back", true))
                credits = false;
            return;
        }
        if (page == Page.Confirm)
        {
            Label(new Rect(l, top + 134, 340, 60), "Permanently delete all bird photos?", 17, paper);
            if (Btn(new Rect(l, top + 220, 340, 48), "Keep my photos", true))
                Open(Page.Welcome);
            if (Btn(new Rect(l, top + 280, 340, 48), "Delete photos"))
                ResetBook();
            return;
        }
        if (Btn(new Rect(l, top + 144, 340, 48), page == Page.Welcome ? "Explore the valley" : "Resume",
                true))
            Open(Page.Walk);
        if (Btn(new Rect(l, top + 202, 340, 46), "Field journal"))
            Open(Page.Journal);
        if (Btn(new Rect(l, top + 258, 340, 46), page == Page.Welcome ? "Reset progress" : "Main menu"))
            Open(page == Page.Welcome ? Page.Confirm : Page.Welcome);
        if (Btn(new Rect(l, top + 314, 340, 46), "Quit"))
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
        Label(new Rect(l, top + 373, 160, 40), "Sound", 17, paper);
        float v = GUI.HorizontalSlider(new Rect(l + 90, top + 388, 248, 23), volume, 0, 1);
        if (v != volume)
        {
            volume = AudioListener.volume = v;
            PlayerPrefs.SetFloat("ReserveVolume", v);
            PlayerPrefs.Save();
        }
        if (page == Page.Pause)
        {
            Label(new Rect(l, top + 411, 340, 32), "Time of Day     [T]", 17, paper);
            if (Btn(new Rect(l, top + 449, 165, 40), "Daylight", !lighting.Sunset))
                lighting.Select(false);
            if (Btn(new Rect(l + 175, top + 449, 165, 40), "Sunset", lighting.Sunset))
                lighting.Select(true);
        }
        else
            Label(new Rect(l, top + 410, 355, 86),
                  "WASD   Move      Shift   Run      Ctrl   Sneak\nRight click   Zoom     Left click   " +
                      "Photograph\nJ   Journal    Esc   Pause    T   Time of Day",
                  16, paper);
        if (Btn(new Rect(l, top + 505, 340, 34), "Credits"))
            credits = true;
    }
}
