using TMPro;
using UnityEngine.UI;
using UnityEngine;

public class PixiePower : MonoBehaviour
{
    public Sprite icon;
    private PlayerController player;
    private Image recharge;
    private Sprite ringSprite;
    private const float Cooldown = 30f;
    private RectTransform hud;
    private TMP_Text label;
    private float readyAt;


    private void Start()
    {
        player = GetComponent<PlayerController>();

        TMP_Text coins = GameObject.Find("Coin Text").GetComponent<TMP_Text>();
        hud = new GameObject("Pixie Cooldown", typeof(RectTransform)).GetComponent<RectTransform>();
        hud.SetParent(coins.GetComponentInParent<Canvas>().transform, false);
        hud.anchorMin = hud.anchorMax = hud.pivot = new Vector2(1f, 0f);
        int index = StoreProgress.ActiveHudIndex(StoreProgress.Pixie);
        hud.anchoredPosition = new Vector2(-28f, 28f + 110f * index);
        hud.sizeDelta = new Vector2(100f, 112f);
        if (MobileControls.IsMobile) MobileControls.ConfigureActiveHud(hud, index);
        ringSprite = CheesePower.CreatePixelRing();
        var center = new Vector2(0f, 12f);
        var size = new Vector2(82f, 82f);
        CheesePower.CreateImage(hud, "Ring Back", center, size, ringSprite, new Color(0.08f, 0.12f, 0.22f));
        recharge = CheesePower.CreateImage(hud, "Recharge", center, size, ringSprite, new Color(1f, 0.86f, 0.42f));
        recharge.type = Image.Type.Filled;
        recharge.fillMethod = Image.FillMethod.Radial360;
        recharge.fillOrigin = (int)Image.Origin360.Top;
        CheesePower.CreateImage(hud, "Pixie", new Vector2(0f, 12f), new Vector2(52f, 52f), icon, Color.white).preserveAspect = true;
        CheesePower.CreateLabel(hud, MobileControls.ActiveLabel(StoreProgress.Pixie), new Vector2(30f, 44f),
            new Vector2(42f, 22f), coins.font, 14f, Color.white);
        label = CheesePower.CreateLabel(hud, "READY", new Vector2(0f, -37f),
            new Vector2(95f, 22f), coins.font, 14f, Color.white);
    }

    private void Update()
    {
        if (player.manager.isGameOver || Time.timeScale <= 0f) return;
        int seconds = Mathf.CeilToInt(readyAt - Time.time);
        recharge.fillAmount = 1f - Mathf.Clamp01((readyAt - Time.time) / Cooldown);
        label.text = seconds > 0 ? seconds + "s" : "READY";
        if (!MobileControls.ActivePressed(StoreProgress.Pixie, player) || seconds > 0) return;
        player.BoostUp(120f);
        readyAt = Time.time + Cooldown;
        recharge.fillAmount = 0f;
    }

    private void OnDestroy()
    {
        if (ringSprite != null) { Destroy(ringSprite.texture); Destroy(ringSprite); }
        if (hud != null) Destroy(hud.gameObject);
    }
}
