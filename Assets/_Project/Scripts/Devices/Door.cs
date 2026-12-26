namespace Silencio
{
    public sealed class Door : Device
    {
        public override string Prompt => "E: Abrir salida";
        public override void Use()
        {
            if (Run.Exit()) return;
            game.Notify(Run.CameraOn ? "Primero desactiva la cámara." :
                game.Data.requiredItem == "docs" ? "Necesitas los documentos." : "Necesitas la tarjeta.");
            SoundRack.Play(Cue.Locked);
        }

        public override void Refresh()
        {
            icon.sprite = game.Art.Icon(Run.CanLeave ? "open" : "exit");
        }
    }
}
