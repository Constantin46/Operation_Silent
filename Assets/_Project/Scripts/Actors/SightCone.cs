using UnityEngine;

namespace Silencio
{
    public sealed class SightCone : MonoBehaviour
    {
        const int Segments = 112;
        readonly Vector3[] vertices = new Vector3[Segments + 2];
        readonly Color32[] colors = new Color32[Segments + 2];
        readonly Vector2[] rays = new Vector2[Segments + 1];
        Mesh mesh;
        MeshRenderer display;
        float radius, limit;
        Color quiet;
        bool? lastAlert;

        public void Setup(Material material, float distance, float degrees, bool cameraHead)
        {
            radius = distance;
            limit = Mathf.Cos(degrees * .5f * Mathf.Deg2Rad);
            quiet = cameraHead ? new Color(1, .40f, .69f) : new Color(1, .62f, .21f);
            var fan = new GameObject("Campo de visión");
            fan.transform.SetParent(transform, false);
            display = fan.AddComponent<MeshRenderer>();
            display.sharedMaterial = material;
            display.sortingOrder = 3;
            mesh = new Mesh { name = "Visibilidad" };
            mesh.MarkDynamic();
            fan.AddComponent<MeshFilter>().sharedMesh = mesh;
            var indices = new int[Segments * 3];
            for (int i = 0; i <= Segments; i++)
            {
                float a = (i / (float)Segments - .5f) * degrees * Mathf.Deg2Rad;
                rays[i] = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
                if (i == Segments) break;
                indices[3*i] = 0;
                indices[3*i+1] = i+1;
                indices[3*i+2] = i+2;
            }
            mesh.vertices = vertices;
            mesh.uv = new Vector2[vertices.Length];
            mesh.triangles = indices;
            mesh.bounds = new Bounds(Vector3.zero, Vector3.one * (radius * 2 + 1));
        }

        public bool Sees(Vector2 origin, Vector2 forward, Vector2 target)
        {
            Vector2 offset = target - origin;
            float distance = offset.magnitude;
            if (distance > radius) return false;
            if (distance < .02f) return true;
            if (Vector2.Dot(forward, offset) < distance * limit) return false;
            return Physics2D.Linecast(origin, target, Layers.Walls).collider == null;
        }

        public void Draw(Vector2 origin, Vector2 forward, bool alert)
        {
            Vector2 side = new Vector2(-forward.y, forward.x);
            for (int i = 0; i <= Segments; i++)
            {
                Vector2 dir = forward * rays[i].x + side * rays[i].y;
                var hit = Physics2D.Raycast(origin, dir, radius, Layers.Walls);
                vertices[i+1] = dir * (hit.collider != null ? hit.distance : radius);
            }
            mesh.vertices = vertices;
            if (lastAlert == alert) return;
            lastAlert = alert;
            Color tint = alert ? new Color(1, .13f, .16f) : quiet;
            for (int i = 0; i < colors.Length; i++)
            {
                tint.a = i == 0 ? .62f : .26f;
                colors[i] = tint;
            }
            mesh.colors32 = colors;
        }

        void OnDisable() { if (display != null) display.enabled = false; }
        void OnDestroy() { if (mesh != null) Destroy(mesh); }
    }
}
