namespace Networking.WebSocket
{
    public interface IPublicActionAPI
    {
        void Fold(string username);
        void Call(string username);
        void Raise(string username, int amount);
        void JoinTable(string playerId, int buyIn);
        void LeaveTable(string playerId);
        void DisconnectPlayer(string playerId);
        void AddBot();
        void RefreshSnapshot(string playerId);
        void StartHand();
    }
}