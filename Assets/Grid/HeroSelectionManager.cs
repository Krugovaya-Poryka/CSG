using UnityEngine;

public class HeroSelectionManager : MonoBehaviour
{
    public static HeroSelectionManager Instance;

    [Tooltip("Team whose movement is restored by EndTurn. The current map starts with team 0.")]
    public int currentTeamId;

    public HeroController selectedHero;

    public HeroUI heroUI;

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnEnable()
    {
        // Restore the static reference after an Editor script reload.
        if (Instance == null || Instance == this) Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public void ClickTile(GridStat target)
    {
        if (selectedHero == null || selectedHero.teamId != currentTeamId)
            return;

        selectedHero.PreviewPath(target);
    }
    
    public void SelectHero(HeroController hero)
    {
        if (hero != null && hero.teamId != currentTeamId) return;
        if (selectedHero != null) {
            if (selectedHero.IsMoving) return;
            selectedHero.CancelPreview();
            selectedHero.selected = false;
        }

        selectedHero = hero;

        if (selectedHero != null)
            selectedHero.selected = true;

        if (heroUI != null)
            heroUI.ShowHero(selectedHero);

        Debug.Log(hero != null ? "Selected hero: " + hero.name : "No hero selected");
    }
    
    

    
    public void EndTurn()
    {
        if (TeamManager.Instance != null) TeamManager.Instance.EndTurn();
    }
}
