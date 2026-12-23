using System.Collections.Generic;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 투사체와 지속 범위의 수명을 장착 인스턴스에 연결한다.
    public sealed class SkillEffect : MonoBehaviour
    {
        readonly List<Health> targets = new(16);
        SkillInstance skill;
        SkillCast cast;
        float age, travelled, nextTick;
        bool finished;
        HashSet<Health> volleyHits;
        float multiplier;
        public float Size { get; private set; }
        public SkillInstance Source => skill;
        public Vector2 Direction => cast.Direction;

        internal static void Launch(SkillInstance source, SkillCast cast, HashSet<Health> hits = null, float multiplier = 1)
        {
            var d = source.Data;
            var obj = d.skillPrefab ? Instantiate(d.skillPrefab) : new GameObject(d.id);
            if (!obj.TryGetComponent(out SkillEffect effect)) effect = obj.AddComponent<SkillEffect>();
            effect.skill = source;
            effect.cast = cast;
            effect.volleyHits = hits;
            effect.multiplier = multiplier;
            effect.Size = source.Size;
            obj.transform.localScale *= effect.Size;
            // 마을의 건물과 소품은 발 위치로 앞뒤를 정하므로 이펙트도 시전자 바로 앞에 맞춘다.
            if (source.Owner.InTown)
                foreach (var part in obj.GetComponentsInChildren<Renderer>(true))
                    part.sortingOrder = TownController.Depth(cast.Origin.y) + 40;
            source.running.Add(effect);
            effect.nextTick = d.tickInterval;
            if (d.execution == SkillExecution.Projectile)
            {
                obj.transform.position = cast.Origin + cast.Direction * d.launchOffset.x +
                    Vector2.Perpendicular(cast.Direction) * d.launchOffset.y;
                obj.transform.right = cast.Direction;
                return;
            }
            obj.transform.position = cast.Center;
            if (obj.TryGetComponent(out LineRenderer ring))
            {
                ring.useWorldSpace = false;
                ring.positionCount = 49;
                for (int i = 0; i <= 48; i++)
                    ring.SetPosition(i, Quaternion.Euler(0,0,d.angle * (i / 48f - .5f)) * (Vector3)cast.Direction * d.radius);
            }
            if (d.execution != SkillExecution.PersistentArea) effect.Pulse();
        }

        void Pulse()
        {
            var d = skill.Data;
            skill.Owner.Targeting.Area(cast.Center, cast.Direction, d, d.radius * Size, targets);
            int limit = Mathf.Min(d.maxTargets, targets.Count);
            for (int i = 0; i < limit && !finished; i++) SkillExecutor.Hit(skill, targets[i]);
        }

        void Update()
        {
            if (finished || skill == null || Time.timeScale <= 0) return;
            if (!skill.Active || !skill.Owner || skill.Owner.Stats.Health.IsDead) { Finish(); return; }
            var d = skill.Data;
            float dt = Time.deltaTime;
            age += dt;
            if (d.execution == SkillExecution.Projectile)
            {
                float available = d.duration > 0 ? Mathf.Clamp(d.duration - (age - dt), 0, dt) : dt;
                float step = Mathf.Min(skill.ProjectileSpeed * available, d.searchRange - travelled);
                if (skill.Owner.Targeting.Trace(transform.position, cast.Direction, step, d.projectileRadius * Size,
                    skill.Owner.transform, out var victim))
                {
                    if (victim && (volleyHits == null || volleyHits.Add(victim))) SkillExecutor.Hit(skill, victim, multiplier);
                    Finish();
                    return;
                }
                transform.position += (Vector3)cast.Direction * step;
                travelled += step;
                if (travelled >= d.searchRange || (d.duration > 0 && age >= d.duration)) Finish();
                return;
            }

            if (d.execution == SkillExecution.PersistentArea)
            {
                // 첫 주기가 지난 뒤에 시작하고 종료 시각과 겹치는 마지막 틱도 포함한다.
                while (!finished && nextTick <= age && nextTick <= d.duration + .00001f)
                {
                    nextTick += Mathf.Max(.001f, d.tickInterval);
                    Pulse();
                }
                if (age >= d.duration) Finish();
            }
            else if (age >= Mathf.Max(.18f, d.duration)) Finish();
        }

        public void Finish()
        {
            if (finished) return;
            finished = true;
            skill?.running.Remove(this);
            gameObject.SetActive(false);
            Destroy(gameObject);
        }

        void OnDestroy() => skill?.running.Remove(this);
    }
}
