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
        Transform roomRoot;
        public int Remaining => count - Spawned + AliveCount;

        // 방에 속한 적은 방이 제거될 때 함께 정리한다.
        internal void StartEncounter(EnemyData source, int total, Health hero, Transform[] spawnPoints)
        {
            startAutomatically = false;
            roomRoot = transform;
            enemy = source;
            player = hero;
            points = spawnPoints;
            maxAlive = count = total;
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
            if (!IsSpawning || AliveCount >= maxAlive || Time.time < nextSpawn ||
                !player || player.IsDead || !player.isActiveAndEnabled) return;

            var point = points.Length == 0 ? transform : points[Spawned % points.Length];
            var unit = Instantiate(enemy.prefab, point ? point.position : transform.position, Quaternion.identity, roomRoot);
            if (roomRoot && unit.Data != enemy) unit.ApplyData(enemy);
            unit.GetComponent<EnemyAI>().SetTarget(player);
            alive.Add(unit);
            unit.Killed += OnKilled;
            Spawned++;
            nextSpawn = Time.time + interval;
            if (Spawned >= count) IsSpawning = false;
        }

        void OnKilled(EnemyController unit)
        {
            unit.Killed -= OnKilled;
            if (!alive.Remove(unit)) return;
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
