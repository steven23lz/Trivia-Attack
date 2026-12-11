using System;
using System.Collections;
using UnityEngine;

namespace TriviaAttack
{
    /// <summary>A fighter in battle: health, the dash-in attack, and the hurt / death reactions.</summary>
    [RequireComponent(typeof(SpriteAnimator))]
    public class Combatant : MonoBehaviour
    {
        public string displayName = "Quill";
        public int maxHealth = 100;
        [Tooltip("Damage per hit for enemies, before their combo. The player's damage comes from DamageFormula.")]
        public int attackDamage = 10;
        [Tooltip("Distance in units from the target where the attack is made; the fighter dashes there and back.")]
        public float strikeDistance = 0.65f;
        [Tooltip("Extra distance in units that attackers keep from this fighter, for big ones.")]
        public float bulk;
        public float dashSeconds = 0.15f;
        [Tooltip("Seconds an enemy takes to walk or fly in.")]
        public float enterSeconds = 0.8f;
        [Tooltip("Quill only: a Sliced sprite (inactive child at the hand) that stretches into the target for the Mega Pencil.")]
        public SpriteRenderer megaPencil;
        public float megaPencilSeconds = 0.12f;
        [Tooltip("Chance that an attack is a ranged cast (from EnemyData).")]
        public float castChance;
        public Sprite castProjectile;
        [Tooltip("Pixels from the feet where the projectile leaves, as the art faces.")]
        public Vector2 castOrigin;
        public float projectileSeconds = 0.35f;
        [Tooltip("Quill: hits play the hurt sound and his fall no enemy-defeat sound.")]
        public bool isHero;

        public int Health { get; private set; }
        public bool IsDead => Health <= 0;
        /// <summary>True while the hurt, block or death animation is playing.</summary>
        public bool IsReacting { get; private set; }
        /// <summary>Set by the Shield power-up: the next hit is blocked.</summary>
        public bool Shielded { get; set; }
        /// <summary>Fired with (health, maxHealth) whenever health changes.</summary>
        public event Action<int, int> HealthChanged;
        /// <summary>
        /// Fired the moment a hit lands, with (this fighter, the damage, whether the Shield blocked it). BattleFeel
        /// answers it with the hit burst, the damage number and the shake.
        /// </summary>
        public event Action<Combatant, int, bool> Struck;

        SpriteAnimator anim;
        SpriteRenderer sprite;
        // What an attack in progress has set up, so Interrupt can undo it if the battle stops mid-swing.
        Action<string> frameHandler;
        Vector3 attackHome;
        bool awayFromHome, homeFacesRight;
        GameObject projectile;

        void Awake()
        {
            anim = GetComponent<SpriteAnimator>();
            sprite = GetComponent<SpriteRenderer>();
            Health = maxHealth;
        }

        /// <summary>Turns this fighter into the given enemy at full health; used for each enemy of a wave.</summary>
        /// <param name="level">Above 1 (Survival's later waves), the enemy is tougher and shows "Lv" in its name.</param>
        public void Setup(EnemyData data, int level = 1)
        {
            displayName = level > 1 ? $"{data.displayName} Lv{level}" : data.displayName;
            maxHealth = DamageFormula.LevelledHealth(data.maxHealth, level);
            attackDamage = DamageFormula.LevelledDamage(data.attackDamage, level);
            strikeDistance = data.strikeDistance;
            bulk = data.bulk;
            castChance = data.castChance;
            castProjectile = data.castProjectile;
            castOrigin = data.castOrigin;
            transform.localScale = Vector3.one * data.scale;
            sprite.color = data.tint;
            anim.SetClips(data.clips, data.startClip);
            Health = maxHealth;
            IsReacting = false;
            HealthChanged?.Invoke(Health, maxHealth);
        }

        /// <summary>Walks or flies in from `from` to `to`.</summary>
        public IEnumerator Enter(Vector3 from, Vector3 to)
        {
            transform.position = from;
            yield return MoveTo(to, enterSeconds);
            anim.Play(anim.startClip);
        }

        public IEnumerator FadeOut(float seconds)
        {
            Color color = sprite.color;
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                sprite.color = new Color(color.r, color.g, color.b, color.a * (1f - t));
                yield return null;
            }
            sprite.color = new Color(color.r, color.g, color.b, 0f);
        }

