using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SandboxSetupUI : MonoBehaviour
{
    [SerializeField] private Sprite[] platformSprites;
    private readonly Color ink = new Color(.055f,.085f,.15f);
    private readonly Color steel = new Color(.14f,.26f,.38f);
    private readonly Color cyan = new Color(.38f,.86f,.94f);
    private TMP_FontAsset font;
    private RectTransform root, settings, list, dialog;
    private ScrollRect scroll;
    private float cursor;
    private const float CardSpacing = 187f;
    private RectTransform[] cards;
    private CanvasGroup[] cardGroups;
    private float platformPosition, platformTarget, platformVelocity;
    private bool draggingPlatform;
    private readonly Color ice = new Color32(164, 230, 249, 255);
    private readonly Color slate = new Color32(26, 63, 84, 255);
    private Button play;
    private readonly List<Action> refreshChances = new List<Action>();

    private void Start()
    {
        var home = GameObject.Find("Home").GetComponent<Button>();
        var canvas = home.GetComponentInParent<Canvas>();
        font = home.GetComponentInChildren<TMP_Text>().font;
        home.gameObject.SetActive(false);
        GameObject.Find("Shop").SetActive(false);
        root = Area(canvas.transform, "Sandbox controls", 0,0,800,480);
        // Fit the same logical layout on embedded and fullscreen canvases.
        ButtonAt(root, "< BACK", -327,206,116,38, ConfirmExit);
        ButtonAt(root, "NEXT >", 0,-209,158,42, OpenSettings);
        Dialog("SANDBOX", "Experiment with every marble and charm. Coins, records and achievements do not count here.", "GOT IT", CloseDialog);
    }

    private static RectTransform Area(Transform parent,string name,float x,float y,float w,float h)
        => RewardOverlay.Rect(parent,name,new Vector2(x,y),new Vector2(w,h));

    private Image Paint(RectTransform rect,Color color)
    {
        var img = rect.gameObject.AddComponent<Image>();
        img.color = color;
        return img;
    }

    private TMP_Text Label(RectTransform parent,string words,float x,float y,float width,float height,int size)
    {
        var label = RewardOverlay.Label(parent,words,new Vector2(x,y),new Vector2(width,height),size);
        label.font = font;
        return label;
    }

    private Button ButtonAt(RectTransform parent,string words,float x,float y,float width,float height,Action action)
    {
        var rect = Area(parent,words,x,y,width,height);
        var bg = Paint(rect,steel);
        var b = rect.gameObject.AddComponent<Button>();
        b.targetGraphic = bg;
        b.onClick.AddListener(() => action());
        Label(rect,words,0,0,width-4,height,15);
        return b;
    }

    private void LateUpdate()
    {
        if (root == null) return;
        if (cards != null && settings.gameObject.activeInHierarchy)
        {
            if (!draggingPlatform)
                platformPosition = Mathf.SmoothDamp(platformPosition, platformTarget, ref platformVelocity,
                    .12f, Mathf.Infinity, Time.unscaledDeltaTime);
            LayoutPlatforms();
        }
        var bounds = ((RectTransform)root.parent).rect;
        root.localScale = Vector3.one * Mathf.Min(bounds.width / 800f, bounds.height / 480f);
    }

    private void CloseDialog()
    {
        if (dialog != null) Destroy(dialog.gameObject);
        dialog = null;
    }

    private void Dialog(string title,string message,string accept,Action yes,bool cancel = false)
    {
        dialog = Area(root,"Dialog",0,0,4000,4000);
        Paint(dialog,new Color(.015f,.025f,.06f,.88f));
        var card = Area(dialog,title,0,0,480,210);
        Paint(card,ink);
        Label(card,title,0,70,440,40,25).color = cyan;
        Label(card,message,0,12,438,80,17);
        ButtonAt(card,accept,cancel ? -91 : 0,-65,160,42,yes);
        if (cancel) ButtonAt(card,"NO",91,-65,160,42,CloseDialog);
    }

    private void ConfirmExit() => Dialog("LEAVE SANDBOX?", "Your sandbox changes will be lost.", "YES",
        () => RewardOverlay.Load("Home"),true);

    private void OpenSettings()
    {
        if (settings != null) { settings.gameObject.SetActive(true); return; }
        settings = Area(root,"Run settings",0,0,800,480);
        Paint(settings,ink);
        Label(settings,"SANDBOX  /  RUN SETTINGS",0,206,490,42,23).color = cyan;
        ButtonAt(settings,"< BACK",-329,207,110,38,() => settings.gameObject.SetActive(false));
        play = ButtonAt(settings,"PLAY",0,-210,174,42,() => RewardOverlay.Load(SandboxSession.Run));
        var viewport = Area(settings,"Scroll settings",0,0,742,355);
        Paint(viewport,new Color(.075f,.12f,.20f));
        viewport.gameObject.AddComponent<RectMask2D>();
        scroll = viewport.gameObject.AddComponent<ScrollRect>();
        scroll.viewport = viewport;
        scroll.horizontal = false;
        scroll.scrollSensitivity = 32;
        scroll.movementType = ScrollRect.MovementType.Clamped;
        list = Area(viewport,"Options",0,0,730,1);
        list.anchorMin = list.anchorMax = list.pivot = new Vector2(.5f,1);
        scroll.content = list;
        BuildList(1);
    }

    private void Rebuild()
    {
        float offset = list.anchoredPosition.y;
        BuildList(1);
        list.anchoredPosition = new Vector2(0, Mathf.Clamp(offset, 0, Mathf.Max(0, list.rect.height - scroll.viewport.rect.height)));
    }

    private void Heading(string title)
    {
        cursor += 21;
        var text = Label(list,title,0,-cursor,690,32,18);
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(.5f,1);
        text.alignment = TextAlignmentOptions.Left;
        text.color = cyan;
        cursor += 23;
    }

    private RectTransform Row(float height)
    {
        var row = Area(list,"Setting",0,-cursor-height/2,696,height-10);
        row.anchorMin = row.anchorMax = new Vector2(.5f,1);
        Paint(row,new Color32(22, 45, 65, 255));
        cursor += height;
        return row;
    }

    private void BuildList(float position)
    {
        foreach (Transform child in list) { child.gameObject.SetActive(false); Destroy(child.gameObject); }
        refreshChances.Clear();
        cursor = 5;
        Heading("EVENTS");
        string[] names = { "Earthquake", "Frost rain", "Grip frost", "Lasers", "Mirror" };
        for (int i = 0; i < names.Length; i++)
        {
            int index = i;
            var weights = SandboxSession.Events;
            var row = Row(weights.Enabled[i] ? 90 : 60);
            Checkbox(row,names[i],-196,0,260,weights.Enabled[i],() => {
                weights.Toggle(index); Rebuild();
            });
            if (weights.Enabled[i]) Chance(row,weights,i);
        }
        Heading("PLATFORMS  /  SELECT ANY");
        BuildPlatformCarousel();
        Heading("TIME");
        Setting("Seconds between events",1,600,SandboxSession.Interval,v => SandboxSession.Interval = v);
        Heading("CHUNK GENERATOR");
        Setting("Platform spacing (m)",3,1000,SandboxSession.Spacing,v => SandboxSession.Spacing = v);
        Heading("PLATFORM CHANCES");
        for (int i = 0; i < SandboxSession.PlatformNames.Length; i++)
        {
            if (!SandboxSession.Platforms.Enabled[i]) continue;
            var row = Row(86);
            Label(row,SandboxSession.PlatformNames[i],-210,0,235,35,16);
            Chance(row,SandboxSession.Platforms,i);
        }
        Heading("TUFFY");
        var limit = Row(66);
        Checkbox(limit,"Infinite maximum",-175,0,290,SandboxSession.Unlimited,() => {
            SandboxSession.Unlimited = !SandboxSession.Unlimited; Rebuild();
        });
        Label(limit,"Set maximum to 0 for None",165,0,300,38,14);
        if (!SandboxSession.Unlimited) Setting("Maximum speed",0,1000,SandboxSession.MaxSpeed,v => SandboxSession.MaxSpeed = v);
        Setting("Starting speed",0,1000,SandboxSession.BaseSpeed,v => SandboxSession.BaseSpeed = v);
        list.sizeDelta = new Vector2(730,cursor+10);
        Canvas.ForceUpdateCanvases();
        scroll.StopMovement();
        scroll.verticalNormalizedPosition = Mathf.Clamp01(position);
        Refresh();
    }

    private void Checkbox(RectTransform parent,string title,float x,float y,float width,bool selected,Action change)
    {
        var hit = Area(parent,title,x,y,width,44);
        Paint(hit,Color.clear);
        var box = Area(hit,"Checkbox",-width/2+17,0,24,24);
        var rim = Paint(box,ice);
        var inside = Area(box,"Inset",0,0,20,20);
        Paint(inside,ink);
        var mark = Area(inside,"Selected",0,0,12,12);
        var fill = Paint(mark,cyan);
        var label = Label(hit,title,17,0,width-40,40,16);
        label.alignment = TextAlignmentOptions.Left;
        var toggle = hit.gameObject.AddComponent<Toggle>();
        toggle.targetGraphic = rim;
        toggle.graphic = fill;
        toggle.SetIsOnWithoutNotify(selected);
        fill.canvasRenderer.SetAlpha(selected ? 1f : 0f);
        toggle.onValueChanged.AddListener(_ => change());
    }

    private void BuildPlatformCarousel()
    {
        var row = Row(166);
        var viewport = Area(row,"Platform carousel",0,0,550,138);
        Paint(viewport,ink);
        viewport.gameObject.AddComponent<RectMask2D>();
        var drag = viewport.gameObject.AddComponent<PlatformCarouselDrag>();
        drag.owner = this;
        drag.verticalList = scroll;
        var weights = SandboxSession.Platforms;
        cards = new RectTransform[weights.Enabled.Length];
        cardGroups = new CanvasGroup[cards.Length];
        for (int i = 0; i < cards.Length; i++)
        {
            int index = i;
            var card = cards[i] = Area(viewport,SandboxSession.PlatformNames[i],0,0,172,116);
            cardGroups[i] = card.gameObject.AddComponent<CanvasGroup>();
            Paint(card,ice);
            Paint(Area(card,"Frame",0,0,168,112),slate);
            var plate = Area(card,"Preview",0,19,150,52);
            Paint(plate,ink);
            var sprite = Paint(Area(plate,"Sprite",0,0,128,32),Color.white);
            sprite.sprite = platformSprites[i];
            sprite.preserveAspect = true;
            Checkbox(card,SandboxSession.PlatformNames[i],0,-30,140,weights.Enabled[i],() => {
                platformTarget = platformPosition + Mathf.Repeat(index-platformPosition+cards.Length/2f,cards.Length)-cards.Length/2f;
                weights.Toggle(index);
                Rebuild();
            });
        }
        ButtonAt(row,"<",-309,0,44,44,() => platformTarget = Mathf.Round(platformTarget)-1);
        ButtonAt(row,">",309,0,44,44,() => platformTarget = Mathf.Round(platformTarget)+1);
        LayoutPlatforms();
    }

    public void BeginPlatformDrag() { draggingPlatform = true; platformVelocity = 0; }
    public void DragPlatforms(float delta) => platformPosition -= delta / CardSpacing;
    public void EndPlatformDrag() { draggingPlatform = false; platformTarget = Mathf.Round(platformPosition); }

    private void LayoutPlatforms()
    {
        for (int i = 0; i < cards.Length; i++)
        {
            float distance = Mathf.Repeat(i-platformPosition+cards.Length/2f,cards.Length)-cards.Length/2f;
            float focus = Mathf.Clamp01(Mathf.Abs(distance));
            cards[i].anchoredPosition = new Vector2(distance*CardSpacing, -4*focus);
            cards[i].localScale = Vector3.one * Mathf.Lerp(1f,.85f,focus);
            cardGroups[i].alpha = Mathf.Lerp(1f,.70f,focus);
        }
    }

    private void Chance(RectTransform row,SandboxSession.Weights weights,int i)
    {
        var chance = Label(row,"",-32,0,95,36,14);
        var sync = Number(row,0,100,weights.Values[i],v => weights.SetPercent(i,v));
        refreshChances.Add(() => {
            chance.text = weights.Values[i]+"%";
            sync(weights.Values[i]);
        });
    }

    private void Refresh()
    {
        foreach (var action in refreshChances) action();
        play.interactable = SandboxSession.Platforms.Total > 0;
        play.GetComponentInChildren<TMP_Text>().text = play.interactable ? "PLAY" : "PICK A PLATFORM";
    }

    private void Setting(string title,int min,int max,int initial,Action<int> change)
    {
        var row = Row(88);
        Label(row,title,-194,0,285,40,16);
        Number(row,min,max,initial,change);
    }

    private Action<int> Number(RectTransform row,int min,int max,int initial,Action<int> change)
    {
        var track = Area(row,"Slider",152,-16,264,16);
        Paint(track,steel);
        var handle = Area(track,"Handle",0,0,12,20);
        var knob = Paint(handle,cyan);
        var slider = track.gameObject.AddComponent<Slider>();
        slider.handleRect = handle; slider.targetGraphic = knob;
        slider.wholeNumbers = true; slider.minValue = min; slider.maxValue = max;
        var box = Area(row,"Value",152,11,100,27);
        Paint(box,steel);
        var input = box.gameObject.AddComponent<TMP_InputField>();
        input.textViewport = box;
        input.textComponent = (TextMeshProUGUI)Label(box,"",0,0,96,27,16);
        input.contentType = TMP_InputField.ContentType.IntegerNumber;
        int value = initial;
        void Display(int actual)
        {
            value = actual;
            input.SetTextWithoutNotify(value.ToString());
            slider.SetValueWithoutNotify(value);
        }
        void Set(int requested)
        {
            value = Mathf.Clamp(requested,min,max);
            change(value);
            Display(value);
            Refresh();
        }
        slider.SetValueWithoutNotify(initial);
        input.SetTextWithoutNotify(initial.ToString());
        slider.onValueChanged.AddListener(v => Set(Mathf.RoundToInt(v)));
        input.onEndEdit.AddListener(s => Set(int.TryParse(s,out int n) ? n : value));
        ButtonAt(row,"<",62,11,58,28,() => Set(value-1));
        ButtonAt(row,">",242,11,58,28,() => Set(value+1));
        return Display;
    }
}
