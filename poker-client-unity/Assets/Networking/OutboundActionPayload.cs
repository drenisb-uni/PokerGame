using System;

namespace Networking
{
    [Serializable]
    public class OutboundActionPayload
    {
        public string action;
        public int amount;
        public string tableId;
    }
}