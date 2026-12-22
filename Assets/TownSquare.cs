using UnityEngine;

// Door positions in the same 960 x 540 coordinates as the dungeon.
public sealed class TownSquare : MonoBehaviour
{
    public Vector2 tavern, gate, guild, spawn;
    public Vector2 Door(int i) => i == 0 ? tavern : i == 1 ? gate : guild;
}
