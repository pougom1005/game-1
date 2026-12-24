using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;

namespace DarkFantasy
{
    // 모든 피해 숫자를 한곳에서 움직이고 다시 쓴다. 몬스터가 사라져도 숫자는 끝까지 남는다.
    [Unity.Scripting.LifecycleManagement.AutoStaticsCleanup]
    public sealed partial class DamageNumberPool : MonoBehaviour
    {
        static DamageNumberPool instance;
        // 이어지는 숫자가 차지하는 칸(좌우, 위로 몇 줄)
        static readonly Vector2[] slots = { new(0,0), new(-1,1), new(1,1), new(0,2), new(-1,3), new(1,3) };
        readonly Stack<DamageNumber> idle = new();
        readonly List<DamageNumber> playing = new();
        DamageNumberData data;
        public int Created => idle.Count + playing.Count;
        public IReadOnlyList<DamageNumber> Playing => playing;

        // order는 같은 대상이 짧은 시간에 연달아 받은 피해의 순번이다. 순번마다 다른 칸에 놓아 겹치지 않게 한다.
        public static void Show(Vector3 head, float damage, bool critical, int order)
        {
            var data = DamageNumberData.Load();
            if (!data || !data.prefab) return;
            if (!instance) instance = new GameObject("Damage numbers").AddComponent<DamageNumberPool>();
            instance.data = data;
            var slot = slots[order % slots.Length] * data.scatter;
            var offset = new Vector3(slot.x + Random.Range(-.06f, .06f), data.height + slot.y);
            instance.Take().Play(data, head + offset, damage, critical);
        }

        DamageNumber Take()
        {
            DamageNumber number;
            if (playing.Count >= data.limit)
            {
                number = playing[0];
                playing.RemoveAt(0);
            }
            else number = idle.Count > 0 ? idle.Pop() : Instantiate(data.prefab, transform);
            playing.Add(number);
            return number;
        }

        void Update()
        {
            int kept = 0;
            for (int i = 0; i < playing.Count; i++)
            {
                var number = playing[i];
                if (number.Tick(Time.deltaTime)) playing[kept++] = number;
                else
                {
                    number.gameObject.SetActive(false);
                    idle.Push(number);
                }
            }
            playing.RemoveRange(kept, playing.Count - kept);
        }
    }
}
