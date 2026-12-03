using System.Text.RegularExpressions;
using A_BASIC_Language.StringManipulation;

namespace A_BASIC_Language.Gui.PreProcessor;

public class PreProcessorParser
{
    private readonly string _command;

    public PreProcessorParser(string? command)
    {
        _command = (command ?? "").Trim().ToUpper();
    }

    public PreProcessorParserResult Parse(out string message, out string? argument)
    {
        message = "Did not understand that.";
        argument = null;
        var c = Regex.Replace(_command, @"\s+", " ");
        var parts = c.Split(' ');

        switch (parts.Length)
        {
            case 1:
                switch (parts[0])
                {
                    case "HELP":
                        message = "";
                        return PreProcessorParserResult.Help;
                    case "COLORTHEME":
                        message = "";
                        return PreProcessorParserResult.ColorTheme;
                    case "FULLSCREEN":
                        message = "Toggle fullscreen.";
                        return PreProcessorParserResult.ToggleFullscreen;
                    case "LOG":
                        message = "Toggle debug output.";
                        return PreProcessorParserResult.ToggleLog;
                    case "QUIT":
                        message = "Quit.";
                        return PreProcessorParserResult.Quit;
                    case "RES":
                        message = "Toggle resolution.";
                        return PreProcessorParserResult.ToggleResolution;
                    case "LIST":
                        message = "List source code.";
                        return PreProcessorParserResult.List;
                    case "COPYSOURCE":
                        message = "";
                        return PreProcessorParserResult.CopySource;
                    case "HQ-RENDER":
                        message = "Toggle high quality render.";
                        return PreProcessorParserResult.HighQualityRenderToggle;
                    case "101":
                        message = "Show 101 games.";
                        return PreProcessorParserResult.Show101Games;
                    case "LOAD101":
                        message = "Game name required.";
                        return PreProcessorParserResult.QuietError;
                    case "RUN101":
                        message = "Game name required.";
                        return PreProcessorParserResult.QuietError;
                    default:
                        return PreProcessorParserResult.Unknown;
                }
            case 2:
                switch (parts[0])
                {
                    case "COLORTHEME":
                        argument = parts[1];
                        message = "";
                        return PreProcessorParserResult.ColorTheme;
                    case "FULLSCREEN":
                        if (parts[1].IsTrue())
                        {
                            message = "Switch to fullscreen.";
                            return PreProcessorParserResult.FullscreenOn;
                        }

                        if (parts[1].IsFalse())
                        {
                            message = "Switch to windowed mode.";
                            return PreProcessorParserResult.FullscreenOff;
                        }

                        return PreProcessorParserResult.Unknown;
                    case "LOG":
                        if (parts[1].IsTrue())
                        {
                            message = "Turn on debug output.";
                            return PreProcessorParserResult.LogOn;
                        }

                        if (parts[1].IsFalse())
                        {
                            message = "Turn off debug output.";
                            return PreProcessorParserResult.LogOff;
                        }

                        return PreProcessorParserResult.Unknown;
                    case "RES":
                        switch (parts[1])
                        {
                            case "1":
                                return PreProcessorParserResult.Resolution1;
                            case "2":
                                return PreProcessorParserResult.Resolution2;
                            case "3":
                                return PreProcessorParserResult.Resolution3;
                            case "4":
                                return PreProcessorParserResult.Resolution4;
                            default:
                                message = "Did not understand that.";
                                return PreProcessorParserResult.Unknown;
                        }
                    case "HQ-RENDER":
                        if (parts[1].IsTrue())
                        {
                            message = "Turn on high quality rendering.";
                            return PreProcessorParserResult.HighQualityRenderOn;
                        }

                        if (parts[1].IsFalse())
                        {
                            message = "Turn off high quality rendering.";
                            return PreProcessorParserResult.HighQualityRenderOff;
                        }

                        return PreProcessorParserResult.Unknown;
                    case "LOAD101":
                    case "RUN101":
                        var gameName = Regex.Match(parts[1], @"\A(?:""([^""]+)""|([^""]+))\z");
                        if (!gameName.Success)
                        {
                            message = "Expected a game name with optional double quotes.";
                            return PreProcessorParserResult.QuietError;
                        }

                        argument = gameName.Groups[1].Success ? gameName.Groups[1].Value : gameName.Groups[2].Value;
                        if (parts[0] == "LOAD101")
                        {
                            message = "Load from the 101 list: " + argument;
                            return PreProcessorParserResult.Load101Games;
                        }

                        message = "Run from the 101 list: " + argument;
                        return PreProcessorParserResult.Run101Games;
                    default:
                        message = "Did not understand that.";
                        return PreProcessorParserResult.Unknown;
                }
            default:
                message = "Did not understand that.";
                return PreProcessorParserResult.Unknown;
        }
    }
}
