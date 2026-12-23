using UnityEngine;

namespace DarkFantasy
{
    public enum FacilityKind { ClassHall, Forge, Growth, Awakening, Gate, Guild, Library, Wardrobe, Shop, Plaza }

    public sealed class TownFacility : MonoBehaviour
    {
        public FacilityKind kind;
        public string title;
        public Sprite icon;
        public bool onMap=true;
        [Min(.1f)] public float radius=1.65f;
        public Vector2 interactionOffset = new(0,-.65f);
        public Vector2 Point => (Vector2)transform.position+interactionOffset;
        void OnDrawGizmosSelected()
        {
            if(!onMap) return;
            Gizmos.color=Color.yellow;
            Gizmos.DrawWireSphere(Point,radius);
        }
    }
}
