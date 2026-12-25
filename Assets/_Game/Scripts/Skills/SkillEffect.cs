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
        // 자동 조준이 지금 겨누는 적. 없으면 피해를 주지 않는다.
        public Health Prey { get; private set; }
        // 관통은 이미 맞힌 적을 다시 때리지 않는다.
        Vector2 heading;
        HashSet<Health> passed;
        int landed;
        // 시전자 지속 효과: 걸어 둔 능력치와 적마다 다음에 맞을 수 있는 시각
        StatModifier haste;
        bool applied;
        Dictionary<Health, float> struck;
        public float Left => skill == null ? 0 : Mathf.Max(0, skill.Data.duration - age);
        public float Age => age;
        // 낙하형 범위가 이미 떨어졌는지와 그 뒤로 지난 시간
        public bool Landed { get; private set; }
        public float SinceImpact => Mathf.Max(0, age - landedAt);
        float landedAt;
        // 퍼지는 파동의 현재 반경(크기 보너스 적용 전)과 이미 맞은 적
        public float Front { get; private set; }
        readonly HashSet<Health> swept = new();
        // 마지막 타격이 맞힌 자리. 물보라처럼 맞은 곳에 그리는 연출이 쓴다.
        public readonly List<Vector2> HitPoints = new();
        // 함께 쏜 묶음의 폭발을 이미 맞은 적
        HashSet<Health> blasted;
        Vector3 baseScale;
        public float Size { get; private set; }
        public SkillInstance Source => skill;
        public Vector2 Direction => heading;

        internal static void Launch(SkillInstance source, SkillCast cast, HashSet<Health> hits = null, float multiplier = 1,
            HashSet<Health> blasted = null)
        {
            var d = source.Data;
            var effect = source.TakeIdle();
            if (!effect)
            {
                var made = d.skillPrefab ? Instantiate(d.skillPrefab) : new GameObject(d.id);
                if (!made.TryGetComponent(out effect)) effect = made.AddComponent<SkillEffect>();
                effect.baseScale = made.transform.localScale;
            }
            var obj = effect.gameObject;
            effect.age = effect.travelled = 0;
            effect.landed = 0;
            effect.landedAt = d.impactDelay;
            effect.Front = 0;
            effect.swept.Clear();
            effect.HitPoints.Clear();
            effect.blasted = blasted;
            effect.finished = effect.Landed = false;
            effect.passed = null;
            effect.skill = source;
            effect.cast = cast;
            effect.heading = cast.Direction;
            effect.Prey = cast.Target;
            // passed는 이 투사체가 직접 부딪힌 적이다. 묶음의 적중 기록(hits)은 피해가 겹치는 것만 막고 충돌은 막지 않는다.
            if (d.pierceCount != 0) effect.passed = new();
            effect.volleyHits = hits;
            effect.multiplier = multiplier;
            effect.Size = source.Size;
            obj.transform.localScale = effect.baseScale * effect.Size;
            obj.SetActive(true);
            // 마을의 건물과 소품은 발 위치로 앞뒤를 정하므로 이펙트도 시전자 바로 앞에 맞춘다.
            if (source.Owner.InTown)
                foreach (var part in obj.GetComponentsInChildren<Renderer>(true))
                    part.sortingOrder = TownController.Depth(cast.Origin.y) + 40;
            if (d.execution == SkillExecution.OwnerState)
            {
                // 지속 중에 다시 쓰면 겹치지 않고 새로 시작한다. 적마다 맞는 간격은 이어 받는다.
                foreach (var running in source.running) effect.struck ??= running.struck;
                source.StopEffects();
                source.running.Add(effect);
                // 범위가 없는 효과는 스킬 크기 보너스로 그림만 커지지 않게 한다.
                if (!d.Spins) obj.transform.localScale = Vector3.one * CombatRulesData.Reach;
                obj.transform.position = source.Owner.transform.position;
                effect.Apply();
                SkillGlow.Begin(effect);
                return;
            }
            source.running.Add(effect);
            effect.nextTick = d.tickInterval;
            if (d.execution == SkillExecution.Projectile)
            {
                obj.transform.position = cast.Origin + (cast.Direction * d.launchOffset.x +
                    Vector2.Perpendicular(cast.Direction) * d.launchOffset.y) * CombatRulesData.Reach;
                obj.transform.right = cast.Direction;
                SkillGlow.Begin(effect);
                return;
            }
            obj.transform.position = cast.Center;
            effect.Outline();
            SkillGlow.Begin(effect);
            if (d.execution != SkillExecution.PersistentArea && d.impactDelay <= 0 && d.waveSpeed <= 0) effect.Impact();
        }

        // 공격 범위의 가장자리를 그린다.
        void Outline()
        {
            if (!TryGetComponent(out LineRenderer ring)) return;
            var d = skill.Data;
            // 줄기는 부채꼴 외곽선 대신 연출이 직접 그린다.
            if (d.beamWidth > 0) return;
            ring.useWorldSpace = false;
            ring.positionCount = 49;
            for (int i = 0; i <= 48; i++)
                ring.SetPosition(i, Quaternion.Euler(0,0,d.angle * (i / 48f - .5f)) * (Vector3)heading * d.radius);
        }

        void Impact()
        {
            Landed = true;
            Pulse();
        }

        // 이번 프레임에 파동의 가장자리가 지나간 적을 한 번씩 때린다.
        void Sweep()
        {
            // 파동을 향해 걸어온 적이 프레임 사이에 지나치지 않도록 몸 하나만큼 안쪽까지 살핀다.
            float Body = .5f * CombatRulesData.Reach;
            var d = skill.Data;
            float inner = Front * Size - Body;
            Landed = true;
            Front = Mathf.Min(d.radius, d.waveSpeed * SinceImpact);
            skill.Owner.Targeting.Area(cast.Center, heading, d, Front * Size, targets);
            for (int i = 0; i < targets.Count && !finished && swept.Count < d.maxTargets; i++)
            {
                var unit = targets[i];
                if (Vector2.Distance(unit.transform.position, cast.Center) + unit.Girth < inner || !swept.Add(unit)) continue;
                SkillExecutor.Hit(skill, unit);
            }
        }

        // 투사체가 적에게 부딪힌 자리에서 터진다. 직접 맞은 적도 폭발 피해를 따로 받는다.
        void Blast(Vector2 point)
        {
            var d = skill.Data;
            Landed = true;
            landedAt = age;
            transform.SetPositionAndRotation(point, Quaternion.identity);
            skill.Owner.Targeting.Area(point, heading, d, d.blastRadius * Size, targets);
            for (int i = 0; i < targets.Count && !finished; i++)
                if (blasted == null || blasted.Add(targets[i])) SkillExecutor.Hit(skill, targets[i], multiplier, d.blastDamage);
        }

        void Apply()
        {
            var d = skill.Data;
            var stats = skill.Owner.Stats;
            applied = true;
            if (d.attackSpeedBonus > 0) stats.SetModifier(haste = new StatModifier(StatKind.AttackSpeed, d.attackSpeedBonus), true);
            if (d.damageTakenScale != 1) stats.Health.FinalDamageScale = d.damageTakenScale;
            struck ??= new();
        }

        // 어떤 이유로 끝나도 걸어 둔 효과를 한 번만 되돌린다.
        void Release()
        {
            if (!applied) return;
            applied = false;
            if (skill == null || !skill.Owner) return;
            var stats = skill.Owner.Stats;
            if (haste != null) stats.SetModifier(haste, false);
            if (skill.Data.damageTakenScale != 1) stats.Health.FinalDamageScale = 1;
        }

        void Spin()
        {
            var d = skill.Data;
            Vector2 center = skill.Owner.transform.position;
            skill.Owner.Targeting.Area(center, cast.Direction, d, d.radius * Size, targets);
            int limit = Mathf.Min(d.maxTargets, targets.Count);
            for (int i = 0; i < limit && !finished; i++)
            {
                if (struck.TryGetValue(targets[i], out float next) && Time.time < next - .001f) continue;
                struck[targets[i]] = Time.time + d.tickInterval;
                SkillExecutor.Hit(skill, targets[i]);
            }
        }

        // 물리 이동이 끝난 위치를 따라간다.
        void LateUpdate()
        {
            if (finished || skill == null || !skill.Owner) return;
            var d = skill.Data;
            bool follows = d.execution == SkillExecution.PersistentArea && d.followOwner;
            if (applied || follows) transform.position = skill.Owner.transform.position;
            if (follows && d.autoAim) TakeAim();
        }

        // 겨누던 적이 쓰러지거나 사거리를 벗어나면 가장 가까운 적으로 바꾸고, 방향을 맞춘다. 지속시간과 타격 주기는 건드리지 않는다.
        void TakeAim()
        {
            Vector2 center = skill.Owner.transform.position;
            float range = skill.Data.radius * Size;
            if (!SkillTargetingSystem.InReach(Prey, center, range)) Prey = skill.Owner.Targeting.Closest(center, range, targets);
            if (!Prey) return;
            var offset = (Vector2)Prey.transform.position - center;
            if (offset.sqrMagnitude < .0001f || heading == offset.normalized) return;
            heading = offset.normalized;
            Outline();
        }

        void Pulse()
        {
            var d = skill.Data;
            HitPoints.Clear();
            if (d.execution == SkillExecution.PersistentArea && d.followOwner && d.autoAim)
            {
                TakeAim();
                if (!Prey) return;
            }
            var center = d.execution == SkillExecution.PersistentArea && d.followOwner ? (Vector2)skill.Owner.transform.position : cast.Center;
            skill.Owner.Targeting.Area(center, heading, d, d.radius * Size, targets);
            int limit = Mathf.Min(d.maxTargets, targets.Count);
            for (int i = 0; i < limit && !finished; i++)
            {
                HitPoints.Add(targets[i].transform.position);
                SkillExecutor.Hit(skill, targets[i]);
            }
        }

        void Update()
        {
            if (finished || skill == null || Time.timeScale <= 0) return;
            if (!skill.Active || !skill.Owner || skill.Owner.Stats.Health.IsDead) { Finish(); return; }
            var d = skill.Data;
            float dt = Time.deltaTime;
            age += dt;
            if (d.execution == SkillExecution.OwnerState)
            {
                if (age >= d.duration) Finish();
                else if (d.Spins && !skill.Owner.Stats.Health.Effects.Frozen) Spin();
                return;
            }
            if (d.execution == SkillExecution.Projectile)
            {
                if (Landed)
                {
                    if (SinceImpact >= Mathf.Max(.18f, d.blastTime)) Finish();
                    return;
                }
                float available = d.duration > 0 ? Mathf.Clamp(d.duration - (age - dt), 0, dt) : dt;
                float travel = d.TravelRange * CombatRulesData.Reach, step = Mathf.Min(skill.ProjectileSpeed * available, travel - travelled);
                if (passed != null)
                {
                    if (Strike(step)) { Finish(); return; }
                    if (finished) return;
                }
                else if (skill.Owner.Targeting.Trace(transform.position, heading, step, d.projectileRadius * Size,
                    skill.Owner.transform, out var victim, out var point))
                {
                    if (victim && (volleyHits == null || volleyHits.Add(victim))) SkillExecutor.Hit(skill, victim, multiplier);
                    if (finished) return;
                    if (victim && d.blastRadius > 0) Blast(point);
                    else
                    {
                        SkillGlow.Impact(this,point);
                        Finish();
                    }
                    return;
                }
                transform.position += (Vector3)heading * step;
                travelled += step;
                if (travelled >= travel || (d.duration > 0 && age >= d.duration)) Finish();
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
            else if (d.waveSpeed > 0)
            {
                if (age >= d.impactDelay) Sweep();
                if (!finished && Front >= d.radius) Finish();
            }
            else
            {
                if (!Landed && age >= d.impactDelay) Impact();
                if (!finished && age >= d.impactDelay + Mathf.Max(.18f, d.duration)) Finish();
            }
        }

        // 이번 이동 구간에서 만난 적을 가까운 순서로 때린다. 벽이나 마지막 적에서 멈추면 참이다.
        bool Strike(float step)
        {
            var d = skill.Data;
            while (skill.Owner.Targeting.Trace(transform.position, heading, step, d.projectileRadius * Size,
                skill.Owner.transform, out var victim, out var point, passed))
            {
                SkillGlow.Impact(this,point);
                if (!victim) return true;
                passed.Add(victim);
                if (volleyHits == null || volleyHits.Add(victim))
                    SkillExecutor.Hit(skill, victim, multiplier * d.PierceMultiplier(landed));
                if (finished) return false;
                if (d.pierceCount >= 0 && landed >= d.pierceCount) return true;
                landed++;
            }
            return false;
        }

        public void Finish()
        {
            if (finished) return;
            finished = true;
            skill?.running.Remove(this);
            Release();
            gameObject.SetActive(false);
            // 시전자에게 걸리는 효과는 능력치를 되돌리는 순서가 중요하므로 다시 쓰지 않는다.
            if (skill != null && skill.Active && skill.Data.execution != SkillExecution.OwnerState) skill.Return(this);
            else Destroy(gameObject);
        }

        void OnDestroy()
        {
            skill?.running.Remove(this);
            Release();
        }
    }
}
