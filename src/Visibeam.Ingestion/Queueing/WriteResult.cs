namespace Visibeam.Ingestion.Queueing;

public enum WriteResult
{
    Stored,
    Spooled,
    QueueFull,
    Unavailable,
    Refused,
}
