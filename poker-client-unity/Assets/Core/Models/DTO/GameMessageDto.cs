namespace Core.Models
{
    public class GameMessageDto
    {
        public string Type { get; private set; }
        public object Payload { get; private set; }
    }
}