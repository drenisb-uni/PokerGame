using System.Collections.Generic;

namespace PokerGame.Client.Utils
{
    public class GameContext
    {
        public static Dictionary<string, object> LastTableSnapshot;
        public static string JwtToken;
        public static string UserId;
        public static string CurrentTableId;
    }
}