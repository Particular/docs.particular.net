namespace Core.Container;

using System.Threading;
using System.Threading.Tasks;

public class MyService
{
    public Task Process(MyMessage message, CancellationToken cancellationToken = default) => Task.CompletedTask;
}

public class MyMessage;

public class MyTransientService;

public class MyScopedService;

public class MySingletonService;
