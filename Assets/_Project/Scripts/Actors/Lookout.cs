using UnityEngine;

namespace Silencio
{
    public sealed class Lookout : MonoBehaviour
    {
        public Patrol Data { get; private set; }
        public bool Busy => diversion.Busy;
        public bool Alert { get; private set; }
        public bool Active { get; private set; } = true;
        public Vector2 Position => transform.position;
        readonly Diversion diversion = new Diversion();
        SpriteRenderer figure;
        SightCone cone;
        Vector2[] detour;
        Vector2 resumeAt, facing;
        int waypoint;
        float phase;

        public void Setup(Patrol data, SpriteRenderer icon, Material material)
        {
            Data = data;
            figure = icon;
            waypoint = data.points.Length > 1 ? 1 : 0;
            facing = waypoint == 0 ? Direction(data.heading) : (data.points[1] - Position).normalized;
            cone = gameObject.AddComponent<SightCone>();
            cone.Setup(material, data.range, data.angle, data.camera);
            figure.transform.up = facing;
        }

        public bool Investigate(Vector2[] route)
        {
            if (Data.camera || !diversion.Begin(route.Length)) return false;
            detour = route;
            resumeAt = Position;
            return true;
        }

        public void Shutdown()
        {
            Active = Alert = false;
            cone.enabled = false;
            figure.color = new Color(.3f, .4f, .45f);
        }

        public bool Step(float dt, Vector2 target, bool hidden)
        {
            if (!Active) return false;
            switch (diversion.State)
            {
                case GuardState.Watch:
                    if (Data.points.Length == 1)
                    {
                        phase += dt * Data.speed;
                        facing = Direction(Data.heading + Mathf.Sin(phase) * Data.sweep);
                    }
                    else if (Walk(Data.points[waypoint], dt))
                        waypoint = (waypoint + 1) % Data.points.Length;
                    break;
                case GuardState.Wait:
                    diversion.Wait(dt);
                    break;
                default:
                    Vector2 next = diversion.Index < 0 ? resumeAt : detour[diversion.Index];
                    if (Walk(next, dt)) diversion.Arrive();
                    break;
            }
            figure.transform.up = facing;
            Alert = !hidden && cone.Sees(Position, facing, target);
            cone.Draw(Position, facing, Alert);
            return Alert;
        }

        bool Walk(Vector2 goal, float dt)
        {
            Vector2 difference = goal - Position;
            if (difference.sqrMagnitude > .000001f) facing = difference.normalized;
            Vector2 result = Vector2.MoveTowards(Position, goal, 1.5f * dt);
            transform.position = result;
            return result == goal;
        }

        static Vector2 Direction(float angle)
        {
            float a = angle * Mathf.Deg2Rad;
            return new Vector2(Mathf.Cos(a), Mathf.Sin(a));
        }

        void OnDrawGizmosSelected()
        {
            if (Data == null) return;
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(transform.position, Data.range);
            for (int i = 0; i < Data.points.Length; i++)
                Gizmos.DrawLine(Data.points[i], Data.points[(i + 1) % Data.points.Length]);
        }
    }
}
