using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.InputSystem;

public class BattleSaveAndQueryManager : MonoBehaviour
{
    public TurnManager turnManager;
    public HexGridManager gridManager;
    public BattleInputHandler inputHandler;

    [Header("Гарячі клавіші запитів (додатково до кнопок UI)")]
    public bool enableQueryHotkeys = true; // F1 - найсильніший юніт гравця, F2 - ворога, F3 - сортування за HP

    private const string SaveFileName = "battle_save.json";

    private void Awake()
    {
        if (turnManager == null) turnManager = FindAnyObjectByType<TurnManager>();
        if (gridManager == null) gridManager = FindAnyObjectByType<HexGridManager>();
        if (inputHandler == null) inputHandler = FindAnyObjectByType<BattleInputHandler>();
    }

    private void Update()
    {
        if (Keyboard.current == null) return;

        bool battleOver = turnManager != null && turnManager.CurrentState is BattleEndedState;

        if (!battleOver)
        {
            if (Keyboard.current.f5Key.wasPressedThisFrame) SaveGameToJson();
            if (Keyboard.current.f9Key.wasPressedThisFrame) LoadGameFromJson();
        }

        if (!enableQueryHotkeys) return;

        if (Keyboard.current.f1Key.wasPressedThisFrame) ShowStrongestPlayerUnit();
        if (Keyboard.current.f2Key.wasPressedThisFrame) ShowStrongestEnemyUnit();
        if (Keyboard.current.f3Key.wasPressedThisFrame) ShowUnitsSortedByHealth();
    }

    // ЗАПИТИ (LINQ)

    // Повне здоров'я стека: усі юніти стека разом.
    private static int GetTotalHealth(BattleUnit unit)
    {
        if (unit == null || unit.stackSize <= 0) return 0;
        int maxHp = (unit.data != null && unit.data.maxHealth > 0) ? unit.data.maxHealth : 1;
        return (unit.stackSize - 1) * maxHp + Mathf.Max(0, unit.currentHealth);
    }

    public List<BattleUnit> SearchUnitsByName(string keyword)
    {
        if (turnManager == null || string.IsNullOrEmpty(keyword)) return new List<BattleUnit>();

        return turnManager.allUnits
            .Where(u => u != null && u.data != null && u.data.unitName.Contains(keyword))
            .ToList();
    }

    // F1 - найсильніший юніт гравця, F2 - ворога
    public void ShowStrongestPlayerUnit()
    {
        ShowStrongestUnit(0);
    }

    public void ShowStrongestEnemyUnit()
    {
        ShowStrongestUnit(1);
    }

    public void ShowStrongestUnit(int teamId)
    {
        BattleUnit strongest = FindStrongestUnit(teamId);
        string teamLabel = GetTeamLabel(teamId);

        if (strongest == null)
        {
            Report($"[Запит] {teamLabel}: живих юнітів немає.");
            return;
        }

        Report($"[Запит] Найсильніший юніт ({teamLabel}): {DescribeUnit(strongest)}");
    }

    public BattleUnit FindStrongestUnit(int teamId)
    {
        if (turnManager == null) return null;

        return turnManager.allUnits
            .Where(u => u != null && u.teamId == teamId && u.stackSize > 0)
            .OrderByDescending(u => GetTotalHealth(u))
            .FirstOrDefault();
    }

    // F3 - сортування за HP
    public void ShowUnitsSortedByHealth()
    {
        List<BattleUnit> sorted = GetUnitsSortedByHealthAscending();

        if (sorted.Count == 0)
        {
            Report("[Запит] Живих юнітів немає.");
            return;
        }

        Report("[Запит] Юніти за зростанням здоров'я:");
        for (int i = 0; i < sorted.Count; i++)
        {
            Report($"{i + 1}. {DescribeUnit(sorted[i])}");
        }
    }

    public List<BattleUnit> GetUnitsSortedByHealthAscending()
    {
        if (turnManager == null) return new List<BattleUnit>();

        return turnManager.allUnits
            .Where(u => u != null && u.stackSize > 0)
            .OrderBy(u => GetTotalHealth(u))
            .ToList();
    }

    private string DescribeUnit(BattleUnit unit)
    {
        string name = (unit.data != null) ? unit.data.unitName : unit.gameObject.name;
        return $"{name} ({GetTeamLabel(unit.teamId)}), стек: {unit.stackSize}, загальне HP: {GetTotalHealth(unit)}";
    }

    private string GetTeamLabel(int teamId)
    {
        return teamId == 0 ? "гравець" : "ворог";
    }

