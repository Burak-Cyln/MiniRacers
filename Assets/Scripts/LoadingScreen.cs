using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Shown between two scenes: the player's own car drives along a road (that is the progress bar)
// and there is a tip to read. Every scene of the game is opened with LoadingScreen.Open("...").
// It lives outside the scenes, so it stays until the new one is ready.
public class LoadingScreen : MonoBehaviour
{
    const float MinTime = 1.6f;      // at least this long, so the tip can be read
    const float FadeTime = 0.25f;
    const float RoadW = 1240f, RoadH = 96f, CarLength = 132f;

    public static bool Busy { get; private set; }

    // A new one every time, in this order
    static readonly string[] TipsEn =
    {
        "Drive through PIT IN once in every race, but not on the last lap. Without it you are disqualified!",
        "Grass and snow make you slow. Stay on the grey road!",
        "Use the speed boost on a long straight, not before a corner.",
        "Drop oil and cones in narrow corners: your rivals cannot get past.",
        "Crashed? Turn back time right away. The rewind goes 3 seconds back.",
        "As a ghost you drive straight through cars, oil and cones.",
        "Racing at night is worth it: you win 20% more coins.",
        "Finish in the first three to win coins. The winner gets the most.",
        "The lucky wheel has one free spin for you every day.",
        "Come back every day: the present on day 7 is 500 coins!",
        "Three new missions are waiting for you every day.",
        "Snow Peak has two hairpin bends: brake before them, not in them.",
        "Watch a video after the race and you win twice as many coins.",
    };
    static readonly string[] TipsTr =
    {
        "Her yarışta bir kez PIT IN yoluna gir, ama son turda değil. Girmezsen diskalifiye olursun!",
        "Çimen ve kar seni yavaşlatır. Gri yolda kal!",
        "Hızlanmayı viraj öncesinde değil, uzun düzlükte kullan.",
        "Yağı ve konileri dar virajlara bırak, rakiplerin geçemesin.",
        "Kaza mı yaptın? Hemen zamanı geri al. Geri alma 3 saniye geriye götürür.",
        "Hayaletken arabaların, yağın ve konilerin içinden geçersin.",
        "Gece yarışmaya değer: %20 daha çok coin kazanırsın.",
        "Coin kazanmak için ilk üçe gir. En çoğunu birinci alır.",
        "Şans çarkında her gün bir bedava çevirme hakkın var.",
        "Her gün gel: 7. günün hediyesi 500 coin!",
        "Her gün üç yeni görev seni bekliyor.",
        "Kar Zirvesi'nde iki U dönüşü var: frene dönüşte değil, dönüşten önce bas.",
        "Yarıştan sonra video izlersen iki kat coin kazanırsın.",
    };

    private CanvasGroup group;
    private RectTransform car, done;
    private TMP_Text percent;
    private readonly RectTransform[] puffs = new RectTransform[20];
    private readonly Image[] puffImages = new Image[20];
    private readonly float[] ages = new float[20];
    private int nextPuff;
    private float puffAt;
    private string exhaust;

    // style = any text of the scene, only its font is used
    public static void Open(string scene, TMP_Text style)
    {
        if (Busy) return;
        Busy = true;
        LoadingScreen s = new GameObject("LoadingScreen", typeof(RectTransform)).AddComponent<LoadingScreen>();
        DontDestroyOnLoad(s.gameObject);
        s.Build(style != null ? style : FindFirstObjectByType<TMP_Text>());
        s.StartCoroutine(s.Run(scene));
    }

    void OnDestroy() { Busy = false; }

    IEnumerator Run(string scene)
    {
        // The old scene stands still and is quiet behind the picture (the music goes on, see MusicPlayer)
        Time.timeScale = 0f;
        AudioListener.pause = true;
        Drive(0f);
        for (float t = 0f; t < FadeTime; t += Time.unscaledDeltaTime) { group.alpha = t / FadeTime; yield return null; }
        group.alpha = 1f;
        yield return null;

        AsyncOperation work = SceneManager.LoadSceneAsync(scene);
        if (work == null) { GoOn(); Destroy(gameObject); yield break; }   // the scene is not in the build list
        work.allowSceneActivation = false;
        float shown = 0f, time = 0f;
        while (shown < 1f)
        {
            float step = Mathf.Min(Time.unscaledDeltaTime, 0.05f);        // a long pause of the phone is not a jump of the car
            time += step;
            float real = Mathf.Clamp01(work.progress / 0.9f);             // 0.9 = loaded, waiting for us
            shown = Mathf.MoveTowards(shown, Mathf.Min(real, time / MinTime), step * 1.5f);
            Drive(shown);
            yield return null;
        }

        GoOn();
        work.allowSceneActivation = true;
        while (!work.isDone) yield return null;
        yield return null;                                                // the new scene has set itself up

        for (float t = 0f; t < FadeTime; t += Mathf.Min(Time.unscaledDeltaTime, 0.05f)) { group.alpha = 1f - t / FadeTime; yield return null; }
        Destroy(gameObject);
    }

