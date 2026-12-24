using UnityEngine;
using DarkFantasy.Data;

namespace DarkFantasy
{
    // 펫의 탄환. 겨눈 적에게만 맞고, 벽에 닿거나 대상이 사라지면 피해 없이 없어진다.
    public sealed class PetBolt : MonoBehaviour
    {
        const float Lifetime = 3;
        PetController owner;
        PetData data;
        Health target;
        SpriteRenderer view;
        float left;

        internal static PetBolt Create(PetController owner)
        {
            var bolt = new GameObject("Pet Bolt").AddComponent<PetBolt>();
            bolt.owner = owner;
            bolt.view = bolt.gameObject.AddComponent<SpriteRenderer>();
            return bolt;
        }

        internal void Fire(PetData pet, Vector2 from, Health victim, int order)
        {
            data = pet;
            target = victim;
            left = Lifetime;
            transform.position = from;
            view.sprite = pet.boltSprite;
            view.color = pet.boltColor;
            view.sortingOrder = order;
            gameObject.SetActive(true);
        }

        void Update()
        {
            left -= Time.deltaTime;
            if (!owner || left <= 0 || !SkillTargetingSystem.Attackable(target)) { End(); return; }
            Vector2 from = transform.position, to = target.transform.position;
            float step = data.boltSpeed * Time.deltaTime, distance = Vector2.Distance(from, to);
            var next = Vector2.MoveTowards(from, to, step);
            if (owner.Blocked(from, next)) { End(); return; }
            transform.position = next;
            if (distance - target.Girth > step + .15f) return;
            var victim = target;
            End();
            owner.Hit(data, victim);
        }

        void End()
        {
            target = null;
            gameObject.SetActive(false);
            if (owner) owner.Return(this);
            else Destroy(gameObject);
        }
    }
}
