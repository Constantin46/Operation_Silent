namespace Silencio
{
    public sealed class Pickup : Device
    {
        bool Papers => info.type == "docs";
        public override string Prompt => Papers ? "E: Recoger documentos" : "E: Recoger tarjeta";
        public override void Use()
        {
            if (!Run.Collect()) { game.Notify("Desactiva primero la cámara."); return; }
            gameObject.SetActive(false);
            SoundRack.Play(Cue.Collect);
            game.Notify(Papers ? "Documentos recuperados. Ve a extracción." : "Tarjeta obtenida. Busca la salida.");
        }
    }
}
