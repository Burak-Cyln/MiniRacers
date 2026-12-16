using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

// Tools > Build How To Play: replaces only the How to Play panel with the 2-page version
// (page 1 = track map with numbered notes, page 2 = powers), English + Turkish.
// Nothing else in the menu changes.
public static class HowToSetup
{
    static readonly Color Gold = new Color32(255, 211, 77, 255);
    static readonly Color Cream = new Color32(255, 246, 220, 255);

    [MenuItem("Tools/Build How To Play")]
    static void Build()
    {
        MainMenu mm = Object.FindFirstObjectByType<MainMenu>();
        if (mm == null || mm.toggles == null) { Debug.LogWarning("Open the MainMenu scene first."); return; }
        Canvas canvas = mm.toggles.GetComponentInParent<Canvas>().rootCanvas;

        int sibling = -1;
        if (mm.howToPanel != null)
        {
            sibling = mm.howToPanel.transform.GetSiblingIndex();
            Object.DestroyImmediate(mm.howToPanel);
        }

        RectTransform panel = Box(canvas.transform, "HowToPanel");
        Stretch(panel);
        if (sibling >= 0) panel.SetSiblingIndex(sibling);
        Image dim = panel.gameObject.AddComponent<Image>();
        dim.color = new Color(0f, 0f, 0f, 0.6f);   // blocks clicks on the menu behind

        RectTransform board = Box(panel, "Board");
        board.sizeDelta = new Vector2(1300f, 965f);
        Image bi = board.gameObject.AddComponent<Image>();
        bi.sprite = Load("Assets/img/Menu/HowToBoard.png");
        bi.preserveAspect = true;
        mm.howToPanel = panel.gameObject;
        mm.howToBoard = board;

        // Title in the middle of the ribbon (centred on the letters themselves)
        TMP_Text title = Lbl(board, "Title", "HOW TO PLAY", "NASIL OYNANIR", UiStyle.Title, 54, Cream, TextAlignmentOptions.CenterGeoAligned);
        Place(title.rectTransform, new Vector2(0.29f, 0.872f), new Vector2(0.71f, 0.952f));

        // ================= Page 1: the race =================
        RectTransform p1 = Box(board, "Page1_Race");
        Stretch(p1);

        RectTransform map = Box(p1, "Map");
        Place(map, new Vector2(0.065f, 0.33f), new Vector2(0.60f, 0.72f));
        Image mi = map.gameObject.AddComponent<Image>();
        mi.sprite = Load("Assets/img/Menu/HowToMap.png");
        mi.preserveAspect = true;
        mi.raycastTarget = false;

        string[,] notes =
        {
            { "START / FINISH", "5 laps. Finish first!", "BAŞLANGIÇ / BİTİŞ", "5 tur. İlk sen bitir!" },
            { "PIT IN", "Pit Lap: drive through the pit once (not on the last lap)!", "PİT GİRİŞİ", "Pit Lap: pitten bir kez geç (son turda olmaz)!" },
            { "PIT LANE", "Your car drives itself here.", "PİT YOLU", "Araban burada kendi kendine gider." },
            { "? BOX", "Drive through it for a random power.", "? KUTUSU", "Rastgele bir güç için içinden geç." },
            { "GRASS", "Slows you down. Stay on the road!", "ÇİM", "Seni yavaşlatır. Yolda kal!" }
        };
        Sprite knob = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
        const float top = 0.645f, step = 0.082f;   // same gap between every note
        for (int i = 0; i < 5; i++)
        {
            float y = top - i * step;
            RectTransform badge = Box(p1, "Badge" + (i + 1));
            badge.anchorMin = badge.anchorMax = new Vector2(0.638f, y);
            badge.sizeDelta = new Vector2(50f, 50f);
            Image bimg = badge.gameObject.AddComponent<Image>();
            bimg.sprite = knob;
            bimg.color = new Color32(255, 200, 40, 255);
            bimg.raycastTarget = false;
            Outline o = badge.gameObject.AddComponent<Outline>();
            o.effectColor = new Color32(35, 25, 15, 255);
            o.effectDistance = new Vector2(3f, -3f);
            TMP_Text n = Lbl(badge, "Num", (i + 1).ToString(), null, null, 32, new Color32(40, 25, 10, 255), TextAlignmentOptions.CenterGeoAligned);
            n.font = UiStyle.Heavy;
            Stretch(n.rectTransform);

            string en = "<color=#FFD34D><size=115%>" + notes[i, 0] + "</size></color>\n" + notes[i, 1];
            string tr = "<color=#FFD34D><size=115%>" + notes[i, 2] + "</size></color>\n" + notes[i, 3];
            TMP_Text t = Lbl(p1, "Note" + (i + 1), en, tr, UiStyle.Text, 20, Color.white, TextAlignmentOptions.MidlineLeft);
            t.enableAutoSizing = true; t.fontSizeMin = 15; t.fontSizeMax = 20;
            t.lineSpacing = -18f;
            Place(t.rectTransform, new Vector2(0.668f, y - step * 0.5f), new Vector2(0.935f, y + step * 0.5f));
        }

        TMP_Text warn = Lbl(p1, "Warning", "No Pit Lap = DISQUALIFIED!", "Pit Lap yoksa = DİSKALİFİYE!", UiStyle.Heading, 28, new Color32(255, 95, 85, 255), TextAlignmentOptions.Center);
        Place(warn.rectTransform, new Vector2(0.065f, 0.27f), new Vector2(0.60f, 0.325f));

        // Controls: header + one "key = action" chip per control
        TMP_Text ch = Lbl(p1, "ControlsTitle", "CONTROLS", "KONTROLLER", UiStyle.Heading, 26, Gold, TextAlignmentOptions.Center);
        Place(ch.rectTransform, new Vector2(0.3f, 0.215f), new Vector2(0.7f, 0.262f));

        RectTransform row = Box(p1, "ControlsRow");
        Place(row, new Vector2(0.06f, 0.135f), new Vector2(0.94f, 0.21f));
        HorizontalLayoutGroup hl = row.gameObject.AddComponent<HorizontalLayoutGroup>();
        hl.spacing = 9f;
        hl.childAlignment = TextAnchor.MiddleCenter;
        hl.childControlWidth = hl.childControlHeight = true;
        hl.childForceExpandWidth = false;
        hl.childForceExpandHeight = true;
        string[,] keys =
        {
            { "W / ↑", "GAS", "GAZ" },
            { "S / ↓", "BRAKE", "FREN" },
            { "A D / ← →", "STEER", "DİREKSİYON" },
            { "SPACE / E", "POWER", "GÜÇ" },
            { "ESC", "PAUSE", "DURAKLAT" }
        };
        Sprite chipSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        for (int i = 0; i < keys.GetLength(0); i++)
        {
            RectTransform chip = Box(row, "Key" + i);
            Image ci = chip.gameObject.AddComponent<Image>();
            ci.sprite = chipSprite;
            ci.type = Image.Type.Sliced;
            ci.color = new Color32(10, 30, 75, 225);
            ci.raycastTarget = false;
            Outline co = chip.gameObject.AddComponent<Outline>();
            co.effectColor = new Color32(255, 200, 60, 200);
            co.effectDistance = new Vector2(2f, -2f);
            HorizontalLayoutGroup cl = chip.gameObject.AddComponent<HorizontalLayoutGroup>();
            cl.padding = new RectOffset(12, 12, 2, 2);
            cl.childAlignment = TextAnchor.MiddleCenter;
            cl.childControlWidth = cl.childControlHeight = true;
            cl.childForceExpandWidth = cl.childForceExpandHeight = false;

            string key = "<color=#FFD34D>" + keys[i, 0] + "</color> = ";
            string spaceTr = i == 3 ? "<color=#FFD34D>BOŞLUK / E</color> = " : key;
            TMP_Text kt = Lbl(chip, "Text", key + keys[i, 1], spaceTr + keys[i, 2], UiStyle.Text, 18, Color.white, TextAlignmentOptions.Center);
            kt.textWrappingMode = TextWrappingModes.NoWrap;
        }

        // ================= Page 2: the race screen (top-left panel etc.) =================
        RectTransform ph = Box(board, "Page2_Screen");
        Stretch(ph);
        BuildScreenPage(ph, knob);

        // ================= Page 3: powers =================
        RectTransform p2 = Box(board, "Page3_Powers");
        Stretch(p2);
        TMP_Text intro = Lbl(p2, "Intro",
            "Drive through the <color=#FFD34D>?</color> boxes to get a random power.\nPress <color=#FFD34D>SPACE</color> (or E) to use it.",
            "Rastgele bir güç almak için <color=#FFD34D>?</color> kutularından geç.\nKullanmak için <color=#FFD34D>BOŞLUK</color> (veya E) tuşuna bas.",
            UiStyle.Text, 26, Color.white, TextAlignmentOptions.Center);
        intro.enableAutoSizing = true; intro.fontSizeMin = 18; intro.fontSizeMax = 26;
        Place(intro.rectTransform, new Vector2(0.14f, 0.62f), new Vector2(0.86f, 0.725f));

        string[] icons = { "OilCircle", "ConeCircle", "LightingCircle", "SlowCircle", "GhostCircle" };
        string[,] powers =
        {
            { "OIL", "Leave a slippery puddle behind you. Cars that hit it spin out.", "YAĞ", "Arkana kaygan bir yağ bırakır. Üstünden geçen araçlar savrulur." },
            { "CONES", "Drop a cone barrier on the road behind you.", "KONİLER", "Arkandaki yola koni bariyeri koyar." },
            { "LIGHTNING", "Speed boost for a few seconds.", "ŞİMŞEK", "Birkaç saniyelik hız artışı." },
            { "SLOW", "Slows down every car ahead of you.", "YAVAŞLAT", "Önündeki bütün araçları yavaşlatır." },
            { "GHOST", "Drive through cars and traps for a few seconds.", "HAYALET", "Birkaç saniye araçların ve tuzakların içinden geçersin." }
        };
        for (int i = 0; i < 5; i++)
        {
            float y = 0.545f - i * 0.085f;
            RectTransform ic = Box(p2, "Icon" + i);
            ic.anchorMin = ic.anchorMax = new Vector2(0.2f, y);
            ic.sizeDelta = new Vector2(70f, 70f);
            Image ii = ic.gameObject.AddComponent<Image>();
            ii.sprite = Load("Assets/img/Skills/SkillCircle/" + icons[i] + ".png");
            ii.preserveAspect = true;
            ii.raycastTarget = false;

            TMP_Text t = Lbl(p2, "Power" + i,
                "<color=#FFD34D><size=115%>" + powers[i, 0] + "</size></color>   " + powers[i, 1],
                "<color=#FFD34D><size=115%>" + powers[i, 2] + "</size></color>   " + powers[i, 3],
                UiStyle.Text, 24, Color.white, TextAlignmentOptions.MidlineLeft);
            t.enableAutoSizing = true; t.fontSizeMin = 17; t.fontSizeMax = 24;
            Place(t.rectTransform, new Vector2(0.245f, y - 0.04f), new Vector2(0.93f, y + 0.04f));
        }

        // ================= Buttons =================
        HowToPages pages = panel.gameObject.AddComponent<HowToPages>();
        pages.pages = new[] { p1.gameObject, ph.gameObject, p2.gameObject };

        // The golden plaque at the bottom is the NEXT / CLOSE button
        RectTransform plaque = HitArea(board, "PlaqueButton", new Vector2(0.5f, 0.058f), new Vector2(280f, 80f));
        pages.plaqueLabel = Lbl(plaque, "Label", "NEXT", null, UiStyle.Title, 44, Cream, TextAlignmentOptions.CenterGeoAligned);
        Stretch(pages.plaqueLabel.rectTransform);
        plaque.GetComponent<DifficultyOption>().label = pages.plaqueLabel;
        UnityEventTools.AddPersistentListener(plaque.GetComponent<Button>().onClick, new UnityAction(pages.Plaque));

        RectTransform prev = HitArea(board, "PrevButton", new Vector2(0.2f, 0.128f), new Vector2(200f, 52f));
        TMP_Text pl = Lbl(prev, "Label", "← BACK", "← GERİ", UiStyle.Heading, 30, Gold, TextAlignmentOptions.CenterGeoAligned);
        Stretch(pl.rectTransform);
        prev.GetComponent<DifficultyOption>().label = pl;
        UnityEventTools.AddPersistentListener(prev.GetComponent<Button>().onClick, new UnityAction(pages.Prev));
        pages.prevButton = prev.gameObject;

        ph.gameObject.SetActive(false);
        p2.gameObject.SetActive(false);
        panel.gameObject.SetActive(false);

        IntroScreen introScreen = Object.FindFirstObjectByType<IntroScreen>();
        if (introScreen != null && introScreen.fade != null) introScreen.fade.transform.SetAsLastSibling();

        EditorUtility.SetDirty(mm);
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
        Selection.activeGameObject = panel.gameObject;
        Debug.Log("How to Play built.");
    }

