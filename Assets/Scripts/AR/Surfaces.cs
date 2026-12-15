using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

namespace ArCircuitLab.AR
{
    /// <summary>Поверхность, на которую ставятся элементы: реальная плоскость (AR) или виртуальный стол.</summary>
    public interface IPlacementSurface
    {
        bool TryGetPoint(Vector2 screenPoint, out Vector3 point);
    }

    public sealed class ArPlacementSurface : IPlacementSurface
    {
        private readonly ARRaycastManager manager;
        private readonly ARPlaneManager planes;
        private static readonly List<ARRaycastHit> hits = new List<ARRaycastHit>();

        public ArPlacementSurface(ARRaycastManager manager)
        {
            this.manager = manager;
            this.planes = manager.GetComponent<ARPlaneManager>();
        }

        public bool TryGetPoint(Vector2 screenPoint, out Vector3 point)
        {
            point = Vector3.zero;
            Camera cam = Billboard.Cam;
            if (cam == null) return false;
            Ray ray = cam.ScreenPointToRay(screenPoint);

            // 1) касание попало прямо в найденную плоскость
            if (manager.Raycast(screenPoint, hits, TrackableType.PlaneWithinPolygon))
            { point = hits[0].pose.position; return true; }

            // 2) продолжаем найденные горизонтальные плоскости: берём их высоту и пересекаем с лучом
            if (planes != null && Mathf.Abs(ray.direction.y) > 0.05f)
            {
                float best = float.MaxValue;
                foreach (ARPlane pl in planes.trackables)
                {
                    if (pl.alignment != PlaneAlignment.HorizontalUp) continue;
                    float y = pl.transform.position.y;
                    if (y > cam.transform.position.y - 0.2f) continue;      // выше камеры – не стол
                    float t = (y - ray.origin.y) / ray.direction.y;
                    if (t <= 0f || t > 3f) continue;                         // позади или дальше 3 м
                    if (t < best) { best = t; point = ray.origin + ray.direction * t; }
                }
                if (best < float.MaxValue) return true;
            }
            return false;
        }
    }

    /// <summary>Метка коллайдера виртуального стола.</summary>
    public class VirtualTable : MonoBehaviour { }

    public sealed class VirtualPlacementSurface : IPlacementSurface
    {
        private readonly Camera cam;
        public VirtualPlacementSurface(Camera cam) { this.cam = cam; }
        public bool TryGetPoint(Vector2 screenPoint, out Vector3 point)
        {
            Ray ray = cam.ScreenPointToRay(screenPoint);
            foreach (RaycastHit h in Physics.RaycastAll(ray, 20f))
                if (h.collider.GetComponent<VirtualTable>() != null) { point = h.point; return true; }
            point = Vector3.zero; return false;
        }
    }
}
