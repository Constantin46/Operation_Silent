using UnityEngine;

namespace Silencio
{
    public sealed class Radio : Device
    {
        Lookout Watcher => game.Guards[info.guard];
        public override string Prompt => Watcher.Busy ? "Radio en uso" : "E: Activar radio";
        public override void Use()
        {
            if (!Watcher.Investigate(info.route)) return;
            SoundRack.Play(Cue.Radio);
            game.Notify("Señal emitida  /  Guardia en camino");
        }

        void OnDrawGizmosSelected()
        {
            if (info == null) return;
            Gizmos.color = Color.cyan;
            Vector2 previous = Watcher.Position;
            foreach (Vector2 point in info.route)
            {
                Gizmos.DrawLine(previous, point);
                Gizmos.DrawWireSphere(point, .18f);
                previous = point;
            }
        }
    }
}