    // Page 2: a copy of the top-left race panel with numbered notes
    static void BuildScreenPage(RectTransform page, Sprite knob)
    {
        // --- the panel as it looks in the race ---
        RectTransform mock = Box(page, "PanelExample");
        Place(mock, new Vector2(0.10f, 0.47f), new Vector2(0.58f, 0.70f));
        Image mi = mock.gameObject.AddComponent<Image>();
        mi.sprite = Load("Assets/img/UI/InfoPanel.png");
        mi.raycastTarget = false;

        TMP_Text lap = Lbl(mock, "Lap", "Lap 2/5", "Tur 2/5", UiStyle.Heading, 34, Color.white, TextAlignmentOptions.MidlineLeft);
        Place(lap.rectTransform, new Vector2(0.06f, 0.66f), new Vector2(0.6f, 0.92f));
        TMP_Text pos = Lbl(mock, "Pos", "Pos 3/6", "Sıra 3/6", UiStyle.Heading, 34, Color.white, TextAlignmentOptions.MidlineLeft);
        Place(pos.rectTransform, new Vector2(0.06f, 0.38f), new Vector2(0.6f, 0.66f));
        TMP_Text pit = Lbl(mock, "Pit", "Pit Lap: <size=82%><color=#fc5>NOT TAKEN</color></size>", "Pit Lap: <size=82%><color=#fc5>GİRİLMEDİ</color></size>", UiStyle.Heading, 26, Color.white, TextAlignmentOptions.MidlineLeft);
        Place(pit.rectTransform, new Vector2(0.06f, 0.1f), new Vector2(0.66f, 0.38f));

        // mini standings: 1 took the pit (yellow), 2 = you (blue), the rest not yet (white)
        string[] cars = { "redCar", "blueCar", "greenCar", "yellowCar", "whiteCar", "blackCar" };
        Color[] cols = { new Color32(255, 205, 50, 255), new Color32(90, 225, 255, 255), Color.white,
                         new Color32(255, 205, 50, 255), Color.white, Color.white };
        for (int i = 0; i < 6; i++)
        {
            int col = i / 3, row = i % 3;
            float x = 0.625f + col * 0.155f, y = 0.79f - row * 0.29f;
            TMP_Text n = Lbl(mock, "N" + (i + 1), (i + 1).ToString(), null, UiStyle.Heading, 24, cols[i], TextAlignmentOptions.Center);
            Place(n.rectTransform, new Vector2(x - 0.02f, y - 0.13f), new Vector2(x + 0.035f, y + 0.13f));
            RectTransform c = Box(mock, "Car" + (i + 1));
            c.anchorMin = c.anchorMax = new Vector2(x + 0.085f, y);
            c.sizeDelta = new Vector2(30f, 40f);
            c.localRotation = Quaternion.Euler(0f, 0f, -90f);
            Image ci = c.gameObject.AddComponent<Image>();
            ci.sprite = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/img/Cars/" + cars[i] + ".png");
            ci.preserveAspect = true;
            ci.raycastTarget = false;
            if (i == 1)
            {
                Outline o = c.gameObject.AddComponent<Outline>();
                o.effectColor = new Color32(90, 225, 255, 255);
                o.effectDistance = new Vector2(2f, -2f);
            }
        }

        // --- timer and power circle, as on screen ---
        RectTransform timer = Box(page, "TimerExample");
        Place(timer, new Vector2(0.13f, 0.33f), new Vector2(0.36f, 0.40f));
        Image ti = timer.gameObject.AddComponent<Image>();
        ti.sprite = Load("Assets/img/UI/TimerPanel.png");
        ti.preserveAspect = true;
        ti.raycastTarget = false;
        TMP_Text tt = Lbl(timer, "Time", "1:23,4", null, UiStyle.Heading, 26, Color.white, TextAlignmentOptions.Center);
        Place(tt.rectTransform, new Vector2(0.25f, 0f), new Vector2(0.95f, 1f));

        RectTransform circle = Box(page, "PowerExample");
        circle.anchorMin = circle.anchorMax = new Vector2(0.47f, 0.365f);
        circle.sizeDelta = new Vector2(84f, 84f);
        Image pc = circle.gameObject.AddComponent<Image>();
        pc.sprite = Load("Assets/img/Skills/SkillCircle/LightingCircle.png");
        pc.preserveAspect = true;
        pc.raycastTarget = false;

        // --- numbered badges on the example ---
        Badge(page, knob, 1, new Vector2(0.075f, 0.655f));
        Badge(page, knob, 2, new Vector2(0.075f, 0.592f));
        Badge(page, knob, 3, new Vector2(0.075f, 0.528f));
        Badge(page, knob, 4, new Vector2(0.43f, 0.735f));
        Badge(page, knob, 5, new Vector2(0.105f, 0.365f));
        Badge(page, knob, 6, new Vector2(0.535f, 0.365f));

        // --- notes on the right ---
        string[,] notes =
        {
            { "LAP", "Which lap you are on.", "TUR", "Kaçıncı turda olduğun." },
            { "POSITION", "Your place in the race.", "SIRA", "Yarıştaki yerin." },
            { "PIT LAP", "Shows <color=#fc5>NOT TAKEN</color> until you drive through the pit, then <color=#5f5>TAKEN</color>. Do it before the last lap!", "PIT LAP", "Pite girene kadar <color=#fc5>GİRİLMEDİ</color>, girince <color=#5f5>GİRİLDİ</color> yazar. Son turdan önce girmelisin!" },
            { "LIVE ORDER", "The <color=#5AE1FF>blue</color> number is you. <color=#FFCD32>Yellow</color> numbers are cars that already did the Pit Lap.", "CANLI SIRALAMA", "<color=#5AE1FF>Mavi</color> numara sensin. <color=#FFCD32>Sarı</color> numaralar pite girmiş araçlar." },
            { "RACE TIME", "Top right of the screen.", "YARIŞ SÜRESİ", "Ekranın sağ üstünde." },
            { "POWER", "Bottom of the screen. Press SPACE to use it.", "GÜÇ", "Ekranın altında. Kullanmak için BOŞLUK." }
        };
        const float top = 0.665f, step = 0.077f;
        for (int i = 0; i < 6; i++)
        {
            float y = top - i * step;
            Badge(page, knob, i + 1, new Vector2(0.638f, y));
            string en = "<color=#FFD34D><size=115%>" + notes[i, 0] + "</size></color>\n" + notes[i, 1];
            string tr = "<color=#FFD34D><size=115%>" + notes[i, 2] + "</size></color>\n" + notes[i, 3];
            TMP_Text t = Lbl(page, "Note" + (i + 1), en, tr, UiStyle.Text, 19, Color.white, TextAlignmentOptions.MidlineLeft);
            t.enableAutoSizing = true; t.fontSizeMin = 13; t.fontSizeMax = 19;
            t.lineSpacing = -18f;
            Place(t.rectTransform, new Vector2(0.668f, y - step * 0.5f), new Vector2(0.94f, y + step * 0.5f));
        }
    }

