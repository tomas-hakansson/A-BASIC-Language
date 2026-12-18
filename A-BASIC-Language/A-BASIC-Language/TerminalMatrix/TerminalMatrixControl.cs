
using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Globalization;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Windows.Forms;
using A_BASIC_Language.Properties;
using A_BASIC_Language.TerminalMatrix.Definitions;
using A_BASIC_Language.TerminalMatrix.Events;
using A_BASIC_Language.TerminalMatrix.PixelMapLibrary;
using A_BASIC_Language.TerminalMatrix.PixelMapLibrary.FontManagement;
using A_BASIC_Language.TerminalMatrix.PixelMapLibrary.SpriteManagement;
using A_BASIC_Language.TerminalMatrix.TerminalColor;

namespace A_BASIC_Language.TerminalMatrix;

public partial class TerminalMatrixControl : UserControl
{
    private const int FontMemoryStart = 53248;
    private const int FontMemorySize = FontMonochromeSprite.GlyphCount * FontMonochromeSprite.GlyphSize;
    private DateTime _tickTime;
    private bool[] _terminations;
    private bool _automaticScroll = true;
    private bool _scrollLock = true;
    private bool _pagedOutput;
    private Action? _pagedOutputInterrupted;
    private int _pageRows;
    private bool _morePending;
    private bool _moreInterrupted;
    private byte[,] _characterColorMap;
    private char[,] _characterMap;
    private readonly SortedDictionary<int, (int X, int Y, char Character, byte Color)> _blockSprites = new();
    private Pixelmap? _pixelMap;
    private Bitmap? _fastBitmap;
    private bool _cursorVisibleBlink;
    private bool _cursorVisible = true;
    private readonly System.Windows.Forms.Timer _timer = new();
    private string _lastInput;
    private int _inputBreakVersion;
    private readonly Queue<char> _pendingKeys = new();
    private bool _keyboardPolling;
    private readonly HashSet<Keys> _heldKeys = new();
    private Form? _keyboardForm;
    private readonly Palette _palette;
    private TerminalState TerminalState { get; }
    private readonly TerminalMatrixKeypressHandler _keypressHandler;
    private FontMonochromeSprite _fontMonochromeSprite;
    private byte[]? _fontMemory;
    private bool _textPixelsChanged;
    private Size _border;
    private bool _resolutionIncorrect;
    private FontConfiguration? _currentFont;
    private int PixelWidth => CharacterWidth * 8;
    private int PixelHeight => CharacterHeight * 8;
    internal int[,] GraphicsPixels { get; private set; } = new int[0, 0];
    private Bitmap? _frozenScreen;
    internal bool AutomaticScreenUpdates => _frozenScreen == null;
    public event TypedLineDelegate? TypedLine;
    public event InputCompletedDelegate? InputCompleted;
    public event UserBreakDelegate? UserBreak;
    public event RequestToggleFullscreenDelegate? RequestToggleFullscreen;
    public event FunctionKeyPressedDelegate? FunctionKeyPressed;
    public event TickDelegate? Tick;
    public bool IsInInputState => TerminalState.InputMode;
    public int CharacterWidth { get; private set; } = 40;
    public int CharacterHeight { get; private set; } = 25;
    public int TextRenderLimit { get; private set; }
    public RenderingMode RenderingMode { get; set; }
    public Resolution Resolution { get; private set; }
    public bool QuitFlag { get; private set; }
    public Coordinate CursorPosition { get; private set; }
    public byte CurrentCursorColor { get; set; }
    public byte BackgroundColor { get; private set; }
    public byte BorderColor { get; private set; }
    public ProgramLineDictionary ProgramLines { get; } = new();
    public int[,] Background24Bit { get; private set; }
    public bool UseBackground24Bit { get; set; }
    public bool GraphicsEnabled { get; private set; }
    public int GraphicsForegroundColor { get; private set; } = 2;
    public Point GraphicsCursor { get; private set; } = Point.Empty;
    public Action<Graphics>? ControlOverlayPainter { get; set; }
    public bool AutoProgramManagement { get; set; }
    public bool UnlimitedInput { get; set; }

