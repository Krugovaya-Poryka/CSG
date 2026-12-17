using UnityEngine;

public enum UnitAnim { Idle, Walk, WalkUp, WalkDown, Attack, AttackUp, AttackDown, Hit, Death }

public class UnitAnimator : MonoBehaviour
{
    private SpriteRenderer target;
    private UnitAnimationSet set;
    private Sprite fallbackSprite;

    private UnitAnim loopAnim = UnitAnim.Idle;
    private UnitAnim currentAnim = UnitAnim.Idle;
    private bool isOneShot;
    private bool isDead;
    private bool finished;
    private float time;
    private int facingY;

    public void Init(SpriteRenderer renderer, UnitAnimationSet animationSet, Sprite staticFallback = null)
    {
        target = renderer;
        set = animationSet;
        fallbackSprite = staticFallback;
        Revive();
    }

    public bool Has(UnitAnim anim)
    {
        Sprite[] frames = set != null ? set.GetFrames(anim) : null;
        return frames != null && frames.Length > 0;
    }

    public float GetDuration(UnitAnim anim)
    {
        if (!Has(anim)) return 0f;
        return set.GetFrames(anim).Length / Mathf.Max(1f, set.GetFps(anim));
    }

    public float GetImpactDelay(UnitAnim anim)
    {
        if (!Has(anim)) return 0f;
        int frame = Mathf.Clamp(set.GetImpactFrame(anim), 0, set.GetFrames(anim).Length - 1);
        return frame / Mathf.Max(1f, set.GetFps(anim));
    }

    public UnitAnim GetWalkAnimation(int verticalDirection)
    {
        UnitAnim wanted = verticalDirection > 0 ? UnitAnim.WalkUp
            : verticalDirection < 0 ? UnitAnim.WalkDown : UnitAnim.Walk;
        return Has(wanted) ? wanted : UnitAnim.Walk;
    }

    public UnitAnim GetAttackAnimation(int verticalDirection)
    {
        UnitAnim wanted = verticalDirection > 0 ? UnitAnim.AttackUp
            : verticalDirection < 0 ? UnitAnim.AttackDown : UnitAnim.Attack;
        if (Has(wanted)) return wanted;
        return Has(UnitAnim.Attack) ? UnitAnim.Attack : wanted;
    }

    public void SetFacingDirection(int verticalDirection)
    {
        facingY = verticalDirection > 0 ? 1 : verticalDirection < 0 ? -1 : 0;
        if (!isOneShot && !isDead && currentAnim == UnitAnim.Idle) ShowIdleForFacing();
    }

    public void SetLoop(UnitAnim anim)
    {
        if (isDead) return;
        loopAnim = ResolveLoop(anim);
        if (!isOneShot && (currentAnim != loopAnim || finished)) PlayLoop(loopAnim);
    }

    // Allows charge/attack clips to loop while a unit moves along its approach path.
    public void SetLoopExact(UnitAnim anim)
    {
        if (isDead) return;
        loopAnim = Has(anim) ? anim : ResolveLoop(UnitAnim.Walk);
        if (!isOneShot && (currentAnim != loopAnim || finished)) PlayLoop(loopAnim);
    }

    public bool PlayOnce(UnitAnim anim)
    {
        if (isDead || !Has(anim)) return false;
        Play(anim, true);
        return true;
    }

    public void PlayDeath()
    {
        if (!Has(UnitAnim.Death)) return;
        isDead = true;
        Play(UnitAnim.Death, true);
    }

    public void ShowDeadInstantly()
    {
        if (!Has(UnitAnim.Death)) return;
        isDead = true;
        finished = true;
        Sprite[] frames = set.GetFrames(UnitAnim.Death);
        if (target != null) target.sprite = frames[frames.Length - 1];
    }

    public void Revive()
    {
        isDead = false;
        isOneShot = false;
        loopAnim = UnitAnim.Idle;
        ShowIdleForFacing();
    }

    private UnitAnim ResolveLoop(UnitAnim requested)
    {
        if (requested == UnitAnim.Idle) return UnitAnim.Idle;

        if (Has(requested)) return requested;
        if (requested == UnitAnim.WalkUp || requested == UnitAnim.WalkDown)
            return Has(UnitAnim.Walk) ? UnitAnim.Walk : UnitAnim.Idle;
        return UnitAnim.Idle;
    }

    private void ShowIdleForFacing()
    {
        UnitAnim directionalWalk = facingY > 0 ? UnitAnim.WalkUp
            : facingY < 0 ? UnitAnim.WalkDown : UnitAnim.Walk;
        Sprite[] frames = Has(directionalWalk) ? set.GetFrames(directionalWalk)
            : Has(UnitAnim.Walk) ? set.GetFrames(UnitAnim.Walk)
            : Has(UnitAnim.Idle) ? set.GetFrames(UnitAnim.Idle) : null;

        currentAnim = UnitAnim.Idle;
        loopAnim = UnitAnim.Idle;
        finished = true; // Idle is a held frame, not a looping walk cycle.
        time = 0f;
        if (target != null)
            target.sprite = frames != null && frames.Length > 0 ? frames[0] : fallbackSprite;
    }

    private void PlayLoop(UnitAnim anim)
    {
        if (anim == UnitAnim.Idle)
        {
            ShowIdleForFacing();
            return;
        }
        currentAnim = anim;
        isOneShot = false;
        finished = false;
        time = 0f;
        Sprite[] frames = set != null ? set.GetFrames(anim) : null;
        if (target != null)
            target.sprite = frames != null && frames.Length > 0 ? frames[0] : fallbackSprite;
    }

    private void Play(UnitAnim anim, bool oneShot)
    {
        currentAnim = anim;
        isOneShot = oneShot;
        finished = false;
        time = 0f;
        Sprite[] frames = set != null ? set.GetFrames(anim) : null;
        if (target != null && frames != null && frames.Length > 0) target.sprite = frames[0];
    }

    private void Update()
    {
        if (target == null || set == null || finished) return;
        Sprite[] frames = set.GetFrames(currentAnim);
        if (frames == null || frames.Length == 0) return;

        time += Time.deltaTime;
        int index = Mathf.FloorToInt(time * Mathf.Max(1f, set.GetFps(currentAnim)));
        if (!isOneShot)
        {
            target.sprite = frames[index % frames.Length];
            return;
        }

        if (index < frames.Length)
        {
            target.sprite = frames[index];
            return;
        }

        target.sprite = frames[frames.Length - 1];
        if (isDead) finished = true;
        else
        {
            isOneShot = false;
            if (loopAnim == UnitAnim.Idle) ShowIdleForFacing();
            else PlayLoop(loopAnim);
        }
    }
}
