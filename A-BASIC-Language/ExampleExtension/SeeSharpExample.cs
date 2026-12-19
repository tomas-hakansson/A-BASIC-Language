using ABLExpansion;

namespace ExampleExtension;

public class SeeSharpExample : IExpansionInterface
{
    public int Execute(string input)
    {
        return input.Length;
    }
}
