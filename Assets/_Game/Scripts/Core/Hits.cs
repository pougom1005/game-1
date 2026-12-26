using System.Collections.Generic;
using UnityEngine;

/// 공격 범위 판정과 캐릭터 몸체.
public static class Hits
{
    public const int ActorLayer = 8; // CombatTarget
    public const int ActorMask = 1 << ActorLayer;
    public const int GroundMask = 1; // Default

    public static List<Health> InBox(Vector2 center, Vector2 size, Team attacker) =>
        Collect(Physics2D.OverlapBoxAll(center, size, 0, ActorMask), attacker);

    public static List<Health> InCircle(Vector2 center, float radius, Team attacker) =>
        Collect(Physics2D.OverlapCircleAll(center, radius, ActorMask), attacker);

    static List<Health> Collect(Collider2D[] hits, Team attacker)
    {
        var found = new List<Health>();
        foreach (var hit in hits)
            if (hit.TryGetComponent(out Health h) && h.HitBy(attacker)) found.Add(h);
        return found;
    }

    /// 물리 몸체를 만든다. 캐릭터끼리는 서로 밀지 않는다.
    public static Rigidbody2D AddBody(GameObject go, Vector2 size)
    {
        go.layer = ActorLayer;
        var rb = go.AddComponent<Rigidbody2D>();
        rb.gravityScale = 0; // 중력은 각 캐릭터가 직접 계산한다.
        rb.freezeRotation = true;
        rb.interpolation = RigidbodyInterpolation2D.Interpolate;
        rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous;
        rb.excludeLayers = ActorMask;
        var box = go.AddComponent<BoxCollider2D>();
        box.edgeRadius = .05f; // 바닥 이음매에 걸리지 않게 모서리를 둥글린다.
        box.size = size - Vector2.one * .1f;
        box.sharedMaterial = new PhysicsMaterial2D("Slippery") { friction = 0, bounciness = 0 };
        return rb;
    }

    static readonly ContactFilter2D FloorFilter = MakeFloorFilter();

    static ContactFilter2D MakeFloorFilter()
    {
        var f = new ContactFilter2D();
        f.SetLayerMask(GroundMask);
        f.SetNormalAngle(60, 120);
        return f;
    }

    public static bool OnFloor(Rigidbody2D rb) => rb.linearVelocity.y < .1f && rb.IsTouching(FloorFilter);

    /// 얇은 발판이 아닌 단단한 지형인지
    public static bool Solid(Vector2 point)
    {
        foreach (var c in Physics2D.OverlapPointAll(point, GroundMask)) if (!c.usedByEffector) return true;
        return false;
    }

    /// 두 점 사이를 단단한 지형이 막고 있는지
    public static bool Wall(Vector2 from, Vector2 to)
    {
        foreach (var hit in Physics2D.LinecastAll(from, to, GroundMask)) if (!hit.collider.usedByEffector) return true;
        return false;
    }

    public static float FloorBelow(Vector2 from)
    {
        var hit = Physics2D.Raycast(from, Vector2.down, 30, GroundMask);
        return hit ? hit.point.y : from.y;
    }
}
