using UnityEngine;

namespace DarkFantasy
{
    public sealed class RoomDoor : MonoBehaviour
    {
        public Vector2Int direction;
        public Transform arrival;
        public BoxCollider2D barrier;
        public SpriteRenderer tile;
        public bool Open { get; private set; }

        internal void Set(RoomController owner,bool linked,bool locked)
        {
            // 충돌체와 그림을 같은 값으로 켜고 꺼서 보이지 않는 벽이나 통과되는 벽이 생기지 않게 한다.
            bool closed=linked && locked;
            Open=linked && !locked;
            barrier.enabled=tile.enabled=closed;
        }

        // 통로 폭에 맞춘 크기도 충돌체와 그림이 항상 함께 쓴다.
        internal void Fit(Vector2 size)
        {
            tile.drawMode=SpriteDrawMode.Tiled;
            barrier.size=tile.size=size;
        }
    }
}