    static void GoOn()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
    }

    // ---------------- The road ----------------

    void Drive(float k)
    {
        float from = -RoadW * 0.5f + CarLength * 0.6f, to = RoadW * 0.5f - 48f;
        float x = Mathf.Lerp(from, to, k);
        car.anchoredPosition = new Vector2(x, Mathf.Sin(Time.unscaledTime * 9f) * 2.5f);
        done.sizeDelta = new Vector2(x + RoadW * 0.5f, done.sizeDelta.y);
        percent.text = Loc.T("LOADING ", "YÜKLENİYOR ") + (Loc.TR ? "%" : "") + Mathf.RoundToInt(k * 100f) + (Loc.TR ? "" : "%");

        // The exhaust chosen in the shop
        if (Time.unscaledTime > puffAt && k < 1f)
        {
            puffAt = Time.unscaledTime + 0.034f;
            ages[nextPuff] = 0f;
            puffs[nextPuff].anchoredPosition = new Vector2(x - CarLength * 0.5f, Random.Range(-10f, 10f));
            puffs[nextPuff].localRotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
            puffImages[nextPuff].color = CarSmoke.ColorOf(exhaust);
            nextPuff = (nextPuff + 1) % puffs.Length;
        }
        for (int i = 0; i < puffs.Length; i++)
        {
            ages[i] += Time.unscaledDeltaTime / 0.65f;
            bool there = ages[i] < 1f;
            puffImages[i].enabled = there;
            if (!there) continue;
            puffs[i].anchoredPosition -= new Vector2(Time.unscaledDeltaTime * 90f, 0f);
            puffs[i].localScale = Vector3.one * Mathf.Lerp(0.45f, 1.15f, ages[i]);
            Color c = puffImages[i].color;
            c.a = 1f - ages[i] * ages[i];
            puffImages[i].color = c;
        }
    }

    // ---------------- Building ----------------

    void Build(TMP_Text style)
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;      // above everything
        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        gameObject.AddComponent<GraphicRaycaster>();   // the buttons behind cannot be touched any more
        group = gameObject.AddComponent<CanvasGroup>();
        group.alpha = 0f;

        // The picture always covers the whole screen
        Image back = UiKit.Picture("Back", transform, UiKit.Middle, Vector2.zero, Vector2.zero, RaceManager.LoadPicture("LoadingBack"));
        back.preserveAspect = false;
        back.raycastTarget = true;
        AspectRatioFitter fit = back.gameObject.AddComponent<AspectRatioFitter>();
        fit.aspectMode = AspectRatioFitter.AspectMode.EnvelopeParent;
        fit.aspectRatio = 16f / 9f;

        Vector2 bottom = new Vector2(0.5f, 0f);
        percent = Label("Percent", bottom, new Vector2(0f, 372f), new Vector2(700f, 60f), 42f, UiKit.Gold, style);

        RectTransform frame = UiKit.Rect("Road", transform, bottom, new Vector2(0f, 282f), new Vector2(RoadW + 20f, RoadH + 20f));
        UiKit.Box(frame, "ShopTile", UiKit.Gold);
        RectTransform road = UiKit.Rect("Asphalt", frame, UiKit.Middle, Vector2.zero, new Vector2(RoadW, RoadH));
        Image tar = road.gameObject.AddComponent<Image>();
        tar.sprite = RaceManager.LoadPicture("LoadingRoad");
        tar.type = Image.Type.Tiled;
        tar.raycastTarget = false;
        done = UiKit.Rect("Done", road, new Vector2(0f, 0.5f), Vector2.zero, new Vector2(0f, RoadH - 24f));
        done.pivot = new Vector2(0f, 0.5f);
        Image light = done.gameObject.AddComponent<Image>();
        light.color = new Color(1f, 0.8f, 0.25f, 0.22f);
        light.raycastTarget = false;
        UiKit.Picture("Finish", road, new Vector2(1f, 0.5f), new Vector2(-24f, 0f), new Vector2(48f, RoadH), RaceManager.LoadPicture("LoadingFinish"));

        exhaust = Garage.SelectedExhaust.id;
        Sprite puff = Resources.Load<Sprite>("Trails/" + CarSmoke.PictureOf(exhaust));
        for (int i = 0; i < puffs.Length; i++)
        {
            puffImages[i] = UiKit.Picture("Puff", road, UiKit.Middle, Vector2.zero, Vector2.one * 50f, puff);
            puffs[i] = puffImages[i].rectTransform;
            ages[i] = 1f;
        }
        Image body = UiKit.Picture("Car", road, UiKit.Middle, Vector2.zero, new Vector2(CarLength * 0.75f, CarLength), Garage.Picture(Garage.Selected));
        car = body.rectTransform;
        car.localRotation = Quaternion.Euler(0f, 0f, -90f);   // nose to the right

        int number = (PlayerPrefs.GetInt("LastTip", -1) + 1) % TipsEn.Length;
        PlayerPrefs.SetInt("LastTip", number);
        RectTransform plate = UiKit.Rect("Tip", transform, bottom, new Vector2(0f, 138f), new Vector2(RoadW + 20f, 132f));
        UiKit.Framed(plate, new Color(0.45f, 0.6f, 0.85f), 5f);
        TMP_Text tip = Label("Text", UiKit.Middle, Vector2.zero, new Vector2(RoadW - 60f, 100f), 36f, Color.white, style, plate);
        tip.textWrappingMode = TextWrappingModes.Normal;
        tip.text = "<color=#FFD34D>" + Loc.T("TIP: ", "İPUCU: ") + "</color>" + Loc.T(TipsEn[number], TipsTr[number]);
    }

    // The outline belongs to this text alone: a borrowed one would disappear together with the old scene
    TMP_Text Label(string label, Vector2 anchor, Vector2 pos, Vector2 size, float letters, Color color, TMP_Text style, Transform parent = null)
    {
        TMP_Text t = UiKit.Label(label, parent != null ? parent : transform, anchor, pos, size, letters, color, style, false);
        t.outlineWidth = 0.2f;
        t.outlineColor = new Color32(12, 28, 70, 255);
        return t;
    }
}
