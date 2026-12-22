using System;
using UnityEngine;

namespace DarkFantasy
{
    public sealed class PlayerDodge : MonoBehaviour
    {
        [SerializeField] Data.DashSettings fallback=new();
        [SerializeField] ParticleSystem trail;
        [SerializeField] SpriteRenderer afterImage;
        [SerializeField,Min(.01f)] float afterImageLifetime=.16f;
        [SerializeField] AudioSource sound;
        [SerializeField] GameObject immunityVisual;
        readonly System.Collections.Generic.List<Collider2D> ignored=new();
        Collider2D body;
        CharacterStats stats;
        Vector2 direction;
        float left, recharge;
        int spent;
        public Data.DashSettings Override { get; set; }
        Data.DashSettings Settings => Override ?? (stats && stats.Class ? stats.Class.dash : fallback);
        public int Charges => Mathf.Max(0,Settings.charges-spent);
        public float CooldownRemaining { get; private set; }
        public float Gauge => (Charges+(spent>0 && recharge>0?1-CooldownRemaining/recharge:0))/Mathf.Max(1,Settings.charges);
        public bool IsDodging { get; private set; }
        public bool Invincible {get;private set;}
        public event Action Started, Ended, Completed;
        void Awake()
        {
            stats=GetComponent<CharacterStats>();
            body=GetComponent<Collider2D>();
        }
        public void TryStart(Vector2 heading)
        {
            if (!isActiveAndEnabled || Time.timeScale<=0 || IsDodging || Charges==0 || heading.sqrMagnitude==0 ||
                (stats && stats.Health.IsDead)) return;
            direction=heading.normalized;
            left=Settings.duration;
            IsDodging=true;
            Invincible=Settings.immunity>0;
            if (spent++==0) Recharge();
            // 개별 몬스터 쌍만 제외하며 벽과 기존 충돌 예외를 보존한다.
            if (body)
                foreach (var hit in Physics2D.OverlapCircleAll(body.bounds.center,Settings.distance+2))
                    if (hit.TryGetComponent<EnemyController>(out _) && !Physics2D.GetIgnoreCollision(body,hit))
                    {
                        Physics2D.IgnoreCollision(body,hit);
                        ignored.Add(hit);
                    }
            if (afterImage && transform.Find("Visual")?.GetComponent<SpriteRenderer>() is SpriteRenderer sprite)
            {
                var ghost=Instantiate(afterImage,sprite.transform.position,sprite.transform.rotation);
                ghost.sprite=sprite.sprite;
                ghost.flipX=sprite.flipX;
                Destroy(ghost.gameObject,afterImageLifetime);
            }
            if (sound) sound.Play();
            if (trail) { trail.transform.right=direction; trail.Play(); }
            if (immunityVisual) immunityVisual.SetActive(Invincible);
            Started?.Invoke();
        }
        void Recharge() => CooldownRemaining=recharge=Settings.cooldown*(1-(stats?stats.Final.cooldownReduction:0));
        public bool Step(float dt,out Vector2 velocity)
        {
            velocity=Vector2.zero;
            if (dt<=0 || Time.timeScale<=0) return false;
            if (spent>0 && (CooldownRemaining-=dt)<=.00001f)
            {
                CooldownRemaining=0;
                if (--spent>0) Recharge();
            }
            if (!IsDodging) return false;
            if (left<=.00001f) { Cancel(); Completed?.Invoke(); return false; }
            if (Settings.duration-left>=Settings.immunity-.00001f)
            {
                Invincible=false;
                if (immunityVisual) immunityVisual.SetActive(false);
            }
            velocity=direction*(Settings.distance/Settings.duration*Mathf.Min(dt,left)/dt);
            left-=dt;
            return true;
        }
        public void Cancel()
        {
            if (!IsDodging) return;
            Invincible=IsDodging=false;
            foreach (var hit in ignored) if (body && hit) Physics2D.IgnoreCollision(body,hit,false);
            ignored.Clear();
            if (trail) trail.Stop();
            if (immunityVisual) immunityVisual.SetActive(false);
            Ended?.Invoke();
        }
        public void ResetDodge() { spent=0; CooldownRemaining=0; Cancel(); }
        void OnDisable() => ResetDodge();
    }
}
