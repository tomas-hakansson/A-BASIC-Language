using System;
using System.Drawing;
using A_BASIC_Language.Language;
using A_BASIC_Language.TerminalMatrix.PixelMapLibrary.FontManagement;
using A_BASIC_Language.TerminalMatrix.PixelMapLibrary.FontManagement.Fonts;

namespace A_BASIC_Language.TerminalMatrix.PixelMapLibrary.SpriteManagement;

[Microsoft.VisualStudio.TestTools.UnitTesting.TestClass]
public class SwedishFontTests
{
    [Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
    public void SwedishGlyphsRenderAndOccupyTheirOwnMemorySlotsInBothFonts()
    {
        foreach (var selectedFont in new[] { CurrentFont.C64, CurrentFont.Pet })
        {
            var sprite = FontMonochromeSprite.Create(selectedFont);
            TerminalFont font = selectedFont == CurrentFont.C64 ? new C64TerminalFont() : new PetTerminalFont();
            var memory = new byte[65536];
            sprite.CopyToMemory(memory, 53248);

            foreach (var character in "ÅÄÖåäöAa\\")
            {
                var code = Petscii.TryGetSwedishCode(character, out var mapped) ? mapped : (byte)character;
                using var bitmap = Pixelmap.CreateCompatibleBitmap(8, 8);
                var pixels = new Pixelmap(bitmap);
                pixels.LockBits();
                sprite.DrawOpaque(pixels, character, 0, 0, Color.White, Color.Black);
                pixels.UnlockBits();
                var litPixels = 0;
                
                for (var y = 0; y < 8; y++)
                {
                    byte expectedRow = 0;

                    for (var x = 0; x < 8; x++)
                    {
                        var expected = font[character].Pixels[x, y];

                        if (expected)
                        {
                            expectedRow |= (byte)(128 >> x); litPixels++;
                        }
                        
                        Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(expected,
                            bitmap.GetPixel(x, y).R == 255, $"{selectedFont}: {character} ({x},{y})");
                    }

                    Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(expectedRow,
                        memory[53248 + code * 8 + y], $"{selectedFont}: {character} row {y}");
                }
                Microsoft.VisualStudio.TestTools.UnitTesting.Assert.IsTrue(litPixels > 0);
            }
        }
    }

    [Microsoft.VisualStudio.TestTools.UnitTesting.TestMethod]
    public void EditingSwedishGlyphRowsSurvivesMemoryCopyAndFontSwitchRestoresDefaults()
    {
        foreach (var selectedFont in new[] { CurrentFont.C64, CurrentFont.Pet })
        {
            var sprite = FontMonochromeSprite.Create(selectedFont);
            var memory = new byte[65536];
            sprite.CopyToMemory(memory, 53248);
            var original = (byte[])memory.Clone();

            for (byte code = 128; code <= 133; code++)
                sprite.SetGlyphRow(code, 0, 255);
            
            sprite.CopyToMemory(memory, 53248);
            
            for (var address = 53248; address <= 55295; address++)
            {
                var offset = address - 53248;
                var edited = offset / 8 >= 128 && offset / 8 <= 133 && offset % 8 == 0;
                Microsoft.VisualStudio.TestTools.UnitTesting.Assert.AreEqual(edited ? (byte)255 : original[address], memory[address]);
            }

            sprite = sprite.ChangeFont(selectedFont);
            sprite.CopyToMemory(memory, 53248);
            Microsoft.VisualStudio.TestTools.UnitTesting.CollectionAssert.AreEqual(original, memory);
        }
    }
}
