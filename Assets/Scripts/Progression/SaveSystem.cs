using UnityEngine;
using TMPro;

public class SaveSystem : MonoBehaviour
{
    public GameManager manager;
    [SerializeField] private TMP_Text coinText;

    private bool loaded;
    private bool savingDisabled;

    public void DisableSaving() => savingDisabled = true;

    private void Awake()
    {
        if (gameObject.scene.name == SandboxSession.Run)
        {
            savingDisabled = true;
            coinText.text = "SANDBOX";
            return;
        }
        LoadData();
        loaded = true;
    }

    public void SaveData()
    {
        if (savingDisabled) return;
        PlayerPrefs.SetInt(StoreProgress.Coins, manager.coins);
        ProgressBackup.Save();
    }

    public void LoadData()
    {
        manager.coins = PlayerPrefs.GetInt(StoreProgress.Coins, 0);
        coinText.text = "COINS  " + manager.coins;
    }

    private void OnApplicationPause(bool paused)
    {
        if (paused && loaded) SaveData();
    }

    private void OnApplicationQuit()
    {
        if (loaded) SaveData();
    }

    private void OnDisable()
    {
        if (loaded) SaveData();
    }
}
