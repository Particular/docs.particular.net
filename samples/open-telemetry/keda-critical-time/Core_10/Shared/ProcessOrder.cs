namespace Shared;

public class ProcessOrder : ICommand
{
    public Guid OrderId { get; set; }
}
