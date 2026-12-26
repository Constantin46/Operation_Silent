using System;

namespace Silencio
{
    // Toda la lógica de un intento es independiente de las escenas y de la interfaz.
    public sealed class Attempt
    {
        public float Exposure { get; private set; }
        public float Elapsed { get; private set; }
        public bool Suspected { get; private set; }
        public bool Hidden { get; private set; }
        public bool HasItem { get; private set; }
        public bool CameraOn { get; private set; }
        public bool Ended { get; private set; }
        public bool Won { get; private set; }
        public bool Timeout { get; private set; }
        public bool CanLeave => HasItem && !CameraOn;
        public int Limit { get; }
        public event Action Changed;
        public event Action Finished;

        public Attempt(bool cameraOn, int limit)
        {
            CameraOn = cameraOn;
            Limit = limit;
        }

        public void Tick(float dt, bool visible)
        {
            if (Ended || dt <= 0) return;
            Elapsed += dt;
            Exposure = visible && !Hidden ? Math.Min(1, Exposure + dt) : 0;
            Suspected |= Exposure > 0;
            Timeout = Limit > 0 && Elapsed >= Limit;
            if (Exposure >= 1 || Timeout) End(false);
        }

        public void Hide(bool hidden)
        {
            Hidden = hidden;
            Exposure = 0;
            Changed?.Invoke();
        }

        public void DisableCamera()
        {
            CameraOn = false;
            Changed?.Invoke();
        }

        public bool Collect()
        {
            if (HasItem || CameraOn || Ended) return false;
            HasItem = true;
            Changed?.Invoke();
            return true;
        }

        public bool Exit()
        {
            if (Ended || !CanLeave) return false;
            End(true);
            return true;
        }

        void End(bool won)
        {
            Ended = true;
            Won = won;
            Finished?.Invoke();
        }
    }

    public enum GuardState { Watch, Investigate, Wait, Return }

    // Al investigar, se guarda la posición exacta en la que se interrumpió la patrulla.
    public sealed class Diversion
    {
        public GuardState State { get; private set; }
        public bool Busy => State != GuardState.Watch;
        public int Index { get; private set; }
        int count;
        float remaining;

        public bool Begin(int steps)
        {
            if (Busy || steps <= 0) return false;
            count = steps;
            Index = 0;
            State = GuardState.Investigate;
            return true;
        }

        public void Arrive()
        {
            if (State == GuardState.Investigate && ++Index == count)
            {
                State = GuardState.Wait;
                remaining = 2;
            }
            else if (State == GuardState.Return && --Index < -1)
                State = GuardState.Watch;
        }

        public void Wait(float dt)
        {
            if (State != GuardState.Wait) return;
            remaining -= dt;
            if (remaining > 0) return;
            Index = count - 2;
            State = GuardState.Return;
        }
    }
}
