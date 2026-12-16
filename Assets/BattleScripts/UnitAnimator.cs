using UnityEngine;

public enum UnitAnim { Idle, Walk, Attack, AttackUp, AttackDown, Hit, Death }

public class UnitAnimator : MonoBehaviour
{
    private SpriteRenderer target;
    private UnitAnimationSet set;

    private UnitAnim loopAnim = UnitAnim.Idle;
    private UnitAnim currentAnim = UnitAnim.Idle;
    private bool isOneShot;
    private bool isDead;
    private bool finished;
    private float time;

    public void Init(SpriteRenderer renderer, UnitAnimationSet animationSet)
    {
        target = renderer;
        set = animationSet;
        Revive();
    }

    public bool Has(UnitAnim anim)
    {
        if (set == null) return false;
        Sprite[] frames = set.GetFrames(anim);
        return frames != null && frames.Length > 0;
    }

    public float GetDuration(UnitAnim anim)
    {
        if (!Has(anim)) return 0f;
        return set.GetFrames(anim).Length / Mathf.Max(1f, set.GetFps(anim));
    }

    // Через скільки секунд після старту атаки треба наносити шкоду
    public float GetImpactDelay(UnitAnim anim)
    {
        if (!Has(anim)) return 0f;

        int frame = Mathf.Clamp(set.GetImpactFrame(anim), 0, set.GetFrames(anim).Length - 1);
        return frame / Mathf.Max(1f, set.GetFps(anim));
    }

    // Зациклена анімація (Idle / Walk). Якщо йде разова (удар, шкода) — вона догравається, потім вмикається цикл
    public void SetLoop(UnitAnim anim)
    {
        loopAnim = Has(anim) ? anim : UnitAnim.Idle;
        if (!isOneShot && !isDead) Play(loopAnim, false);
    }

    public void PlayOnce(UnitAnim anim)
    {
        if (isDead || !Has(anim)) return;
        Play(anim, true);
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

        Sprite[] frames = set.death;
        if (target != null) target.sprite = frames[frames.Length - 1];
    }

    public void Revive()
    {
        isDead = false;
        loopAnim = UnitAnim.Idle;
        Play(UnitAnim.Idle, false);
    }

    private void Play(UnitAnim anim, bool oneShot)
    {
        currentAnim = anim;
        isOneShot = oneShot;
        finished = false;
        time = 0f;

        Sprite[] frames = set != null ? set.GetFrames(anim) : null;
        if (target != null && frames != null && frames.Length > 0)
        {
            target.sprite = frames[0];
        }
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

        // Разова анімація закінчилась
        target.sprite = frames[frames.Length - 1];

        if (isDead) finished = true;       // смерть: лишається останній кадр
        else Play(loopAnim, false);        // удар/шкода: повертаємось до Idle або Walk
    }
}