    private void Report(string message)
    {
        Debug.Log(message);
        if (BattleLogUI.Instance != null)
        {
            BattleLogUI.Instance.LogCustomMessage(message);
        }
    }

    //  ЗБЕРЕЖЕННЯ / ЗАВАНТАЖЕННЯ
    [System.Serializable]
    public class UnitSaveData
    {
        public int index = -1; // позиція в registeredUnits (стабільний ідентифікатор юніта)
        public string unitName;
        public int stackSize;
        public int initialStackSize = -1;
        public int currentHealth;
        public int teamId;
        public int x, y;

        public int currentShots = -1;
        public int remainingRetaliations = -1;
        public bool hasWaited;
        public bool isDefending;
    }

    [System.Serializable]
    public class BattleStateContainer
    {
        public string heroName;
        public string activeUnitName;
        public int activeUnitIndex = -1;
        public int activeUnitTeamId = -1;
        public int activeUnitX;
        public int activeUnitY;
        public List<UnitSaveData> units = new List<UnitSaveData>();
    }

    private string GetSavePath()
    {
        return Path.Combine(Application.persistentDataPath, SaveFileName);
    }

    public void SaveGameToJson()
    {
        if (turnManager == null)
        {
            Debug.LogWarning("[Збереження] TurnManager не знайдено!");
            return;
        }

        BattleUnit current = turnManager.activeUnit;

        // Беремо всіх зареєстрованих юнітів бою, щоб зберегти і живих, і тих, хто вже загинув на момент збереження
        List<BattleUnit> sourceUnits = (turnManager.registeredUnits != null && turnManager.registeredUnits.Count > 0)
            ? turnManager.registeredUnits
            : turnManager.allUnits;

        BattleStateContainer state = new BattleStateContainer
        {
            heroName = turnManager.playerHeroName,
            activeUnitName = (current != null && current.data != null) ? current.data.unitName : string.Empty,
            activeUnitIndex = current != null ? sourceUnits.IndexOf(current) : -1,
            activeUnitTeamId = current != null ? current.teamId : -1,
            activeUnitX = current != null ? current.hexCoords.x : 0,
            activeUnitY = current != null ? current.hexCoords.y : 0
        };

        for (int i = 0; i < sourceUnits.Count; i++)
        {
            BattleUnit unit = sourceUnits[i];
            if (unit == null || unit.data == null) continue;

            state.units.Add(new UnitSaveData
            {
                index = i,
                unitName = unit.data.unitName,
                stackSize = Mathf.Max(0, unit.stackSize),
                initialStackSize = unit.initialStackSize,
                currentHealth = Mathf.Max(0, unit.currentHealth),
                teamId = unit.teamId,
                x = unit.hexCoords.x,
                y = unit.hexCoords.y,
                currentShots = unit.currentShots,
                remainingRetaliations = unit.remainingRetaliations,
                hasWaited = unit.hasWaited,
                isDefending = unit.isDefending
            });
        }

        string json = JsonUtility.ToJson(state, true);
        File.WriteAllText(GetSavePath(), json);
        Debug.Log($"[Бій збережено] Активний хід: {state.activeUnitName} (Team {state.activeUnitTeamId}). Записів: {state.units.Count}");

        if (BattleLogUI.Instance != null)
        {
            BattleLogUI.Instance.LogCustomMessage("Бій збережено.");
        }
    }