    [System.Runtime.InteropServices.DllImport("user32.dll", CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
    private static extern short VkKeyScan(char character);

    [System.Runtime.InteropServices.DllImport("user32.dll")]
    private static extern short GetKeyState(int virtualKey);

#pragma warning disable CS8618
    public TerminalMatrixControl()
#pragma warning restore CS8618
    {
        _resolutionIncorrect = true;
        _fontMonochromeSprite = FontMonochromeSprite.Create((CurrentFont)Settings.Default.Font);
        _cursorVisibleBlink = false;
        _lastInput = "";
        _palette = new Palette();
        TerminalState = new TerminalState();
        _keypressHandler = new TerminalMatrixKeypressHandler(this);
        CurrentCursorColor = (int)ColorName.White;
        _timer.Interval = 1000;
        QuitFlag = false;
        HasFocus = true;
        InitializeComponent();
    }

    internal void BeginPagedOutput(Action? onInterrupted = null)
    {
        _pagedOutputInterrupted = onInterrupted;
        _pagedOutput = true;
        _pageRows = 0;
    }

    internal void EndPagedOutput()
    {
        _pagedOutput = false;
        _pagedOutputInterrupted = null;
    }

    internal void SetScrollLock(bool enabled)
    {
        _scrollLock = enabled;
        _pageRows = 0;
    }

    private void CompleteOutputRow()
    {
        if (!_pagedOutput || !_automaticScroll || !_scrollLock || TerminalState.InputMode)
            return;
        
        if (++_pageRows < Math.Min(24, CharacterHeight - TextRenderLimit - 1))
            return;

        var row = CharacterHeight - 1;
        var savedX = CursorPosition.X;
        var savedY = CursorPosition.Y;
        var restoreFast = !AutomaticScreenUpdates;
        _moreInterrupted = false;
        _morePending = true;
        _pendingKeys.Clear();
        ClearLine(_characterMap, row, CharacterMatrixDefinition.CharacterEmpty);
        ClearLine(_characterColorMap, row, CurrentCursorColor);
        var message = $"More... ({DateTime.Now:HH:mm:ss})";

        for (var x = 0; x < message.Length && x < CharacterWidth; x++)
            _characterMap[x, row] = message[x];

        try
        {
            if (restoreFast)
                SetAutomaticScreenUpdates(true);
            UpdateBitmap();
            Refresh();

            while (_morePending && !QuitFlag && !IsDisposed)
            {
                Application.DoEvents();
                Thread.Sleep(1);
            }
        }
        finally
        {
            _morePending = false;
            ClearLine(_characterMap, row, CharacterMatrixDefinition.CharacterEmpty);
            _terminations[row] = true;
            CursorPosition.X = savedX;
            CursorPosition.Y = savedY;
            _pageRows = 0;
            UpdateBitmap();
            Invalidate();
            if (restoreFast && !QuitFlag && !IsDisposed)
                SetAutomaticScreenUpdates(false);
        }

        if (QuitFlag || IsDisposed)
            throw new OperationCanceledException();

        if (_moreInterrupted)
        {
            var onInterrupted = _pagedOutputInterrupted;
            EndPagedOutput();
            if (onInterrupted == null)
                throw new OperationCanceledException();

            // Finish the current output operation so its stack effects and any
            // wrapped text are complete before the interpreter saves CONT.
            onInterrupted();
        }
    }

    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _keyboardForm = FindForm();

        if (_keyboardForm != null)
        {
            _keyboardForm.Deactivate += KeyboardFormDeactivated;
            _keyboardForm.Activated += KeyboardFormActivated;
        }
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        if (_keyboardForm != null)
        {
            _keyboardForm.Deactivate -= KeyboardFormDeactivated;
            _keyboardForm.Activated -= KeyboardFormActivated;
        }

        _keyboardForm = null;
        _heldKeys.Clear();
        base.OnHandleDestroyed(e);
    }

    private void KeyboardFormDeactivated(object? sender, EventArgs e) =>
        _heldKeys.Clear();

    private void KeyboardFormActivated(object? sender, EventArgs e) =>
        SampleHeldKeys();

    private void SampleHeldKeys()
    {
        _heldKeys.Clear();

        if (!_keyboardPolling || !Focused)
            return;

        for (var key = 1; key <= 255; key++)
        {
            if ((GetKeyState(key) & 0x8000) != 0)
                _heldKeys.Add((Keys)key);
        }
    }

    protected override void OnGotFocus(EventArgs e)
    {
        base.OnGotFocus(e);
        SampleHeldKeys();
    }

    internal bool IsKeyDown(int code)
    {
        Application.DoEvents();

        var key = code switch
        {
            8 => Keys.Back,
            9 => Keys.Tab,
            13 => Keys.Enter,
            27 => Keys.Escape,
            256 => Keys.Left,
            257 => Keys.Right,
            258 => Keys.Up,
            259 => Keys.Down,
            260 => Keys.ShiftKey,
            261 => Keys.ControlKey,
            262 => Keys.Menu,
            _ => Keys.None
        };

        if (key == Keys.None)
        {
            var character = code >= 32 && code <= 126 ? (char)code :
                code >= 128 && code <= 133 ? Language.Petscii.Decode((byte)code) : '\0';

            if (character == '\0')
                return false;

            var mapped = VkKeyScan(character);

            if (mapped == -1)
                return false;

            key = (Keys)(mapped & 255);
        }

        return _heldKeys.Contains(key);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        _heldKeys.Remove(e.KeyCode);
        base.OnKeyUp(e);
    }

    protected override void OnLostFocus(EventArgs e)
    {
        _heldKeys.Clear();
        base.OnLostFocus(e);
    }

    internal void SetKeyboardPolling(bool enabled)
    {
        _pendingKeys.Clear();
        _heldKeys.Clear();
        _keyboardPolling = enabled;
        SampleHeldKeys();
    }

    internal string ReadKey()
    {
        Application.DoEvents();
        return _pendingKeys.Count > 0 ? _pendingKeys.Dequeue().ToString() : "";
    }

    public void ClearGraphics()
    {
        Array.Clear(GraphicsPixels, 0, GraphicsPixels.Length);

        if (GraphicsEnabled)
            UpdateBitmap();
    }

    public void ResetGraphics()
    {
        Array.Clear(GraphicsPixels, 0, GraphicsPixels.Length);
        GraphicsEnabled = false;
        GraphicsForegroundColor = 2;
        GraphicsCursor = Point.Empty;
        UpdateBitmap();
    }

    public void SetGraphicsColor(int color)
    {
        if (color < 1 || color > 16)
            throw new ArgumentOutOfRangeException(nameof(color));

        GraphicsForegroundColor = color;
    }

    public void PlotPixel(int x, int y, int? color = null)
    {
        if (color.HasValue && (color.Value < 1 || color.Value > 16))
            throw new ArgumentOutOfRangeException(nameof(color));

        if (color.HasValue)
            SetGraphicsColor(color.Value);

        GraphicsCursor = new Point(x, y);

        if (x < 0 || y < 0 || x >= PixelWidth || y >= PixelHeight)
            return;

        GraphicsPixels[x, y] = _palette.GetColor(GraphicsForegroundColor - 1).ToArgb();

        if (GraphicsEnabled)
            UpdateBitmap();
    }

    public void DrawImage(AblPaint.Components.PicImage image, int x, int y, int? transparentIndex)
    {
        var left = Math.Max(0, x);
        var top = Math.Max(0, y);
        var right = (int)Math.Min(PixelWidth, (long)x + image.Width);
        var bottom = (int)Math.Min(PixelHeight, (long)y + image.Height);

        if (left >= right || top >= bottom)
            return;

        var colors = new int[16];
        
        for (var index = 0; index < colors.Length; index++)
            colors[index] = _palette.GetColor(index).ToArgb();

        var changed = false;
        
        for (var row = top; row < bottom; row++)
        {
            var source = (row - y) * image.Width + (left - x);

            for (var column = left; column < right; column++)
            {
                var index = image.Pixels[source++];

                if (index == transparentIndex)
                    continue;

                GraphicsPixels[column, row] = colors[index];
                changed = true;
            }
        }

        if (changed && GraphicsEnabled)
            UpdateBitmap();
    }

    public void DrawBox(int x1, int y1, int x2, int y2, bool filled, int? color = null)
    {
        if (color.HasValue)
            SetGraphicsColor(color.Value);
        int left = Math.Min(x1, x2), right = Math.Max(x1, x2);
        int top = Math.Min(y1, y2), bottom = Math.Max(y1, y2);
        int firstX = Math.Max(0, left), lastX = Math.Min(PixelWidth - 1, right);
        int firstY = Math.Max(0, top), lastY = Math.Min(PixelHeight - 1, bottom);
        int pixel = _palette.GetColor(GraphicsForegroundColor - 1).ToArgb();
        bool changed = false;
        for (int y = firstY; y <= lastY; y++)
        {
            if (filled || y == top || y == bottom)
            {
                for (int x = firstX; x <= lastX; x++)
                {
                    GraphicsPixels[x, y] = pixel;
                    changed = true;
                }
            }
            else if (firstX <= lastX)
            {
                if (left >= firstX && left <= lastX)
                {
                    GraphicsPixels[left, y] = pixel;
                    changed = true;
                }
                if (right >= firstX && right <= lastX)
                {
                    GraphicsPixels[right, y] = pixel;
                    changed = true;
                }
            }
        }
        if (changed && GraphicsEnabled)
            UpdateBitmap();
    }

    public void DrawLine(int? x1, int? y1, int x2, int y2, int? color = null)
    {
        if (color.HasValue)
            SetGraphicsColor(color.Value);

        long startX = x1 ?? GraphicsCursor.X;
        long startY = y1 ?? GraphicsCursor.Y;
        GraphicsCursor = new Point(x2, y2);
        var dx = Math.Abs(x2 - startX);
        var dy = Math.Abs(y2 - startY);
        long sx = startX <= x2 ? 1 : -1;
        long sy = startY <= y2 ? 1 : -1;
        var horizontal = dx >= dy;
        var major = horizontal ? dx : dy;
        var minor = horizontal ? dy : dx;
        var start = horizontal ? startX : startY;
        var step = horizontal ? sx : sy;
        long limit = (horizontal ? PixelWidth : PixelHeight) - 1;
        // Restrict iteration to the visible major axis, preserving the original
        // raster's rounding even when endpoints are far outside the screen.
        var first = Math.Max(0, step > 0 ? -start : start - limit);
        var last = Math.Min(major, step > 0 ? limit - start : start);
        var pixel = _palette.GetColor(GraphicsForegroundColor - 1).ToArgb();
        var changed = false;

        for (var i = first; i <= last; i++)
        {
            // Decimal avoids overflow for the full range of Int32 endpoints.
            var offset = major == 0 ? 0 : (long)decimal.Floor(((decimal)i * minor + major / 2m) / major);
            var x = startX + sx * (horizontal ? i : offset);
            var y = startY + sy * (horizontal ? offset : i);

            if (x < 0 || y < 0 || x >= PixelWidth || y >= PixelHeight)
                continue;

            GraphicsPixels[(int)x, (int)y] = pixel;
            changed = true;
        }

        if (changed && GraphicsEnabled)
            UpdateBitmap();
    }

    public void SetGraphics(bool enabled, bool clear)
    {
        if (enabled && clear)
            Array.Clear(GraphicsPixels, 0, GraphicsPixels.Length);

        GraphicsEnabled = enabled;
        UpdateBitmap();
    }

    public void SetBackgroundColor(byte color)
    {
        BackgroundColor = color;

        if (_pixelMap != null)
        {
            ClearPixelMap();
            UpdateBitmap();
        }
    }

    public void SetBorderColor(byte color)
    {
        BorderColor = color;

        if (_pixelMap != null)
            UpdateBitmap();
    }

    public FontConfiguration CurrentFont
    {
        get
        {
            _currentFont ??= new FontConfigurationList().Get((CurrentFont)Settings.Default.Font);
            var list = new FontConfigurationList();
            return list.Get(_currentFont.Value);
        }
        set
        {
            _fontMonochromeSprite = _fontMonochromeSprite.ChangeFont(value.Id);
            _currentFont = value;
            Settings.Default.Font = (int)value.Id;

            if (_fontMemory != null)
                _fontMonochromeSprite.CopyToMemory(_fontMemory, FontMemoryStart);

            _textPixelsChanged = true;
            Refresh();
        }
    }

    internal void EnsureGlyph(char character) =>
        _fontMonochromeSprite.EnsureGlyph(character);

    internal void AttachFontMemory(byte[] memory)
    {
        if (ReferenceEquals(_fontMemory, memory))
            return;

        _fontMonochromeSprite.CopyToMemory(memory, FontMemoryStart);
        _fontMemory = memory;
    }

    internal void UpdateFontMemory(int address, byte value)
    {
        var offset = address - FontMemoryStart;

        if (offset < 0 || offset >= FontMemorySize)
            return;

        var code = (byte)(offset / FontMonochromeSprite.GlyphSize);
        var row = offset % FontMonochromeSprite.GlyphSize;
        _fontMonochromeSprite.SetGlyphRow(code, row, value);
        _textPixelsChanged = true;
        Invalidate();
    }

    public bool HasFocus
    {
        get;
        set
        {
            field = value;
            Invalidate();
        }
    }

    /// <summary>
    /// The width of the border in physical pixels.
    /// </summary>
    public int BorderWidth
    {
        get => _border.Width;
        set
        {
            if (_border.Width != value)
                _resolutionIncorrect = true;

            _border.Width = value;
        }
    }

    /// <summary>
    /// The height of the border in physical pixels.
    /// </summary>
    public int BorderHeight
    {
        get => _border.Height;
        set
        {
            if (_border.Height != value)
                _resolutionIncorrect = true;

            _border.Height = value;
        }
    }

    public bool Use32BitForeground
    {
        get;
        set
        {
            if (field != value)
                _resolutionIncorrect = true;

            field = value;
        }
    }

    public void SetPixelsToBackground(StillImageSprite image, int x, int y)
    {
        var startX = x + BorderWidth;
        var startY = y + BorderHeight;
        var maxWidth = Background24Bit.GetLength(0) - BorderWidth;
        var maxHeight = Background24Bit.GetLength(1) - BorderHeight;

        for (var sourceY = 0; sourceY < image.Height; sourceY++)
        {
            for (var sourceX = 0; sourceX < image.Width; sourceX++)
            {
                var targetX = startX + sourceX;
                var targetY = startY + sourceY;

                if (targetX >= BorderWidth && targetX < maxWidth && targetY >= BorderHeight && targetY < maxHeight)
                    Background24Bit[targetX, targetY] = image.Get(sourceX, sourceY);
            }
        }
    }

    private void UserControl1_Load(object sender, EventArgs e)
    {
        DoubleBuffered = true;
        SetResolution(Resolution.Pixels320X200Characters40X25);
        _timer.Tick += Blink;
        _timer.Enabled = true;
        _tickTime = DateTime.Now;
    }

    /// <summary>
    /// First visible text line.
    /// </summary>
    /// <param name="limit">0 (all lines are visible) to CharacterHeight - 2 (only the bottom two lines are visible)</param>
    public void SetTextRenderLimit(int limit)
    {
        if (limit < 0 || limit > CharacterHeight - 2)
            throw new ArgumentOutOfRangeException(nameof(limit));

        if (CursorPosition.Y < limit)
            CursorPosition.Y = limit;

        TextRenderLimit = limit;
        UpdateBitmap();
        Invalidate();
    }

    public void SetStartPosition(int x, int y)
    {
        CursorPosition.Set(x, y);
    }

    public void SetResolution(Resolution resolution)
    {
        Resolution = resolution;
        var characterSize = ResolutionHelper.GetCharacterMapSize(resolution);
        CharacterWidth = characterSize.Width;
        CharacterHeight = characterSize.Height;
        TextRenderLimit = Math.Min(TextRenderLimit, CharacterHeight - 2);
        CursorPosition = new Coordinate(0, 0, CharacterWidth, CharacterHeight);
        _characterColorMap = new byte[CharacterWidth, CharacterHeight];
        _characterMap = new char[CharacterWidth, CharacterHeight];
        _terminations = CharacterMatrixDefinition.CreateTerminations(Resolution);
        _fastBitmap?.Dispose();
        var size = ResolutionHelper.GetPixelSize(resolution, BorderWidth, BorderHeight);
        _fastBitmap = Pixelmap.CreateCompatibleBitmap(size.Width, size.Height);
        _pixelMap = new Pixelmap(_fastBitmap);
        _resolutionIncorrect = false;
        Background24Bit = new int[size.Width, size.Height];
        GraphicsPixels = new int[PixelWidth, PixelHeight];
        Clear();
    }

    internal void ResizePreservingContents(Resolution resolution)
    {
        var characters = _characterMap;
        var colors = _characterColorMap;
        var terminations = _terminations;
        var background = Background24Bit;
        var graphics = GraphicsPixels;
        var cursor = CursorPosition;
        SetResolution(resolution);
        var columns = Math.Min(characters.GetLength(0), CharacterWidth);
        var rows = Math.Min(characters.GetLength(1), CharacterHeight);

        for (var x = 0; x < columns; x++)
        {
            for (var y = 0; y < rows; y++)
            {
                _characterMap[x, y] = characters[x, y];
                _characterColorMap[x, y] = colors[x, y];
            }
        }

        Array.Copy(terminations, _terminations, rows);

        for (var x = 0; x < Math.Min(graphics.GetLength(0), PixelWidth); x++)
        {
            for (var y = 0; y < Math.Min(graphics.GetLength(1), PixelHeight); y++)
            {
                GraphicsPixels[x, y] = graphics[x, y];
            }
        }

        var pixelColumns = Math.Min(background.GetLength(0), Background24Bit.GetLength(0)) - BorderWidth;
        var pixelRows = Math.Min(background.GetLength(1), Background24Bit.GetLength(1)) - BorderHeight;

        for (var x = BorderWidth; x < pixelColumns; x++)
        {
            for (var y = BorderHeight; y < pixelRows; y++)
            {
                Background24Bit[x, y] = background[x, y];
            }
        }

        SetStartPosition(Math.Min(cursor.X, CharacterWidth - 1), Math.Min(cursor.Y, CharacterHeight - 1));
        UpdateBitmap();
    }

    public Size GetCharacterMapSize() =>
        ResolutionHelper.GetCharacterMapSize(Resolution);

    internal void SetCursorVisible(bool visible)
    {
        _cursorVisible = visible;
        UpdateBitmap();
    }

    private void Blink(object? sender, EventArgs e)
    {
        _cursorVisibleBlink = !_cursorVisibleBlink;
        UpdateBitmap();
        Invalidate();

        if (DateTime.Now.Subtract(_tickTime).TotalSeconds >= 0.9)
        {
            _tickTime = DateTime.Now;
            Tick?.Invoke(this, new TickEventArgs(CursorPosition.X, CursorPosition.Y));
        }
    }

    public void ClearColorMap()
    {
        for (var y = 0; y < CharacterHeight; y++)
            for (var x = 0; x < CharacterWidth; x++)
                _characterColorMap[x, y] = CurrentCursorColor;
    }

    public void ClearCharacterMap()
    {
        for (var y = 0; y < CharacterHeight; y++)
            for (var x = 0; x < CharacterWidth; x++)
                _characterMap[x, y] = CharacterMatrixDefinition.CharacterEmpty;

        for (var y = 0; y < CharacterHeight; y++)
            _terminations[y] = true;
    }

    public void ClearPixelMap()
    {
        if (_pixelMap == null)
            return;

        _pixelMap.LockBits();

        try
        {
            _pixelMap.Clear(_palette.GetColor(BackgroundColor));
        }
        finally
        {
            _pixelMap.UnlockBits();
        }
    }

    public void Clear()
    {
        _pageRows = 0;
        ClearColorMap();
        ClearCharacterMap();
        ClearPixelMap();
    }

    public void HorizontalLine(int y, ColorName color)
    {
        for (var x = 0; x < PixelWidth; x++)
            _pixelMap?.RangeSafeSetPixel(x, y, _palette.GetColor(color));
    }

    public byte[,] LoadPictureFromGif(string filename)
    {
        using var gif = new Bitmap(filename);
        var result = new byte[gif.Width, gif.Height];

        for (var y = 0; y < gif.Height; y++)
            for (var x = 0; x < gif.Width; x++)
                result[x, y] = _palette.SearchColor(gif.GetPixel(x, y));

        return result;
    }

    internal void WriteCharacterAt(int x, int y, char character, byte? color = null)
    {
        if (x < 0 || x >= CharacterWidth || y < 0 || y >= CharacterHeight)
            return;

        _characterMap[x, y] = character;

        if (color.HasValue)
            _characterColorMap[x, y] = color.Value;

        _textPixelsChanged = true;
        Invalidate();
    }

    internal void CreateBlockSprite(int number, int x, int y, char character, byte color)
    {
        _blockSprites[number] = (x, y, character, color);
        Invalidate();
    }

    internal int CharacterAt(int x, int y, bool includeSprites = true)
    {
        if (x < 0 || x >= CharacterWidth || y < 0 || y >= CharacterHeight)
            return -1;

        var character = _characterMap[x, y];
        // Sprites are painted in ascending ID order; the last matching one is visible.
        if (includeSprites)
        {
            foreach (var sprite in _blockSprites.Values.Where(sprite => sprite.X == x && sprite.Y == y))
                character = sprite.Character;
        }

        if (character < 128)
            return character >= 'a' && character <= 'z' ? character - 'a' + 'A' : character;

        return Language.Petscii.Encode(character);
    }

    internal void MoveBlockSprite(int number, int x, int y, char? character, bool relative = false)
    {
        if (!_blockSprites.TryGetValue(number, out var sprite))
        {
            var command = relative ? "RELMOVEBLOCKSPRITE" : "MOVEBLOCKSPRITE";
            throw new InvalidOperationException($"{command}: block sprite {number} does not exist.");
        }

        if (relative)
        {
            x = checked(sprite.X + x);
            y = checked(sprite.Y + y);
        }

        _blockSprites[number] = (x, y, character ?? sprite.Character, sprite.Color);
        Invalidate();
    }

    internal void DeleteBlockSprite(int? number)
    {
        if (number.HasValue)
            _blockSprites.Remove(number.Value);
        else
            _blockSprites.Clear();

        Invalidate();
    }

    internal Point? GetBlockSpritePosition(int number) =>
        _blockSprites.TryGetValue(number, out var sprite) ? new Point(sprite.X, sprite.Y) : null;

    public void SetAutomaticScreenUpdates(bool enabled)
    {
        if (enabled)
        {
            _frozenScreen?.Dispose();
            _frozenScreen = null;
            UpdateBitmap();
            Update();
            return;
        }

        if (_frozenScreen != null || _fastBitmap == null || QuitFlag)
            return;

        RenderBitmap(invalidate: false);
        var snapshot = new Bitmap(_fastBitmap.Width, _fastBitmap.Height);
        using (var graphics = Graphics.FromImage(snapshot))
            PaintScreen(graphics, _fastBitmap, snapshot.Width, snapshot.Height);
        _frozenScreen = snapshot;
    }

    public void UpdateBitmap(Action<Pixelmap>? underText = null, Action<Pixelmap>? overText = null) =>
        RenderBitmap(invalidate: true, underText, overText);

    private void RenderBitmap(bool invalidate, Action<Pixelmap>? underText = null, Action<Pixelmap>? overText = null)
    {
        if (QuitFlag || !AutomaticScreenUpdates)
            return;

        if (_resolutionIncorrect)
        {
            SetResolution(Resolution);
            return;
        }

        if (_pixelMap == null)
            return;

        _pixelMap.LockBits();

        try
        {
            _pixelMap.Clear(_palette.GetColor(BackgroundColor));
            underText?.Invoke(_pixelMap);

            if (UseBackground24Bit)
            {
                for (var y = 0; y < _pixelMap.Height; y++)
                    for (var x = 0; x < _pixelMap.Width; x++)
                        _pixelMap.SetPixel(x, y, Color.FromArgb(Background24Bit[x, y]));
            }

            if (GraphicsEnabled)
                for (var y = 0; y < PixelHeight; y++)
                    for (var x = 0; x < PixelWidth; x++)
                        if (GraphicsPixels[x, y] != 0)
                            _pixelMap.SetPixel(x + BorderWidth, y + BorderHeight, Color.FromArgb(GraphicsPixels[x, y]));

            for (var y = TextRenderLimit; y < CharacterHeight; y++)
            {
                for (var x = 0; x < CharacterWidth; x++)
                {
                    var pixelX = x * 8 + BorderWidth;
                    var pixelY = y * 8 + BorderHeight;

                    if (_cursorVisible && CursorPosition.IsSame(x, y))
                    {
                        if (_cursorVisibleBlink)
                            _fontMonochromeSprite.DrawOpaque(_pixelMap, _characterMap[x, y], pixelX, pixelY, _palette.GetColor(CurrentCursorColor), _palette.GetColor(BackgroundColor));
                        else
                            _fontMonochromeSprite.DrawOpaque(_pixelMap, _characterMap[x, y], pixelX, pixelY, _palette.GetColor(BackgroundColor), _palette.GetColor(CurrentCursorColor));
                    }
                    else if (_characterMap[x, y] > 0)
                    {
                        if (GraphicsEnabled)
                            _fontMonochromeSprite.Draw(_pixelMap, _characterMap[x, y], pixelX, pixelY, _palette.GetColor(_characterColorMap[x, y]));
                        else
                            _fontMonochromeSprite.DrawOpaque(_pixelMap, _characterMap[x, y], pixelX, pixelY, _palette.GetColor(_characterColorMap[x, y]), _palette.GetColor(BackgroundColor));
                    }
                }
            }

            var border = _palette.GetColor(BorderColor);

            for (var y = 0; y < _pixelMap.Height; y++)
            {
                for (var x = 0; x < _pixelMap.Width; x++)
                {
                    if (x < BorderWidth || x >= BorderWidth + PixelWidth ||
                        y < BorderHeight || y >= BorderHeight + PixelHeight)
                        _pixelMap.SetPixel(x, y, border);
                }
            }

            overText?.Invoke(_pixelMap);
        }
        finally
        {
            _pixelMap.UnlockBits();
        }

        _textPixelsChanged = false;
        if (invalidate)
            Invalidate();
    }

    protected override void OnResize(EventArgs e)
    {
        Invalidate();
        base.OnResize(e);
    }

    protected override void OnPaint(PaintEventArgs e)
    {
        if (_pixelMap == null!)
            return;

        if (_textPixelsChanged)
            RenderBitmap(invalidate: false);

        switch (RenderingMode)
        {
            case RenderingMode.HighSpeed:
                e.Graphics.CompositingMode = CompositingMode.SourceCopy;
                e.Graphics.CompositingQuality = CompositingQuality.HighSpeed;
                e.Graphics.InterpolationMode = InterpolationMode.NearestNeighbor;
                e.Graphics.SmoothingMode = SmoothingMode.None;
                break;
            case RenderingMode.HighQuality:
                e.Graphics.CompositingMode = CompositingMode.SourceCopy;
                e.Graphics.CompositingQuality = CompositingQuality.HighQuality;
                e.Graphics.InterpolationMode = InterpolationMode.HighQualityBilinear;
                e.Graphics.SmoothingMode = SmoothingMode.HighQuality;
                break;
            default:
                throw new ArgumentOutOfRangeException();
        }

        if (_frozenScreen != null)
        {
            e.Graphics.DrawImage(_frozenScreen, 0, 0, Width, Height);
            return;
        }

        e.Graphics.Clear(_palette.GetColor(BorderColor));

        if (_fastBitmap != null)
            PaintScreen(e.Graphics, _fastBitmap);

        ControlOverlayPainter?.Invoke(e.Graphics);

        if (!Focused)
        {
            var graphicsState = e.Graphics.Save();
            try
            {
                e.Graphics.CompositingMode = CompositingMode.SourceOver;
                using var overlayBrush = new SolidBrush(Color.FromArgb(160, 0, 0, 0));
                using var textFormat = new StringFormat();
                textFormat.Alignment = StringAlignment.Center;
                textFormat.LineAlignment = StringAlignment.Center;

                e.Graphics.FillRectangle(overlayBrush, ClientRectangle);
                e.Graphics.DrawString("Not in focus", Font, Brushes.White, ClientRectangle, textFormat);
            }
            finally
            {
                e.Graphics.Restore(graphicsState);
            }
        }

        base.OnPaint(e);
    }

    private void PaintScreen(Graphics graphics, Bitmap screen, int? targetWidth = null, int? targetHeight = null)
    {
        var width = targetWidth ?? Width;
        var height = targetHeight ?? Height;
        var visibleSprites = _blockSprites.Values
            .Where(sprite => sprite.X >= 0 && sprite.X < CharacterWidth && sprite.Y >= 0 && sprite.Y < CharacterHeight)
            .ToArray();

        if (visibleSprites.Length == 0)
        {
            graphics.DrawImage(screen, 0, 0, width, height);
            return;
        }

        // Composite onto a copy so the text and graphics underneath each sprite stay intact.
        using var frame = (Bitmap)screen.Clone();
        var pixels = new Pixelmap(frame);
        pixels.LockBits();

        try
        {
            var background = _palette.GetColor(BackgroundColor);

            foreach (var sprite in visibleSprites)
            {
                _fontMonochromeSprite.DrawOpaque(pixels, sprite.Character, sprite.X * 8 + BorderWidth, sprite.Y * 8 + BorderHeight, _palette.GetColor(sprite.Color), background);
            }
        }
        finally
        {
            pixels.UnlockBits();
        }

        graphics.DrawImage(frame, 0, 0, width, height);
    }

    private void ShowKeyboardActivity()
    {
        _timer.Enabled = false;
        _cursorVisibleBlink = false;
        _timer.Enabled = true;
        UpdateBitmap();
        Invalidate();
    }

    private void TypeCharacter(char c)
    {
        _characterMap[CursorPosition.X, CursorPosition.Y] = c;
        _characterColorMap[CursorPosition.X, CursorPosition.Y] = CurrentCursorColor;

        if (CursorPosition.X < CharacterWidth - 1)
        {
            CursorPosition.X++;
        }
        else
        {
            // Only an actual wrap joins two physical rows into one logical line.
            var newContinuation = _terminations[CursorPosition.Y];
            var wrapsToTop = !_automaticScroll && !CursorPosition.CanMoveDown();
            _terminations[CursorPosition.Y] = false;
            AdvanceTextRow();

            CursorPosition.X = 0;
            if (newContinuation)
            {
                if (!wrapsToTop)
                {
                    ClearLine(_characterMap, CursorPosition.Y, CharacterMatrixDefinition.CharacterEmpty);
                    ClearLine(_characterColorMap, CursorPosition.Y, CurrentCursorColor);
                }
                _terminations[CursorPosition.Y] = true;
            }
        }

        ShowKeyboardActivity();
    }

    public void WriteText(string text)
    {
        var rows = WordWrapper.WordWrap(text, CharacterWidth);

        foreach (var row in rows)
            WriteLine(row);
    }

    protected override void OnPreviewKeyDown(PreviewKeyDownEventArgs e)
    {
        switch (e.KeyCode)
        {
            case Keys.Tab:
                e.IsInputKey = true;
                break;
            case Keys.Up:
                e.IsInputKey = true;
                break;
            case Keys.Right:
                e.IsInputKey = true;
                break;
            case Keys.Down:
                e.IsInputKey = true;
                break;
            case Keys.Left:
                e.IsInputKey = true;
                break;
        }

        base.OnPreviewKeyDown(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (_morePending)
        {
            // Wait for the chord's actual key so Ctrl+C can interrupt the page.
            if (e.KeyCode is Keys.ControlKey or Keys.ShiftKey or Keys.Menu)
            {
                e.SuppressKeyPress = true;
                return;
            }
            _moreInterrupted = e.KeyCode == Keys.C && e.Control;
            _morePending = false;
            e.Handled = true;
            e.SuppressKeyPress = true;
            return;
        }

        if (_keyboardPolling)
            _heldKeys.Add(e.KeyCode);

        if (_keyboardPolling && !TerminalState.InputMode && !(e.KeyCode == Keys.C && e.Control))
        {
            var character = e.KeyCode switch
            {
                Keys.Enter => '\r',
                Keys.Back => '\b',
                Keys.Tab => '\t',
                Keys.Escape => '\u001b',
                _ => '\0'
            };

            if (character != '\0')
            {
                _pendingKeys.Enqueue(character);
                e.SuppressKeyPress = true;
            }
            else if (e.Control || e.Alt)
            {
                e.SuppressKeyPress = true;
            }

            // Printable keys arrive through KeyPress; do not run the line editor.
            return;
        }

        if (e.KeyCode == Keys.Back)
        {
            var limit = TerminalState.InputMode && CursorPosition.Y == TerminalState.InputStartY
                ? TerminalState.InputStartX : 0;

            if (CursorPosition.X > limit)
            {
                CursorPosition.X--;
                DoDelete(_characterMap, CharacterMatrixDefinition.CharacterEmpty);
                DoDelete(_characterColorMap, _characterColorMap[CursorPosition.X, CursorPosition.Y]);
                ShowEffect();
            }

            return;
        }

        if (e is { KeyCode: Keys.C, Control: true })
        {
            e.SuppressKeyPress = true;

            if (TerminalState.InputMode)
            {
                _inputBreakVersion++;
                TerminalState.InputMode = false;
                _lastInput = "";
            }

            UserBreak?.Invoke(this, e);
            return;
        }

        switch (e.KeyData)
        {
            case Keys.F1:
                FunctionKeyPressed?.Invoke(this, new FunctionKeyEventArgs(FunctionKey.F1));
                break;
            case Keys.F2:
                FunctionKeyPressed?.Invoke(this, new FunctionKeyEventArgs(FunctionKey.F2));
                break;
            case Keys.F3:
                FunctionKeyPressed?.Invoke(this, new FunctionKeyEventArgs(FunctionKey.F3));
                break;
            case Keys.F4:
                FunctionKeyPressed?.Invoke(this, new FunctionKeyEventArgs(FunctionKey.F4));
                break;
            case Keys.F5:
                FunctionKeyPressed?.Invoke(this, new FunctionKeyEventArgs(FunctionKey.F5));
                break;
            case Keys.F6:
                FunctionKeyPressed?.Invoke(this, new FunctionKeyEventArgs(FunctionKey.F6));
                break;
            case Keys.F7:
                FunctionKeyPressed?.Invoke(this, new FunctionKeyEventArgs(FunctionKey.F7));
                break;
            case Keys.F8:
                FunctionKeyPressed?.Invoke(this, new FunctionKeyEventArgs(FunctionKey.F8));
                break;
            case Keys.F9:
                FunctionKeyPressed?.Invoke(this, new FunctionKeyEventArgs(FunctionKey.F9));
                break;
            case Keys.F10:
                FunctionKeyPressed?.Invoke(this, new FunctionKeyEventArgs(FunctionKey.F10));
                break;
            case Keys.F11:
                RequestToggleFullscreen?.Invoke(this, e);
                break;
            case Keys.PageUp:

                if (TerminalState.InputMode)
                    return;

                CursorPosition.Y = TextRenderLimit;
                ShowEffect();
                break;
            case Keys.PageDown:

                if (TerminalState.InputMode)
                    return;

                CursorPosition.Y = CharacterHeight - 1;
                ShowEffect();
                break;
            case Keys.Home:
                CursorPosition.X = TerminalState.InputMode && CursorPosition.Y == TerminalState.InputStartY
                    ? TerminalState.InputStartX : 0;
                ShowEffect();
                break;
            case Keys.End:
                CursorPosition.X = CharacterWidth - 1;
                ShowEffect();
                break;
            case Keys.Insert:
                DoInsert(_characterMap, CharacterMatrixDefinition.CharacterEmpty);
                DoInsert(_characterColorMap, _characterColorMap[CursorPosition.X, CursorPosition.Y]);
                ShowEffect();
                break;
            case Keys.Delete:
                DoDelete(_characterMap, CharacterMatrixDefinition.CharacterEmpty);
                DoDelete(_characterColorMap, _characterColorMap[CursorPosition.X, CursorPosition.Y]);
                ShowEffect();
                break;
            default:
                _keypressHandler.HandleKeyDown(e, TerminalState.InputMode, TerminalState.InputStartX, TerminalState.InputStartY, CursorPosition, ShowKeyboardActivity, AdvanceTextRow);
                break;
        }

        base.OnKeyDown(e);

        void ShowEffect()
        {
            _timer.Enabled = false;
            _cursorVisibleBlink = true;
            ShowKeyboardActivity();
            _timer.Enabled = true;
        }
    }

    /// <summary>Feeds text through the terminal's keyboard handlers on the UI thread.
    /// Line breaks press Enter; a final line without a line break remains editable.</summary>
    public void TypeText(string text)
    {
        if (text == null) throw new ArgumentNullException(nameof(text));

        for (var i = 0; i < text.Length; i++)
        {
            var character = text[i];
            if ((character == '{' || character == '}') && i + 1 < text.Length && text[i + 1] == character)
            {
                OnKeyPress(new KeyPressEventArgs(character));
                i++;
                continue;
            }

            if (character == '{')
            {
                var end = text.IndexOf('}', i + 1);

                if (end >= 0)
                {
                    var namedKey = text.Substring(i + 1, end - i - 1).ToUpperInvariant() switch
                    {
                        "ENTER" => Keys.Enter,
                        "TAB" => Keys.Tab,
                        "BACKSPACE" => Keys.Back,
                        "DELETE" => Keys.Delete,
                        "LEFT" => Keys.Left,
                        "RIGHT" => Keys.Right,
                        "UP" => Keys.Up,
                        "DOWN" => Keys.Down,
                        "HOME" => Keys.Home,
                        "END" => Keys.End,
                        "ESCAPE" => Keys.Escape,
                        _ => Keys.None
                    };

                    if (namedKey != Keys.None)
                    {
                        PressKey(namedKey);
                    }
                    else
                    {
                        for (var literal = i; literal <= end; literal++)
                            OnKeyPress(new KeyPressEventArgs(text[literal]));
                    }

                    i = end;
                    continue;
                }
            }

            var key = character switch
            {
                '\r' or '\n' => Keys.Enter,
                '\b' => Keys.Back,
                '\t' => Keys.Tab,
                '\u001b' => Keys.Escape,
                _ => Keys.None
            };

            if (character == '\r' && i + 1 < text.Length && text[i + 1] == '\n')
                i++;

            if (key == Keys.None)
            {
                OnKeyPress(new KeyPressEventArgs(character));
            }
            else
            {
                PressKey(key);
            }
        }

        void PressKey(Keys key)
        {
            OnKeyDown(new KeyEventArgs(key));
            OnKeyUp(new KeyEventArgs(key));
        }
    }

    protected override void OnKeyPress(KeyPressEventArgs e)
    {
        if (_keyboardPolling && !TerminalState.InputMode)
        {
            if (TerminalCodePage.Characters.IndexOf(e.KeyChar) >= 0)
                _pendingKeys.Enqueue(e.KeyChar);

            e.Handled = true;
            return;
        }

        _keypressHandler.HandleKeyPress(e, TypeCharacter);
        base.OnKeyPress(e);
    }

    internal void HandleEnter(bool shift)
    {
        var firstRow = CursorPosition.Y;
        var remainingRows = CharacterHeight - TextRenderLimit - 1;

        while (remainingRows > 0 && (!_automaticScroll || firstRow > TextRenderLimit))
        {
            if (TerminalState.InputMode && firstRow == TerminalState.InputStartY)
                break;

            var previousRow = firstRow == TextRenderLimit ? CharacterHeight - 1 : firstRow - 1;

            if (_terminations[previousRow])
                break;

            firstRow = previousRow;
            remainingRows--;
        }

        if (TerminalState.InputMode && _automaticScroll)
            firstRow = Math.Max(firstRow, TerminalState.InputStartY);

        var lastRow = CursorPosition.Y;

        while (remainingRows > 0 && !_terminations[lastRow] && (!_automaticScroll || lastRow < CharacterHeight - 1))
        {
            lastRow = NextTextRow(lastRow);
            remainingRows--;
        }

        var inputValue = new StringBuilder();

        for (var y = firstRow; !_automaticScroll || y <= lastRow; y = NextTextRow(y))
        {
            var start = TerminalState.InputMode && y == TerminalState.InputStartY
                ? TerminalState.InputStartX
                : 0;

            for (var x = start; x < CharacterWidth; x++)
            {
                var c = _characterMap[x, y];
                inputValue.Append(c == '\0' ? ' ' : c);
            }

            if (y == lastRow)
                break;
        }

        // Trim only the completed logical line, preserving spaces at wrap boundaries.
        var value = inputValue.ToString().Trim();
        var programLine = AddProgramLine(value, shift);
        var inputMode = TerminalState.InputMode;

        if (inputMode)
        {
            TerminalState.InputMode = false;
            _lastInput = value;
        }

        _terminations[lastRow] = true;
        CursorPosition.Set(0, lastRow);
        AdvanceTextRow();

        ShowKeyboardActivity();

        // Both completion callbacks observe the cursor on the next line.
        var eventArgs = new TypedLineEventArgs(value);

        if (inputMode)
            InputCompleted?.Invoke(this, eventArgs);
        else if (!programLine && !shift)
            TypedLine?.Invoke(this, eventArgs);
    }

    private void DoInsert<T>(T[,] map, T empty) // Accepts the terminations array just in case it is needed.
    {
        if (CursorPosition.X >= CharacterWidth - 1)
        {
            map[CursorPosition.X, CursorPosition.Y] = empty;
            return;
        }

        for (var x = CharacterWidth - 2; x >= CursorPosition.X; x--)
            map[x + 1, CursorPosition.Y] = map[x, CursorPosition.Y];

        map[CursorPosition.X, CursorPosition.Y] = empty;
    }

    private void DoDelete<T>(T[,] map, T empty) // Accepts the terminations array just in case it is needed.
    {
        if (CursorPosition.X >= CharacterWidth - 1)
        {
            map[CursorPosition.X, CursorPosition.Y] = empty;
            return;
        }

        for (var x = CursorPosition.X; x < CharacterWidth - 1; x++)
            map[x, CursorPosition.Y] = map[x + 1, CursorPosition.Y];

        map[CharacterWidth - 1, CursorPosition.Y] = empty;
    }

    public SetProgramLinesResult SetProgramLines(string? code)
    {
        var s = (code ?? "").Trim();

        if (string.IsNullOrWhiteSpace(s))
            return SetProgramLinesResult.CreateFail(0, 0, "No data provided.");

        var rows = s.Split("\r\n".ToCharArray());
        var trimmedRows = new List<string>();

        foreach (var row in rows)
        {
            var r = row.Replace("\r", "").Replace("\n", "").Trim();

            if (!string.IsNullOrWhiteSpace(r))
                trimmedRows.Add(r);
        }

        if (trimmedRows.Count <= 0)
            return SetProgramLinesResult.CreateFail(0, 0, "No data provided.");

        ProgramLines.Clear();

        for (var i = 0; i < trimmedRows.Count; i++)
        {
            if (!SetProgramLine(trimmedRows[i]))
                return SetProgramLinesResult.CreateFail(i, trimmedRows.Count, $@"Failed to add: {trimmedRows[i]}");
        }

        return SetProgramLinesResult.CreateSuccess(trimmedRows.Count, trimmedRows.Count);
    }

    public bool SetProgramLine(string row)
    {
        var match = Regex.Match(row, @"^([0-9]+)\s*(.*)$");

        if (match.Success)
        {

            if (!int.TryParse(match.Groups[1].Value, NumberStyles.Any, CultureInfo.InvariantCulture, out var lineNumber))
                return false;

            var line = new ProgramLine(row, lineNumber, match.Groups[2].Value.Trim());

            if (string.IsNullOrWhiteSpace(line.Code))
                ProgramLines.RemoveProgramLine(lineNumber);
            else
                ProgramLines.InsertProgramLine(line);

            return true;
        }

        return false;
    }

    public string? GetProgramLine(int lineNumber) =>
        ProgramLines.GetProgramLine(lineNumber);

    private bool AddProgramLine(string value, bool shift)
    {
        if (shift || TerminalState.InputMode || !AutoProgramManagement)
            return false;

        return SetProgramLine(value);
    }

    private int NextTextRow(int row) =>
        row == CharacterHeight - 1 ? TextRenderLimit : row + 1;

    private void AdvanceTextRow()
    {
        if (CursorPosition.CanMoveDown() || !_automaticScroll)
        {
            CursorPosition.Y = NextTextRow(CursorPosition.Y);
            return;
        }

        ShiftText(0, -1);

        if (!TerminalState.InputMode)
            return;

        TerminalState.InputStartY--;

        if (TerminalState.InputStartY >= TextRenderLimit)
            return;

        TerminalState.InputStartY = TextRenderLimit;
        TerminalState.InputStartX = 0;
    }

    internal void ScrollText(int mode)
    {
        if (mode < 2)
        {
            _automaticScroll = mode == 1;
            _pageRows = 0;

            if (_automaticScroll)
                _terminations[CharacterHeight - 1] = true;

            return;
        }

        var (dx, dy) = mode switch
        {
            2 => (0, -1),
            3 => (1, 0),
            4 => (0, 1),
            5 => (-1, 0),
            _ => throw new ArgumentOutOfRangeException(nameof(mode))
        };

        ShiftText(dx, dy);
        UpdateBitmap();
    }

    private void ShiftText(int dx, int dy)
    {
        var firstX = dx > 0 ? CharacterWidth - 1 : 0;
        var firstY = dy > 0 ? CharacterHeight - 1 : TextRenderLimit;
        var stepX = dx > 0 ? -1 : 1;
        var stepY = dy > 0 ? -1 : 1;

        for (var y = firstY; y >= TextRenderLimit && y < CharacterHeight; y += stepY)
        {
            var sourceY = y - dy;
            var hasSourceRow = sourceY >= TextRenderLimit && sourceY < CharacterHeight;

            if (dy != 0)
                _terminations[y] = !hasSourceRow || _terminations[sourceY];

            for (var x = firstX; x >= 0 && x < CharacterWidth; x += stepX)
            {
                var sourceX = x - dx;
                var hasSource = hasSourceRow && sourceX >= 0 && sourceX < CharacterWidth;
                _characterMap[x, y] = hasSource ? _characterMap[sourceX, sourceY] : CharacterMatrixDefinition.CharacterEmpty;
                _characterColorMap[x, y] = hasSource ? _characterColorMap[sourceX, sourceY] : CurrentCursorColor;
            }
        }

        if (dy != 0)
            _terminations[CharacterHeight - 1] = true;
    }

    public void BeginInput(string prompt, string defaultValue, byte promptColor, byte valueColor)
    {
        if (prompt.Length > CharacterWidth - 2)
            prompt = prompt.Substring(0, CharacterWidth - 2);

        ClearLine(_characterMap, CursorPosition.Y, CharacterMatrixDefinition.CharacterEmpty);
        ClearLine(_characterColorMap, CursorPosition.Y, CurrentCursorColor);
        _terminations[CursorPosition.Y] = true;

        if (CursorPosition.Y > TextRenderLimit)
            _terminations[CursorPosition.Y - 1] = true;
        else if (!_automaticScroll)
            _terminations[CharacterHeight - 1] = true;

        CurrentCursorColor = promptColor;
        Write(prompt);
        CurrentCursorColor = valueColor;
        TerminalState.InputStartX = prompt.Length;
        TerminalState.InputStartY = CursorPosition.Y;
        CursorPosition.X = TerminalState.InputStartX;
        TerminalState.InputMode = true;

        foreach (var c in defaultValue)
            TypeCharacter(c);

        UpdateBitmap();
        Invalidate();
    }

    private void ClearLine<T>(T[,] map, int y, T clear)
    {
        for (var x = 0; x < CharacterWidth; x++)
            map[x, y] = clear;
    }

    public void List(int? first = null, int? last = null)
    {
        var lines = ProgramLines.Where(line => (!first.HasValue || line.Key >= first.Value) &&
            (!last.HasValue || line.Key <= last.Value)).Select(line => line.Value.RawString).ToArray();

        BeginPagedOutput();

        try
        {
            foreach (var line in lines)
            {
                for (var offset = 0; offset < line.Length; offset += CharacterWidth)
                    WriteLine(line.Substring(offset, Math.Min(CharacterWidth, line.Length - offset)));

                Application.DoEvents();
            }
        }
        catch (OperationCanceledException)
        {
            EndPagedOutput();

            if (!QuitFlag)
                WriteLine("User interrupt.");
        }
        finally
        {
            EndPagedOutput();
        }

        Refresh();
    }

    public bool GetTerminator(int y)
    {
        if (y < 0 || y >= CharacterHeight)
            return false;

        return _terminations[y];
    }

    public void SetTerminator(int y, bool terminator)
    {
        if (y < 0 || y >= CharacterHeight)
            return;

        _terminations[y] = terminator;
    }

    public void Write(string text) =>
        Write(0, text);

    public void Write(int xStart, string text)
    {
        var y = CursorPosition.Y;

        for (var x = 0; x < text.Length; x++)
        {
            if (x + xStart >= CharacterWidth)
                break;

            _characterMap[x + xStart, y] = text[x];
            _characterColorMap[x + xStart, y] = CurrentCursorColor;
        }

        UpdateBitmap();
        Invalidate();
    }

    public void WriteLine(string text) =>
        WriteLine(text, true);

    public void WriteLine(string text, bool refresh)
    {
        var y = CursorPosition.Y;

        for (var x = 0; x < text.Length; x++)
        {
            if (x >= CharacterWidth)
                break;

            _characterMap[x, y] = text[x];
            _characterColorMap[x, y] = CurrentCursorColor;
        }

        CursorPosition.X = 0;
        _terminations[CursorPosition.Y] = true;
        AdvanceTextRow();
        CompleteOutputRow();

        if (!refresh)
            return;

        UpdateBitmap();
        Invalidate();
    }

    public void WriteLine(bool blankLineFirst, string text, bool refresh = true)
    {
        if (blankLineFirst)
            WriteLine("", false);

        WriteLine(text, refresh);
    }

    public string InputString(string prompt) =>
        InputString(prompt, "", CurrentCursorColor, CurrentCursorColor);

    public string InputString(string prompt, string defaultValue) =>
        InputString(prompt, defaultValue, CurrentCursorColor, CurrentCursorColor);

    public string InputString(string prompt, byte promptColor, byte valueColor) =>
        InputString(prompt, "", promptColor, valueColor);

    public string InputString(string prompt, string defaultValue, byte promptColor, byte valueColor)
    {
        var breakVersion = _inputBreakVersion;
        BeginInput(prompt, defaultValue, promptColor, valueColor);

        do
        {
            if (QuitFlag)
                return "";

            Thread.Yield();
            Thread.Sleep(2);
            Application.DoEvents();
        } while (TerminalState.InputMode && !QuitFlag && breakVersion == _inputBreakVersion);

        if (QuitFlag || breakVersion != _inputBreakVersion)
        {
            TerminalState.InputMode = false;
            return "";
        }

        return _lastInput;
    }

    public double InputDouble(string prompt) =>
        InputDouble(prompt, "", CurrentCursorColor, CurrentCursorColor);

    public double InputDouble(string prompt, string defaultValue) =>
        InputDouble(prompt, defaultValue, CurrentCursorColor, CurrentCursorColor);

    public double InputDouble(string prompt, byte promptColor, byte valueColor) =>
        InputDouble(prompt, "", promptColor, valueColor);

    public double InputDouble(string prompt, string defaultValue, byte promptColor, byte valueColor)
    {
        do
        {
            var breakVersion = _inputBreakVersion;
            var inputResult = InputString(prompt, defaultValue, promptColor, valueColor);

            if (QuitFlag || breakVersion != _inputBreakVersion)
                return 0;

            if (double.TryParse(inputResult, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
                return result;

            WriteLine("?Expected float, redo from start");
        } while (true);
    }

    public int InputInteger(string prompt, string defaultValue, byte promptColor, byte valueColor)
    {
        do
        {
            var breakVersion = _inputBreakVersion;
            var inputResult = InputString(prompt, defaultValue, promptColor, valueColor);

            if (QuitFlag || breakVersion != _inputBreakVersion)
                return 0;

            if (int.TryParse(inputResult, NumberStyles.Any, CultureInfo.InvariantCulture, out var result))
                return result;

            WriteLine("?Expected integer, redo from start");
        } while (true);
    }

    public string GetProgramAsString()
    {
        if (ProgramLines.Count <= 0)
            return "";

        var s = new StringBuilder();

        foreach (var line in ProgramLines)
        {
            s.AppendLine($"{line.Key} {line.Value.Code}");
        }

        return s.ToString();
    }

    public void New() =>
        ProgramLines.Clear();

    internal void CancelInput()
    {
        if (!TerminalState.InputMode)
            return;
        _inputBreakVersion++;
        TerminalState.InputMode = false;
        _lastInput = "";
    }

    public void Quit() =>
        QuitFlag = true;
}