        /// <summary>
        /// Dashes to the target, plays "attack", deals damage on the clip's event frame, dashes home,
        /// and waits for the target's hurt or death animation to finish. Casters sometimes Cast instead.
        /// </summary>
        public IEnumerator Attack(Combatant target, int damage)
        {
            if (castProjectile != null && anim.HasClip("cast") && UnityEngine.Random.value < castChance)
            {
                yield return Cast(target, damage);
                yield break;
            }

            Vector3 home = attackHome = transform.position;
            awayFromHome = true;
            Vector3 targetPos = target.transform.position;
            homeFacesRight = targetPos.x > home.x;
            float side = Mathf.Sign(home.x - targetPos.x);
            yield return MoveTo(new Vector3(targetPos.x + side * (strikeDistance + target.bulk), home.y, home.z), dashSeconds);

            bool hit = false, finished = false;
            void OnEventFrame(string clip)
            {
                if (clip != "attack" || hit) return;
                hit = true;
                target.TakeHit(damage);
            }
            ListenForEventFrame(OnEventFrame);
            anim.Play("attack", restart: true, onComplete: () => finished = true);
            yield return new WaitUntil(() => finished);
            ListenForEventFrame(null);
            if (!hit) target.TakeHit(damage);   // a clip without an event frame still lands

            yield return MoveTo(home, dashSeconds);
            awayFromHome = false;
            anim.Face(targetPos.x > home.x);
            anim.Play(anim.startClip);
            yield return new WaitWhile(() => target.IsReacting);
        }

        /// <summary>
        /// Mega Pencil: plays "attack" without dashing, holds the slash pose while the long pencil shoots into
        /// the target and deals the damage, then pulls it back.
        /// </summary>
        public IEnumerator PencilStrike(Combatant target, int damage)
        {
            bool fired = false, finished = false;
            void OnEventFrame(string clip)
            {
                if (clip != "attack") return;
                fired = true;
                anim.Paused = true;
            }
            ListenForEventFrame(OnEventFrame);
            anim.Play("attack", restart: true, onComplete: () => finished = true);
            yield return new WaitUntil(() => fired || finished);
            ListenForEventFrame(null);

            var sprite = megaPencil.sprite;
            float shortest = (sprite.border.x + sprite.border.z) / sprite.pixelsPerUnit;   // eraser end + tip
            float longest = Mathf.Abs(target.transform.position.x - megaPencil.transform.position.x);
            megaPencil.gameObject.SetActive(true);
            AudioManager.Play(Sfx.Whoosh);
            yield return StretchPencil(shortest, longest);
            target.TakeHit(damage);
            yield return new WaitForSeconds(0.3f);
            yield return StretchPencil(longest, shortest);
            megaPencil.gameObject.SetActive(false);

            anim.Paused = false;
            yield return new WaitUntil(() => finished);
            anim.Play(anim.startClip);
            yield return new WaitWhile(() => target.IsReacting);
        }

        /// <summary>
        /// Plays "cast" where it stands (Professor Blot charges an F-grade orb), then throws castProjectile from
        /// the hand into the target, which takes the damage when it lands.
        /// </summary>
        IEnumerator Cast(Combatant target, int damage)
        {
            bool finished = false;
            anim.Play("cast", restart: true, onComplete: () => finished = true);
            yield return new WaitUntil(() => finished);   // the last frame holds the fully charged orb
            anim.Play(anim.startClip);

            AudioManager.Play(Sfx.Throw);
            var thrown = new GameObject("Projectile").AddComponent<SpriteRenderer>();
            projectile = thrown.gameObject;
            thrown.sprite = castProjectile;
            thrown.sortingOrder = sprite.sortingOrder + 2;
            float side = sprite.flipX ? -1f : 1f;   // castOrigin is measured on the unflipped art
            Vector3 from = transform.position + new Vector3(castOrigin.x * side, castOrigin.y) * transform.localScale.x / GameRules.PixelsPerUnit;
            Vector3 to = target.transform.position + Vector3.up * 0.4f;   // the target's chest
            for (float t = 0f; t < 1f; t += Time.deltaTime / projectileSeconds)
            {
                thrown.transform.position = Vector3.Lerp(from, to, t) + Vector3.up * (0.25f * Mathf.Sin(t * Mathf.PI));   // a low arc
                yield return null;
            }
            Destroy(projectile);
            projectile = null;
            target.TakeHit(damage);
            yield return new WaitWhile(() => target.IsReacting);
        }

