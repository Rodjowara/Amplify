namespace Maestro.Core.Models;

public class Amp
{
    public Guid Id { get; } = Guid.NewGuid();
    public string Name { get; set; }
    public string Ip { get; set; }

    internal Amp(string name, string ip)
    {
        Name = name;
        Ip = ip;
    }
}
