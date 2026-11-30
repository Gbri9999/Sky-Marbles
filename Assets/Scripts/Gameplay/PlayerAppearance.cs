using UnityEngine;

[RequireComponent(typeof(Animator))]
public class PlayerAppearance : MonoBehaviour
{
    [SerializeField] private RuntimeAnimatorController bluey;
    [SerializeField] private RuntimeAnimatorController breeze;
    [SerializeField] private RuntimeAnimatorController bouncy;
    [SerializeField] private RuntimeAnimatorController bravy;
    [SerializeField] private RuntimeAnimatorController volty;
    [SerializeField] private RuntimeAnimatorController marinee;

    [SerializeField] private RuntimeAnimatorController loki;
    [SerializeField] private RuntimeAnimatorController goldy;

    [SerializeField] private RuntimeAnimatorController candy;
    [SerializeField] private RuntimeAnimatorController sky;
    [SerializeField] private RuntimeAnimatorController galaxy;
    private void Awake()
    {
        string selected = PlayerPrefs.GetString(StoreProgress.SelectedCharacter, StoreProgress.Bluey);
        RuntimeAnimatorController chosen = bluey;

        if (selected == StoreProgress.Breeze && PlayerPrefs.GetInt(StoreProgress.Breeze, 0) == 1)
            chosen = breeze;
        else if (selected == StoreProgress.Bouncy && PlayerPrefs.GetInt(StoreProgress.Bouncy, 0) == 1)
            chosen = bouncy;
        else if (selected == StoreProgress.Bravy && StoreProgress.IsOwned(StoreProgress.Bravy))
            chosen = bravy;
        else if (selected == StoreProgress.Volty && StoreProgress.IsOwned(StoreProgress.Volty))
            chosen = volty;

        else if (selected == StoreProgress.Marinee && StoreProgress.IsOwned(StoreProgress.Marinee))
            chosen = marinee;

        if (selected == StoreProgress.Loki && StoreProgress.IsOwned(StoreProgress.Loki))
            chosen = loki;

        if (selected == StoreProgress.Goldy && StoreProgress.IsOwned(StoreProgress.Goldy) && goldy != null)
            chosen = goldy;

        if (selected == StoreProgress.Candy && StoreProgress.IsOwned(selected)) chosen = candy;
        if (selected == StoreProgress.Sky && StoreProgress.IsOwned(selected)) chosen = sky;
        if (selected == StoreProgress.Galaxy && StoreProgress.IsOwned(selected)) chosen = galaxy;
        GetComponent<Animator>().runtimeAnimatorController = chosen;
    }
}