    static void Badge(RectTransform parent, Sprite knob, int number, Vector2 at)
    {
        RectTransform badge = Box(parent, "Badge" + number);
        badge.anchorMin = badge.anchorMax = at;
        badge.sizeDelta = new Vector2(44f, 44f);
        Image bimg = badge.gameObject.AddComponent<Image>();
        bimg.sprite = knob;
        bimg.color = new Color32(255, 200, 40, 255);
        bimg.raycastTarget = false;
        Outline o = badge.gameObject.AddComponent<Outline>();
        o.effectColor = new Color32(35, 25, 15, 255);
        o.effectDistance = new Vector2(3f, -3f);
        TMP_Text n = Lbl(badge, "Num", number.ToString(), null, null, 28, new Color32(40, 25, 10, 255), TextAlignmentOptions.CenterGeoAligned);
        n.font = UiStyle.Heavy;
        Stretch(n.rectTransform);
    }

    // Invisible clickable area whose word grows under the mouse
    static RectTransform HitArea(Transform parent, string name, Vector2 anchor, Vector2 size)
    {
        RectTransform r = Box(parent, name);
        r.anchorMin = r.anchorMax = anchor;
        r.sizeDelta = size;
        Image img = r.gameObject.AddComponent<Image>();
        img.color = new Color(1f, 1f, 1f, 0f);
        Button b = r.gameObject.AddComponent<Button>();
        b.transition = Selectable.Transition.None;
        r.gameObject.AddComponent<DifficultyOption>();
        return r;
    }

