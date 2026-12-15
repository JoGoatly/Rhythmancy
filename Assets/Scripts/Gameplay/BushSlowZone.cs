using System.Collections.Generic;
using UnityEngine;

namespace RhythmWitchClone.Gameplay
{
    [RequireComponent(typeof(BoxCollider))]
    public sealed class BushSlowZone : MonoBehaviour
    {
        [Range(.1f, 1f)] public float speedMultiplier = .8f;
        static readonly HashSet<BushSlowZone> Active = new HashSet<BushSlowZone>();
        BoxCollider area;
        void OnEnable() { area = GetComponent<BoxCollider>(); Active.Add(this); }
        void OnDisable() { Active.Remove(this); }

        // Position queries also work with CharacterControllers, without a Rigidbody,
        // and recover immediately after teleporting or disabling a bush.
        public static float GetMultiplierAt(Vector3 position)
        {
            float result = 1;
            foreach (var zone in Active)
            {
                if (zone == null || zone.area == null || !zone.area.enabled) continue;
                var point = position;
                point.y = zone.area.bounds.center.y;
                if ((zone.area.ClosestPoint(point) - point).sqrMagnitude < .000001f)
                    result = Mathf.Min(result, zone.speedMultiplier);
            }
            return result;
        }
    }
}
