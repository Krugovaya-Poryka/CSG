using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using UnityEngine.UI;
using TMPro;

public enum AttackApproachMode
{
    WalkThenAttack,       // Звичайний ближній бій: підхід, потім окрема атака.
    AttackWhileMoving     // Атака-підхід: атакувальна анімація програється під час руху.
}

public class BattleUnit : MonoBehaviour
{
    public UnitData data;
    public int stackSize;
    public int currentHealth;
    public int teamId;
    public Vector2Int hexCoords;

    public int remainingRetaliations;
    public int currentShots;
    public int initialStackSize;
    public bool hasWaited = false;
    public bool isDefending = false;

    [Header("Анімація атаки під час підходу")]
    public AttackApproachMode attackApproachMode = AttackApproachMode.WalkThenAttack;

    [Header("Візуалізація")]
    public SpriteRenderer unitSprite;
    public Transform textureChild;
    public GameObject damageTextPrefab;
    public TMP_Text stackText;
    public Image stackBgImage;
    public Color playerColor = new Color(24f / 255f, 113f / 255f, 202f / 255f, 1f);
    public Color enemyColor = new Color(195f / 255f, 19f / 255f, 19f / 255f, 1f);

    private const float FallbackImpactDelay = 0.15f;
    private const float FallbackAttackDuration = 0.4f;

    private UnitAnimator animator;
    private BattleHeroBonus heroBonus;

    // Нащадки перевизначають: стрілець у ближньому бою (атака і контратака) б'є вдвічі слабше
    protected virtual bool HasMeleePenalty => false;

    private BattleHeroBonus HeroBonus
    {
        get
        {
            if (heroBonus == null) heroBonus = GetComponent<BattleHeroBonus>();
            return heroBonus;
        }
    }

    public virtual void Init(UnitData unitData, int count, int team)
    {
        data = unitData;
        stackSize = count;
        initialStackSize = count;
        teamId = team;
        currentHealth = data != null ? data.maxHealth : 1;
        currentShots = data != null ? data.maxShots : 0;
        remainingRetaliations = data != null ? data.retaliationsCount : 0;

        if (unitSprite == null) unitSprite = GetComponentInChildren<SpriteRenderer>();
        if (textureChild == null) textureChild = transform.Find("Texture");
        if (stackText == null) stackText = GetComponentInChildren<TMP_Text>();
        if (stackBgImage == null && stackText != null) stackBgImage = stackText.GetComponentInParent<Image>();

        if (unitSprite != null && data != null && data.idleSprite != null)
            unitSprite.sprite = data.idleSprite;

        // Якщо в UnitData задано анімації, вони перекриють статичний спрайт
        animator = GetComponent<UnitAnimator>();
        if (animator == null) animator = gameObject.AddComponent<UnitAnimator>();
        animator.Init(unitSprite, data != null ? data.animations : null, data != null ? data.idleSprite : null);

        ApplyTeamColor();
        UpdateStackText();
    }

    protected void ApplyTeamColor()
    {
        if (stackBgImage != null)
            stackBgImage.color = (teamId == 0) ? playerColor : enemyColor;
    }

    public void UpdateStackText()
    {
        if (stackText != null)
        {
            stackText.text = stackSize.ToString();
            if (stackBgImage != null) stackBgImage.gameObject.SetActive(stackSize > 0);
            else stackText.gameObject.SetActive(stackSize > 0);
        }
    }

    // Захист (isDefending) уже врахований у CalculateDamageTo, тому тут просто віднімаємо HP
    public void TakeDamage(int damage)
    {
        int totalDamage = damage;
        int maxHp = (data != null && data.maxHealth > 0) ? data.maxHealth : 1;

        while (totalDamage > 0 && stackSize > 0)
        {
            if (totalDamage < currentHealth) { currentHealth -= totalDamage; totalDamage = 0; }
            else { totalDamage -= currentHealth; stackSize--; currentHealth = maxHp; }
        }

        if (damageTextPrefab != null)
        {
            Vector3 spawnPos = transform.position + new Vector3(0, 1.8f, -0.5f);
            GameObject textObj = Instantiate(damageTextPrefab, spawnPos, Quaternion.identity);
            FloatingText floatText = textObj.GetComponent<FloatingText>();
            if (floatText != null) floatText.Setup(damage);
        }

        UpdateStackText();

        if (stackSize <= 0)
        {
            stackSize = 0;
            Die();
        }
        else if (animator != null)
        {
            animator.PlayOnce(UnitAnim.Hit);
        }
    }

    public void ResetRoundData()
    {
        hasWaited = false;
        remainingRetaliations = data != null ? data.retaliationsCount : 0;
        isDefending = false;
    }

