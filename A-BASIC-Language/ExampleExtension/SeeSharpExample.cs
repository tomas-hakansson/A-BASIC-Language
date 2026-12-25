using ABLExpansion;

namespace ExampleExtension;

public class SeeSharpExample : IExpansionInterface
{
    public int Execute(string input)
    {
        return input.Length;
    }

    public IExpansionInterface GetObject(string input)
    {
        return this; // If not used, return this.
    }
}
