using AudioSystem;

namespace Battle.MiniGames
{
    internal static class MiniGameAudio
    {
        public static void PlayActivator(bool lethalStrike = false) =>
            Play(lethalStrike ? "minigame.lethal.activator" : "minigame.activator");

        public static void PlayOpen() => Play("minigame.open");
        public static void PlayTap() => Play("minigame.input.tap");
        public static void PlayAccept() => Play("minigame.input.accept");
        public static void PlayDeflect() => Play("minigame.lethal.deflect");
        public static void PlayEarlyDeflect() => Play("minigame.lethal.earlyDeflect");
        public static void PlayRune() => Play("minigame.echo.rune");

        public static void PlayResult(BattleMiniGameOutcome outcome, bool lethalStrike)
        {
            switch (outcome)
            {
                case BattleMiniGameOutcome.Success when !lethalStrike:
                    Play("minigame.result.success");
                    break;
                case BattleMiniGameOutcome.Fail:
                    Play(lethalStrike ? "minigame.lethal.result.fail" : "minigame.result.fail");
                    break;
            }
        }

        private static void Play(string cue) => GameAudio.Instance?.PlaySfx(cue);
    }
}
