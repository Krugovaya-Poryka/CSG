using System.Collections.Generic;
using UnityEngine;

[DefaultExecutionOrder(-100)]
public class TeamManager : MonoBehaviour
{
    public static TeamManager Instance;

    public List<Team> teams = new List<Team>();

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
        if (teams == null)
            teams = new List<Team>();
    }

    private void OnEnable()
    {
        // Awake is not repeated when Unity reloads scripts during Play Mode.
        if (Instance == null || Instance == this) Instance = this;
    }

    private void OnDestroy()
    {
        if (Instance == this)
            Instance = null;
    }

    public static void EnsureExists()
    {
        if (Instance == null)
            Instance = FindAnyObjectByType<TeamManager>();
        if (Instance == null)
            new GameObject("TeamManager").AddComponent<TeamManager>();
    }

    public Team GetTeam(int id)
    {
        return teams?.Find(team => team != null && team.id == id);
    }

    private Team GetOrCreateTeam(int id)
    {
        if (teams == null)
            teams = new List<Team>();
        Team team = GetTeam(id);
        if (team == null)
        {
            team = new Team { id = id, teamName = "Team " + id };
            teams.Add(team);
        }
        return team;
    }

    public void RegisterHero(HeroController hero)
    {
        if (hero == null)
            return;
        UnregisterHero(hero);
        Team team = GetOrCreateTeam(hero.teamId);
        if (team.heroes == null)
            team.heroes = new List<HeroController>();
        team.heroes.Add(hero);
    }

    public void UnregisterHero(HeroController hero)
    {
        if (teams == null || hero == null)
            return;
        foreach (Team team in teams)
            if (team != null && team.heroes != null)
                team.heroes.RemoveAll(member => member == hero);
    }

    public void RegisterCastle(Castle castle)
    {
        if (castle == null || castle.teamId < 0)
            return;
        UnregisterCastle(castle);
        Team team = GetOrCreateTeam(castle.teamId);
        if (team.castles == null)
            team.castles = new List<Castle>();
        team.castles.Add(castle);
    }

    public void UnregisterCastle(Castle castle)
    {
        if (teams == null || castle == null)
            return;
        foreach (Team team in teams)
            if (team != null && team.castles != null)
                team.castles.RemoveAll(member => member == castle);
    }

    public void RegisterMine(Mine mine)
    {
        if (mine == null || mine.teamId < 0)
            return;
        UnregisterMine(mine);
        Team team = GetOrCreateTeam(mine.teamId);
        if (team.mines == null)
            team.mines = new List<Mine>();
        team.mines.Add(mine);
    }

    public void UnregisterMine(Mine mine)
    {
        if (teams == null || mine == null)
            return;
        foreach (Team team in teams)
            if (team != null && team.mines != null)
                team.mines.RemoveAll(member => member == mine);
    }

    public int turnNumber = 1;
    public int winningTeamId = -1;
    public static bool IsAlive(Team team) => team != null &&
        (team.heroes.Exists(h => h != null && h.gameObject.activeInHierarchy) || team.castles.Exists(c => c != null));

    public void BeginMatch()
    {
        turnNumber = 1; winningTeamId = -1;
        HeroSelectionManager selection = HeroSelectionManager.Instance;
        if (selection == null) selection = new GameObject("HeroSelectionManager").AddComponent<HeroSelectionManager>();
        selection.currentTeamId = 0;
        selection.SelectHero(null);
        BeginTeamTurn(GetTeam(0));
    }

    public void CheckVictory()
    {
        GridBehavior grid = FindAnyObjectByType<GridBehavior>();
        if (grid == null || !grid.MatchStarted || winningTeamId >= 0) return;
        var alive = teams.FindAll(IsAlive);
        if (alive.Count == 1) { winningTeamId = alive[0].id; HeroSelectionManager.Instance.SelectHero(null); }
    }

    public void EndTurn()
    {
        if (winningTeamId >= 0) return;
        // Finish movement before passing the computer to another player.
        if (teams.Exists(t => t.heroes.Exists(h => h != null && h.IsMoving)))
        { StrategyHUD.Notify("Wait for the hero to finish moving."); return; }
        CheckVictory();
        if (winningTeamId >= 0) return;
        var alive = teams.FindAll(IsAlive);
        alive.Sort((a, b) => a.id.CompareTo(b.id));
        if (alive.Count == 0) return;
        var selection = HeroSelectionManager.Instance;
        int previous = selection.currentTeamId;
        Team next = alive.Find(t => t.id > previous) ?? alive[0];
        if (next.id <= previous) turnNumber++;
        selection.SelectHero(null);
        selection.currentTeamId = next.id;
        BeginTeamTurn(next);
        StrategyHUD.Notify("Team " + next.id + " — your turn");
    }

    private void BeginTeamTurn(Team team)
    {
        if (team == null) return;
        foreach (HeroController hero in team.heroes)
            if (hero != null) { hero.ResetMovement(); hero.stats.mana = Mathf.Min(hero.stats.MaxMana, hero.stats.mana + 2); }
        foreach (Mine mine in team.mines)
            if (mine != null && mine.teamId == team.id) team.AddResource(mine.resourceType, mine.income);
        HeroController first = team.heroes.Find(h => h != null);
        if (first != null && Camera.main != null)
        {
            Camera cam = Camera.main;
            cam.transform.position = new Vector3(first.transform.position.x + cam.orthographicSize * cam.aspect * .14f,
                first.transform.position.y, cam.transform.position.z);
        }
    }
}
