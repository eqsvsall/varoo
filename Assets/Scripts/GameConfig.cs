using UnityEngine;

namespace Frenix
{
    /// <summary>Satu tempat untuk nama game, developer, dan repo update.</summary>
    public static class GameConfig
    {
        public const string GameName = "Frenix Boat";
        // Ganti kalau nama developer yang ingin ditampilkan berbeda.
        public const string Developer = "eqsvsall";
        public const string Repo = "eqsvsall/varoo";

        public static string Version => Application.version;
    }
}
