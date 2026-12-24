using System;
using System.Collections.Generic;
using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 플레이어에 붙어 펫 한 마리를 데리고 다닌다. 펫은 체력과 충돌체가 없어 맞지 않는다.
    // 공격의 소유자는 플레이어이므로 능력치와 시너지가 스킬과 같은 계산을 거친다.
    [DisallowMultipleComponent, RequireComponent(typeof(SkillController), typeof(CharacterStats), typeof(PlayerAim))]
    public sealed class PetController : MonoBehaviour
    {
        // 이보다 멀어지면 바로 옆으로 옮긴다.
        const float SnapDistance = 8, BobHeight = .07f, BobSpeed = 4;

        public PetData Equipped { get; private set; }
        public Transform Body => body ? body.transform : null;
        public event Action Changed;
        SkillController skills;
        CharacterStats stats;
        PlayerAim aim;
        SpriteRenderer body, hero;
        Vector2 place, velocity;
        float wait, faceUntil;
        readonly Stack<PetBolt> idle = new();
        readonly List<Health> nearby = new(32);

        void Awake()
        {
            skills = GetComponent<SkillController>();
            stats = GetComponent<CharacterStats>();
            aim = GetComponent<PlayerAim>();
            var visual = transform.Find("Visual");
            hero = visual ? visual.GetComponent<SpriteRenderer>() : GetComponentInChildren<SpriteRenderer>();
            if (Campaign.AppliesTo(gameObject)) SetPet(Campaign.Pet);
        }

        // null이면 펫을 데려가지 않는다.
        public void SetPet(PetData data)
        {
            if (Equipped == data) return;
            Equipped = data;
            wait = data ? data.interval : 0;
            if (body) body.gameObject.SetActive(false);
            Changed?.Invoke();
        }

        void OnDisable() { if (body) body.gameObject.SetActive(false); }

        void OnDestroy()
        {
            if (body) Destroy(body.gameObject);
            foreach (var bolt in idle) if (bolt) Destroy(bolt.gameObject);
        }

        void LateUpdate()
        {
            if (!Equipped || Campaign.Loading) return;
            if (!body || !body.gameObject.activeSelf) Appear();
            if (Time.timeScale > 0) { Follow(); Attack(); }
            Draw();
        }

        // 씬을 옮기는 도중에 이전 씬에 만들어지지 않도록 첫 프레임에 만든다.
        void Appear()
        {
            if (!body)
            {
                body = new GameObject("Pet").AddComponent<SpriteRenderer>();
                body.gameObject.layer = gameObject.layer;
                body.sharedMaterial = hero.sharedMaterial;
                body.sortingLayerID = hero.sortingLayerID;
            }
            body.sprite = Equipped.icon;
            body.gameObject.SetActive(true);
            place = Seat();
            velocity = Vector2.zero;
        }

        // 벽 너머로 넘어가지 않게 플레이어 쪽으로 당긴 자리
        Vector2 Seat()
        {
            Vector2 home = transform.position, side = Equipped.followOffset;
            if (aim.Left) side.x = -side.x;
            return skills.Targeting.Reach(home, home + side, .2f);
        }

        void Follow()
        {
            var goal = Seat();
            if ((goal - place).sqrMagnitude > SnapDistance * SnapDistance) { place = goal; velocity = Vector2.zero; }
            else place = Vector2.SmoothDamp(place, goal, ref velocity, Equipped.followTime);
        }

        void Attack()
        {
            wait -= Time.deltaTime;
            if (wait > 0 || skills.InTown || !skills.isActiveAndEnabled || stats.Health.IsDead) return;
            skills.Targeting.BeginFrame();
            var target = skills.Targeting.ClosestVisible(place, Equipped.range, nearby);
            if (!target) return;
            wait = Equipped.interval;
            body.flipX = target.transform.position.x < place.x;
            faceUntil = Time.time + .4f;
            var bolt = idle.Count > 0 ? idle.Pop() : null;
            if (!bolt) bolt = PetBolt.Create(this);
            bolt.Fire(Equipped, place, target, hero.sortingOrder + 6);
        }

        internal bool Blocked(Vector2 from, Vector2 to) => skills.Targeting.Blocked(from, to);
        internal void Return(PetBolt bolt) => idle.Push(bolt);

        internal void Hit(PetData pet, Health target)
        {
            if (stats.Health.IsDead) return;
            var now = stats.Final;
            var gear = GetComponent<WeaponController>();
            float power = now.TotalAttack(gear && gear.Equipped ? gear.Equipped.attackPower : 0) * pet.attackCoefficient;
            target.TakeDamage(new DamageInfo(gameObject, target, Faction.Player, pet.tags, power, 1,
                now.criticalChance, now.criticalMultiplier, item: pet));
        }

        void Draw()
        {
            body.transform.position = place + Vector2.up * (Mathf.Sin(Time.time * BobSpeed) * BobHeight);
            if (Time.time >= faceUntil) body.flipX = aim.Left;
            // 마을은 발 위치로, 미궁은 고정된 순서로 그린다. 플레이어보다 위쪽에 있으면 뒤에 그린다.
            body.sortingOrder = skills.InTown ? TownController.Depth(body.bounds.min.y) :
                hero.sortingOrder + (place.y > transform.position.y ? -1 : 3);
        }
    }
}