    public void LoadGameFromJson()
    {
        string path = GetSavePath();
        if (!File.Exists(path))
        {
            Debug.LogWarning($"[Відновлення] Файл збереження не знайдено за шляхом: {path}");
            return;
        }

        BattleStateContainer state = JsonUtility.FromJson<BattleStateContainer>(File.ReadAllText(path));

        if (state == null || state.units == null)
        {
            Debug.LogWarning("[Відновлення] Не вдалося прочитати дані з JSON.");
            return;
        }

        if (turnManager == null) turnManager = FindAnyObjectByType<TurnManager>();
        if (gridManager == null) gridManager = FindAnyObjectByType<HexGridManager>();
        if (inputHandler == null) inputHandler = FindAnyObjectByType<BattleInputHandler>();

        if (turnManager != null && !string.IsNullOrEmpty(state.heroName))
        {
            turnManager.playerHeroName = state.heroName;
        }

        // Збираємо всіх наявних юнітів (і з allUnits, і з registeredUnits, і на сцені на випадок видалення зі списків)
        List<BattleUnit> pool = new List<BattleUnit>();
        if (turnManager != null)
        {
            if (turnManager.registeredUnits != null) pool.AddRange(turnManager.registeredUnits.Where(u => u != null));
            if (turnManager.allUnits != null) pool.AddRange(turnManager.allUnits.Where(u => u != null));
        }
        pool.AddRange(FindObjectsByType<BattleUnit>(FindObjectsInactive.Include, FindObjectsSortMode.None));
        pool = pool.Distinct().ToList();

        // Зупиняємо рух та атаки, які ще тривають, щоб вони не перезаписали відновлені дані
        foreach (var unit in pool)
        {
            unit.StopAllCoroutines();
        }

        // Зіставлення за індексом можливе, якщо кількість юнітів збігається і всі записи мають індекс
        List<BattleUnit> registered = (turnManager != null) ? turnManager.registeredUnits : null;
        bool canMatchByIndex = registered != null
            && registered.Count == state.units.Count
            && state.units.All(s => s.index >= 0 && s.index < registered.Count && registered[s.index] != null);

        BattleUnit restoredActiveUnit = null;

        foreach (var saved in state.units)
        {
            BattleUnit matchedUnit = canMatchByIndex
                ? registered[saved.index]
                : FindMatchingUnit(pool, saved);

            if (matchedUnit == null) continue;

            pool.Remove(matchedUnit);
            ApplySavedUnitState(matchedUnit, saved);

            if (restoredActiveUnit != null || matchedUnit.stackSize <= 0) continue;

            bool isActive = canMatchByIndex && state.activeUnitIndex >= 0
                ? saved.index == state.activeUnitIndex
                : state.activeUnitTeamId >= 0
                    && matchedUnit.teamId == state.activeUnitTeamId
                    && matchedUnit.data != null
                    && matchedUnit.data.unitName == state.activeUnitName;

            if (isActive)
            {
                restoredActiveUnit = matchedUnit;
            }
        }

        if (turnManager != null)
        {
            if (restoredActiveUnit == null && state.activeUnitTeamId >= 0)
            {
                restoredActiveUnit = turnManager.allUnits.FirstOrDefault(u =>
                    u != null &&
                    u.stackSize > 0 &&
                    u.teamId == state.activeUnitTeamId &&
                    u.hexCoords == new Vector2Int(state.activeUnitX, state.activeUnitY));
            }

            turnManager.RestoreActiveUnit(restoredActiveUnit);
        }

        if (inputHandler != null)
        {
            inputHandler.RefreshAfterLoad();
        }

        string activeName = (turnManager != null && turnManager.activeUnit != null && turnManager.activeUnit.data != null)
            ? turnManager.activeUnit.data.unitName
            : "невизначено";
        Debug.Log($"[Бій відновлено] Поточний хід: {activeName}");

        if (BattleLogUI.Instance != null)
        {
            BattleLogUI.Instance.LogCustomMessage("Бій відновлено.");
        }
    }

    private BattleUnit FindMatchingUnit(List<BattleUnit> pool, UnitSaveData saved)
    {
        BattleUnit exact = pool.FirstOrDefault(u =>
            u.teamId == saved.teamId &&
            u.data != null &&
            u.data.unitName == saved.unitName);

        if (exact != null) return exact;

        return pool.FirstOrDefault(u => u.teamId == saved.teamId);
    }

    private void ApplySavedUnitState(BattleUnit unit, UnitSaveData saved)
    {
        Vector2Int targetCoords = new Vector2Int(saved.x, saved.y);
        int hp = saved.currentHealth > 0
            ? saved.currentHealth
            : (unit.data != null ? unit.data.maxHealth : 1);

        unit.RestoreAliveState(saved.stackSize, hp, targetCoords);

        // Поля, яких раніше не було в сейвах: -1 означає «значення відсутнє у старому файлі»
        if (saved.initialStackSize >= 0) unit.initialStackSize = saved.initialStackSize;
        if (saved.currentShots >= 0) unit.currentShots = saved.currentShots;
        if (saved.remainingRetaliations >= 0) unit.remainingRetaliations = saved.remainingRetaliations;

        unit.hasWaited = saved.hasWaited;
        unit.isDefending = saved.isDefending;

        if (gridManager != null &&
            gridManager.gridArray != null &&
            targetCoords.x >= 0 && targetCoords.x < gridManager.columns &&
            targetCoords.y >= 0 && targetCoords.y < gridManager.rows)
        {
            GameObject hexObj = gridManager.gridArray[targetCoords.x, targetCoords.y];
            if (hexObj != null)
            {
                Vector3 pos = hexObj.transform.position;
                pos.z = unit.transform.position.z;
                unit.transform.position = pos;
            }
        }
    }
}