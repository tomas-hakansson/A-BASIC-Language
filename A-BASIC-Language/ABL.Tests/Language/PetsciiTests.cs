using System;
using System.Collections.Concurrent;
using Microsoft.VisualStudio.TestTools.UnitTesting;

namespace A_BASIC_Language.Language;

[TestClass]
public class PetsciiTests
{
    [TestMethod]
    public void SwedishCharactersHaveDistinctExtensionCodes()
    {
        var codePage = new TerminalMatrix.PixelMapLibrary.FontManagement.TerminalCodePage();
        for (var index = 0; index < Petscii.SwedishCharacters.Length; index++)
        {
            var character = Petscii.SwedishCharacters[index];
            var code = (byte)(128 + index);
            Assert.AreEqual((int)code, Petscii.Encode(character));
            Assert.AreEqual(character, Petscii.Decode(code));
            Assert.AreEqual(code, codePage.Asc[character]);
            Assert.AreEqual(character, codePage.Chr[code]);
        }
        Assert.AreEqual('\\', codePage.Chr[92]);
    }

    [TestMethod]
    public void UsesExpectedCodesForMappedCharacters()
    {
        Assert.AreEqual(32, Petscii.Encode(' '));
        Assert.AreEqual(65, Petscii.Encode('A'));
        Assert.AreEqual('Z', Petscii.Decode(90));
    }

    [TestMethod]
    public void LowercaseLettersUseTheSameCodesAsUppercaseLetters()
    {
        for (var offset = 0; offset < 26; offset++)
            Assert.AreEqual(65 + offset, Petscii.Encode((char)('a' + offset)));
    }

    [TestMethod]
    public void AllByteValuesRoundTripThroughCharacters()
    {
        for (var code = 0; code <= byte.MaxValue; code++)
            Assert.AreEqual(code, Petscii.Encode(Petscii.Decode((byte)code)), $"PETSCII code {code}");
    }
}