        IEnumerator StretchPencil(float from, float to)
        {
            float height = megaPencil.size.y;
            for (float t = 0f; t < 1f; t += Time.deltaTime / megaPencilSeconds)
            {
                megaPencil.size = new Vector2(Mathf.Lerp(from, to, t), height);
                yield return null;
            }
            megaPencil.size = new Vector2(to, height);
        }

        /// <summary>Swaps the handler for the attack clip's event frame (null: none), keeping track of it for Interrupt.</summary>
        void ListenForEventFrame(Action<string> handler)
        {
            if (frameHandler != null) anim.OnEventFrame -= frameHandler;
            frameHandler = handler;
            if (handler != null) anim.OnEventFrame += handler;
        }

        /// <summary>
        /// Undoes an attack the battle stopped part-way (Quit from the pause menu stops its coroutines): the hit no
        /// longer lands, a thrown projectile disappears, the Mega Pencil is put away and the fighter is back home in
        /// its idle pose. Does nothing between attacks.
        /// </summary>
        public void Interrupt()
        {
            ListenForEventFrame(null);
            if (projectile)
            {
                Destroy(projectile);
                projectile = null;
            }
            if (megaPencil) megaPencil.gameObject.SetActive(false);
            anim.Paused = false;
            if (awayFromHome)
            {
                transform.position = attackHome;
                anim.Face(homeFacesRight);
                awayFromHome = false;
            }
            if (!IsDead && !IsReacting) anim.Play(anim.startClip);
        }

        /// <summary>Raises or lowers max health and fills up to it (badge perks at a battle's start).</summary>
        public void SetMaxHealth(int max)
        {
            maxHealth = Mathf.Max(1, max);
            Health = maxHealth;
            HealthChanged?.Invoke(Health, maxHealth);
        }

        /// <summary>Adds health up to maxHealth; returns how much it actually went up.</summary>
        public int Heal(int amount)
        {
            int before = Health;
            Health = Mathf.Min(maxHealth, Health + amount);
            if (Health > before) AudioManager.Play(Sfx.Heal);
            HealthChanged?.Invoke(Health, maxHealth);
            return Health - before;
        }

        /// <summary>Brings a defeated fighter back with the given health (Extra Life).</summary>
        public void Revive(int health)
        {
            Health = Mathf.Clamp(health, 1, maxHealth);
            AudioManager.Play(Sfx.Heal);
            IsReacting = false;
            HealthChanged?.Invoke(Health, maxHealth);
            anim.Play(anim.startClip);
        }

        public void TakeHit(int damage)
        {
            if (Shielded)
            {
                Shielded = false;
                AudioManager.Play(Sfx.Block);
                Struck?.Invoke(this, 0, true);
                if (anim.HasClip("block"))
                {
                    IsReacting = true;
                    anim.Play("block", restart: true, onComplete: () =>
                    {
                        anim.Play(anim.startClip);
                        IsReacting = false;
                    });
                }
                return;
            }

            Health = Mathf.Max(0, Health - damage);
            HealthChanged?.Invoke(Health, maxHealth);
            Struck?.Invoke(this, damage, false);
            AudioManager.Play(isHero ? Sfx.Hurt : Sfx.Hit);
            if (IsDead && !isHero) AudioManager.Play(Sfx.EnemyDefeat);
            IsReacting = true;
            if (IsDead)
                anim.Play("death", restart: true, onComplete: () => IsReacting = false);
            else
                anim.Play("hurt", restart: true, onComplete: () =>
                {
                    anim.Play(anim.startClip);
                    IsReacting = false;
                });
        }

        public void Celebrate()
        {
            if (anim.HasClip("victory")) anim.Play("victory");
        }

        /// <summary>Moves to destination facing the way it goes, playing "run" if the fighter has it.</summary>
        IEnumerator MoveTo(Vector3 destination, float seconds)
        {
            Vector3 start = transform.position;
            anim.Face(destination.x > start.x);
            anim.Play(anim.HasClip("run") ? "run" : anim.startClip);
            for (float t = 0f; t < 1f; t += Time.deltaTime / seconds)
            {
                transform.position = Vector3.Lerp(start, destination, t);
                yield return null;
            }
            transform.position = destination;
        }
    }
}
