namespace Silencio
{
    public sealed class Hideout : Device
    {
        public override string Prompt => Run.Hidden ? "E: Salir" : "E: Esconderse";
        public override void Use()
        {
            game.SetHidden(this, !Run.Hidden);
            SoundRack.Play(Cue.Hide);
        }
    }
}
