namespace Silencio
{
    public sealed class SwitchPanel : Device
    {
        public override string Prompt => Run.CameraOn ? "E: Desactivar cámara" : "Cámara desconectada";
        public override void Use()
        {
            if (!Run.CameraOn) return;
            Run.DisableCamera();
            SoundRack.Play(Cue.Switch);
            game.Notify("Cámara desactivada  /  Acceso abierto");
        }
        public override void Refresh()
        {
            if (!Run.CameraOn) icon.sprite = game.Art.Icon("off");
        }
    }
}