    public void FaceTarget(Vector3 targetPos)
    {
        float deltaX = targetPos.x - transform.position.x;
        if (Mathf.Abs(deltaX) > 0.01f)
        {
            if (textureChild == null) textureChild = transform.Find("Texture");
            if (textureChild != null)
            {
                Vector3 scale = textureChild.localScale;
                scale.x = (deltaX < 0) ? -Mathf.Abs(scale.x) : Mathf.Abs(scale.x);
                textureChild.localScale = scale;
            }
        }
    }

    public virtual bool CanAttackWithoutMoving(BattleUnit target, int distance, bool isBlockedByEnemy)
    {
        return distance == 1;
    }

    public virtual void PerformAttack(BattleUnit target, System.Action onComplete)
    {
        onComplete?.Invoke();
    }

    // ---------- Спільна логіка атаки (для нащадків) ----------

    // Один удар: анімація, шкода в момент удару, повернення в Idle. Контратаку тут не запускаємо
    protected IEnumerator AttackRoutine(BattleUnit target, bool meleePenalty, bool isRetaliation, bool skipAttackVisual = false)
    {
        FaceTarget(target.transform.position);
        int verticalDirection = target != null ? target.hexCoords.y - hexCoords.y : 0;
        if (animator != null) animator.SetFacingDirection(verticalDirection);

        float impactDelay;
        float duration;
        if (skipAttackVisual)
        {
            impactDelay = 0f;
            duration = 0f;
        }
        else
        {
            BeginAttackVisual(target, out impactDelay, out duration);
        }
        yield return new WaitForSeconds(impactDelay);

        int damage = CalculateDamageTo(target, meleePenalty);
        if (BattleLogUI.Instance != null) BattleLogUI.Instance.LogAttack(this, target, damage, isRetaliation);
        target.TakeDamage(damage);
        if (isRetaliation) remainingRetaliations--;

        yield return new WaitForSeconds(Mathf.Max(0f, duration - impactDelay));
        EndAttackVisual();
    }

    // Вибір варіанта атаки за положенням цілі: вище / нижче / той самий ряд.
    // Ряд (y) росте вгору по екрану. Варіанти потрібні лише для ближнього бою (сусідній гекс)
    public UnitAnim GetAttackAnimationForTarget(BattleUnit target)
    {
        if (animator == null || target == null) return UnitAnim.Attack;
        int dy = target.hexCoords.y - hexCoords.y;
        return animator.GetAttackAnimation(dy);
    }

    public bool HasAnimation(UnitAnim anim)
    {
        return animator != null && animator.Has(anim);
    }

    private void BeginAttackVisual(BattleUnit target, out float impactDelay, out float duration)
    {
        UnitAnim anim = GetAttackAnimationForTarget(target);
        if (animator != null && animator.PlayOnce(anim))
        {
            impactDelay = animator.GetImpactDelay(anim);
            duration = animator.GetDuration(anim);
            return;
        }

        // Старий варіант зі статичним спрайтом залишається резервним.
        if (unitSprite != null && data != null && data.attackSprite != null)
            unitSprite.sprite = data.attackSprite;

        impactDelay = FallbackImpactDelay;
        duration = FallbackAttackDuration;
    }

    // Удар у ближньому бою + контратака цілі
    protected void StartMeleeAttack(BattleUnit target, System.Action onComplete, bool skipAttackVisual = false)
    {
        StartCoroutine(MeleeAttackWithRetaliation(target, onComplete, skipAttackVisual));
    }

    private IEnumerator MeleeAttackWithRetaliation(BattleUnit target, System.Action onComplete, bool skipAttackVisual)
    {
        yield return AttackRoutine(target, HasMeleePenalty, false, skipAttackVisual);

        if (target.stackSize > 0 && target.remainingRetaliations > 0)
        {
            yield return target.RetaliateRoutine(this);
        }

        onComplete?.Invoke();
    }

    public IEnumerator RetaliateRoutine(BattleUnit attacker)
    {
        return AttackRoutine(attacker, HasMeleePenalty, true);
    }

    private void EndAttackVisual()
    {
        if (animator != null)
        {
            animator.SetLoop(UnitAnim.Idle);
            return;
        }

        if (unitSprite != null && data != null && data.idleSprite != null)
            unitSprite.sprite = data.idleSprite;
    }

    public virtual void PerformAttackAfterCharge(BattleUnit target, System.Action onComplete)
    {
        PerformAttack(target, onComplete);
    }

    // ---------- Розрахунок шкоди ----------

