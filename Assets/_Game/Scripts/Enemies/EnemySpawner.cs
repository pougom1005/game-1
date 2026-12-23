using System;
using System.Collections.Generic;
using DarkFantasy.Data;
using UnityEngine;
using UnityEngine.Events;

namespace DarkFantasy
{
    public sealed class EnemySpawner : MonoBehaviour
    {
        [SerializeField] EnemyData enemy;
        [SerializeField] Transform[] points = Array.Empty<Transform>();
        [SerializeField] Health player;
        [SerializeField, Min(1)] int count = 1;
        [SerializeField, Min(1)] int maxAlive = 1;
        [SerializeField, Min(0)] float interval;
        [SerializeField] bool startAutomatically = true;
        [SerializeField] UnityEvent allDefeated = new UnityEvent();

        readonly HashSet<EnemyController> alive = new HashSet<EnemyController>();
        float nextSpawn;
        public int Spawned { get; private set; }
        public int AliveCount => alive.Count;
        public bool IsSpawning { get; private set; }
        public event Action Cleared;
        internal event Action<EnemyData> Defeated;
        Transform roomRoot;
        public int Remaining => count - Spawned + AliveCount;

        // 방에 속한 적은 방이 제거될 때 함께 정리한다.
        EnemyData[] roster;
        internal void StartEncounter(EnemyData[] sources, Health hero, Transform[] spawnPoints)
        {
            startAutomatically = false;
            roomRoot = transform;
            roster=sources;
            enemy=sources[0];
            player = hero;
            points = spawnPoints;
            maxAlive = count = sources.Length;
            StartSpawning();
        }

        void Start()
        {
            if (!player) player = FindAnyObjectByType<CharacterStats>()?.Health;
            if (startAutomatically) StartSpawning();
        }

        [ContextMenu("Start Spawning")]
        public void StartSpawning()
        {
            if (!Application.isPlaying || IsSpawning || !enemy || !enemy.prefab) return;
            if (Spawned >= count)
            {
                if (AliveCount != 0) return;
                Spawned = 0;
            }
            IsSpawning = true;
            nextSpawn = Time.time;
        }

        [ContextMenu("Stop Spawning")]
        public void StopSpawning() => IsSpawning = false;

        void Update()
        {
            if (Time.timeScale<=0 || !IsSpawning || AliveCount >= maxAlive || Time.time < nextSpawn ||
                !player || player.IsDead || !player.isActiveAndEnabled) return;

            var point = points.Length == 0 ? transform : points[Spawned % points.Length];
            if (roster!=null) enemy=roster[Spawned];
            var unit = Instantiate(enemy.prefab, point ? point.position : transform.position, Quaternion.identity, roomRoot);
            if (roomRoot && unit.Data != enemy) unit.ApplyData(enemy);
            unit.GetComponent<EnemyAI>().SetTarget(player);
            unit.GetComponent<EnemyMovement>().Face(player.transform.position-unit.transform.position);
            // 소환 중인 몬스터도 바로 생존 목록에 넣어 남은 수에 포함하고 방이 먼저 끝나지 않게 한다.
            alive.Add(unit);
            unit.Killed += OnKilled;
            SummonPool.Summon(unit,this);
            Spawned++;
            nextSpawn = Time.time + interval;
            if (Spawned >= count) IsSpawning = false;
        }

        void OnKilled(EnemyController unit)
        {
            unit.Killed -= OnKilled;
            if (!alive.Remove(unit)) return;
            // 사망 이벤트로 생존 목록에서 제거된 적만 한 번 정산한다.
            Defeated?.Invoke(unit.Data);
            // 다음 생성 대기 중 잠시 생존 수가 0이 되는 경우는 제외한다.
            if (Spawned < count || AliveCount > 0) return;
            Cleared?.Invoke();
            allDefeated.Invoke();
        }

        void OnDestroy()
        {
            foreach (var unit in alive)
                if (unit) unit.Killed -= OnKilled;
            alive.Clear();
        }
    }
}
