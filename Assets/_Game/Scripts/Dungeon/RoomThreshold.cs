using UnityEngine;
namespace DarkFantasy
{
    public sealed class RoomThreshold:MonoBehaviour
    {
        internal RoomController room;
        void OnTriggerStay2D(Collider2D other)
        {
            if(room && other.attachedRigidbody==room.Owner.Body && room.bounds.bounds.Contains(room.Owner.Body.position))
                room.Owner.Cross(room);
        }
    }
}
