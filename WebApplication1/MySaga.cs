using Wolverine;
using Wolverine.Persistence.Sagas;

namespace WebApplication1;

public class MySaga : Saga
{
    public string? Id { get; set; }
    
    public string? Status { get; set; }

    public object? StartOrHandle(StartSaga requested)
    {
        Id = requested.Id;
        Status = "started";
        return new StopSaga();
    }
    
    public object? Handle(StopSaga stop)
    {
        Status = "stopped";
        return null;
    }
}

public record StartSaga
{
    [SagaIdentity] 
    public string Id { get; set; } = "MySaga";
}

public record StopSaga
{
    [SagaIdentity] 
    public string Id { get; set; } = "MySaga";
}