    // Text with English + Turkish versions
    static TMP_Text Lbl(Transform parent, string name, string en, string tr, Material look, float size, Color color, TextAlignmentOptions align)
    {
        RectTransform r = Box(parent, name);
        TextMeshProUGUI t = r.gameObject.AddComponent<TextMeshProUGUI>();
        if (look != null) UiStyle.Apply(t, look);
        t.text = en;
        t.fontSize = size;
        t.color = color;
        t.alignment = align;
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.Normal;
        if (tr != null)
        {
            LocText lt = r.gameObject.AddComponent<LocText>();
            lt.en = en;
            lt.tr = tr;
        }
        return t;
    }

    static void Place(RectTransform r, Vector2 min, Vector2 max)
    {
        r.anchorMin = min; r.anchorMax = max;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static RectTransform Box(Transform parent, string name)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    static void Stretch(RectTransform r)
    {
        r.anchorMin = Vector2.zero; r.anchorMax = Vector2.one;
        r.offsetMin = r.offsetMax = Vector2.zero;
    }

    static Sprite Load(string path)
    {
        TextureImporter ti = AssetImporter.GetAtPath(path) as TextureImporter;
        if (ti == null) { Debug.LogWarning(path + " not found."); return null; }
        if (ti.textureType != TextureImporterType.Sprite || !ti.mipmapEnabled)
        {
            ti.textureType = TextureImporterType.Sprite;
            ti.spriteImportMode = SpriteImportMode.Single;
            ti.alphaIsTransparency = true;
            ti.textureCompression = TextureImporterCompression.Uncompressed;
            ti.mipmapEnabled = true;
            ti.filterMode = FilterMode.Trilinear;
            ti.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
}
