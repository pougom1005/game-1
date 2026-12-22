using UnityEngine;

namespace DarkFantasy
{
    public sealed class RoomDoor : MonoBehaviour
    {
        public Vector2Int direction;
        public Transform arrival;
        public BoxCollider2D barrier;
        public SpriteRenderer tile;
        RoomController room;
        public bool Open { get; private set; }

        internal void Set(RoomController owner,bool linked,bool locked)
        {
            room = owner;
            Open = linked && !locked;
            barrier.enabled = !Open;
            tile.color = !linked ? Color.white : locked ? new Color(1,.25f,.18f) : new Color(.24f,1,.85f);
        }

        void OnTriggerEnter2D(Collider2D other)
        {
            if (Open && room && other.attachedRigidbody == room.Owner.Body)
                room.Owner.TryMove(this);
        }
    }
}
