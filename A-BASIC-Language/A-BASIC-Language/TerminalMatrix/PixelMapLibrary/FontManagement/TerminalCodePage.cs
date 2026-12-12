using System.Collections.Generic;

namespace A_BASIC_Language.TerminalMatrix.PixelMapLibrary.FontManagement;

using A_BASIC_Language.Language;

public class TerminalCodePage
{
    public const string Characters = "ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789 ,.;:!?\"@#$%&/\\*-+'()<>=ÅÄÖåäö{}";
    public Dictionary<byte, char> Chr { get; }
    public Dictionary<char, byte> Asc { get; }
    public Dictionary<char, int> Index { get; }

    public TerminalCodePage()
    {
        Chr = new Dictionary<byte, char>();

        foreach (var character in Characters)
            Chr.Add(Petscii.TryGetSwedishCode(character, out var code) ? code : (byte)character, character);

        Asc = new Dictionary<char, byte>();

        foreach (var c in Chr)
            Asc.Add(c.Value, c.Key);

        Index = new Dictionary<char, int>();

        foreach (var character in Characters)
        {
            var index = Characters.IndexOf(character);
            Index.Add(character, index);
        }
    }
}
