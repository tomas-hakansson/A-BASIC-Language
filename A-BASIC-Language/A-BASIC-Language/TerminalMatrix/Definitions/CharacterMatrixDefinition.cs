using System;

namespace A_BASIC_Language.TerminalMatrix.Definitions;

public static class CharacterMatrixDefinition
{
    public static int Width;
    public static int Height;
    public const char CharacterEmpty = ' ';
    public static int TextRenderLimit { get; set; }

    static CharacterMatrixDefinition()
    {
        Width = 40;
        Height = 25;
        TextRenderLimit = 0;
    }

    public static bool[] CreateTerminations(Resolution resolution) =>
        resolution switch
        {
            Resolution.Pixels640X200Characters80X25 or Resolution.Pixels480X200Characters60X25 or Resolution.Pixels320X200Characters40X25 or Resolution.Pixels160X200Characters20X25 => new bool[25],
            _ => throw new ArgumentOutOfRangeException(nameof(resolution), resolution, null)
        };
}