    public int CalculateDamageTo(BattleUnit target, bool isMeleePenalty = false)
    {
        if (data == null || target == null || target.data == null) return 1;

        int baseDamageSum = 0;
        for (int i = 0; i < stackSize; i++) baseDamageSum += Random.Range(data.minDamage, data.maxDamage + 1);

        int attackSkill = data.attack + (HeroBonus != null ? HeroBonus.attack : 0);
        int defenseSkill = target.data.defense + (target.HeroBonus != null ? target.HeroBonus.defense : 0);

        float modifier = 1.0f;
        if (attackSkill > defenseSkill) modifier += Mathf.Min((attackSkill - defenseSkill) * 0.05f, 3.0f);
        else if (attackSkill < defenseSkill) modifier = Mathf.Max(modifier - ((defenseSkill - attackSkill) * 0.025f), 0.3f);

        if (isMeleePenalty) modifier *= 0.5f;
        if (target.isDefending) modifier *= 0.8f;

        return Mathf.Max(1, Mathf.RoundToInt(baseDamageSum * modifier));
    }

    // ---------- Рух ----------

    public IEnumerator MoveAlongPath(
        List<GameObject> path,
        Vector2Int finalCoords,
        System.Action onComplete,
        UnitAnim? forcedLoopAnimation = null)
    {
        int lastVerticalDirection = 0;

        foreach (GameObject hexObj in path)
        {
            if (hexObj == null) continue;

            BattleHex pathHex = hexObj.GetComponent<BattleHex>();
            Vector2Int nextCoords = pathHex != null
                ? new Vector2Int(pathHex.x, pathHex.y)
                : finalCoords;
            int verticalDirection = nextCoords.y - hexCoords.y;
            lastVerticalDirection = verticalDirection;

            FaceTarget(hexObj.transform.position);
            if (animator != null)
            {
                animator.SetFacingDirection(verticalDirection);
                if (forcedLoopAnimation.HasValue)
                    animator.SetLoopExact(forcedLoopAnimation.Value);
                else
                    animator.SetLoop(animator.GetWalkAnimation(verticalDirection));
            }

            Vector3 targetPos = hexObj.transform.position;
            targetPos.z = transform.position.z;
            while (Vector3.Distance(transform.position, targetPos) > 0.05f)
            {
                transform.position = Vector3.MoveTowards(transform.position, targetPos, 6f * Time.deltaTime);
                yield return null;
            }
            transform.position = targetPos;
            hexCoords = nextCoords;
        }

        hexCoords = finalCoords;
        if (animator != null)
        {
            if (lastVerticalDirection != 0) animator.SetFacingDirection(lastVerticalDirection);
            animator.SetLoop(UnitAnim.Idle);
        }
        onComplete?.Invoke();
    }

    // ---------- Смерть і відновлення ----------

    private void Die()
    {
        Collider2D col = GetComponentInChildren<Collider2D>();
        if (col != null) col.enabled = false;

        if (animator != null && animator.Has(UnitAnim.Death))
        {
            animator.PlayDeath();
        }
        else if (unitSprite != null)
        {
            unitSprite.color = new Color(0.3f, 0.3f, 0.3f, 0.5f);
        }

        gameObject.name += "_Corpse";
    }

    public void ApplyDefenseBuff()
    {
        isDefending = true;
    }

    public void RestoreAliveState(int newStackSize, int newHealth, Vector2Int newCoords)
    {
        hexCoords = newCoords;
        stackSize = Mathf.Max(0, newStackSize);
        currentHealth = (data != null && data.maxHealth > 0)
            ? Mathf.Clamp(newHealth, stackSize > 0 ? 1 : 0, data.maxHealth)
            : Mathf.Max(0, newHealth);

        if (gameObject.name.EndsWith("_Corpse"))
        {
            gameObject.name = gameObject.name.Substring(0, gameObject.name.Length - "_Corpse".Length);
        }

        Collider2D[] cols = GetComponentsInChildren<Collider2D>(true);
        foreach (var col in cols)
        {
            if (col != null) col.enabled = (stackSize > 0);
        }

        bool hasDeathAnim = animator != null && animator.Has(UnitAnim.Death);

        if (unitSprite != null)
        {
            unitSprite.color = (stackSize > 0 || hasDeathAnim) ? Color.white : new Color(0.3f, 0.3f, 0.3f, 0.5f);
        }

        if (stackSize > 0 && data != null && data.idleSprite != null && unitSprite != null)
        {
            unitSprite.sprite = data.idleSprite;
        }

        if (animator != null)
        {
            if (stackSize > 0) animator.Revive();
            else animator.ShowDeadInstantly();
        }

        ApplyTeamColor();
        UpdateStackText();
    }
}