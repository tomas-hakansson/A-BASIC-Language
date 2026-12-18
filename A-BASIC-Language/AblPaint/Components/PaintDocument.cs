#nullable enable
using System.Collections.Generic;
using System.Linq;

namespace AblPaint.Components;

public sealed class PaintDocument
{
    private readonly List<PicImage> _history = [];
    private int _position;
    private PicImage? _saved;
    public PicImage Image { get; private set; }
    public string? FileName { get; private set; }
    
    public bool CanUndo =>
        _position > 0;
    
    public bool CanRedo =>
        _position + 1 < _history.Count;
    
    public bool IsDirty =>
        _saved == null || Image.Width != _saved.Width || Image.Height != _saved.Height || !Image.Pixels.SequenceEqual(_saved.Pixels);

    public PaintDocument(PicImage image, string? fileName = null, bool unsaved = false)
    {
        Image = image;
        FileName = fileName;
        _history.Add(image.Clone());
        _saved = unsaved ? null : image.Clone();
    }

    public void Commit()
    {
        if (Image.Pixels.SequenceEqual(_history[_position].Pixels))
            return;

        _history.RemoveRange(_position + 1, _history.Count - _position - 1);
        _history.Add(Image.Clone()); _position++;

        if (_history.Count > 101)
        {
            _history.RemoveAt(0);
            _position--;
        }
    }

    public void Undo()
    {
        if (CanUndo)
            Image = _history[--_position].Clone();
    }

    public void Redo()
    {
        if (CanRedo)
            Image = _history[++_position].Clone();
    }

    public void MarkSaved(string fileName)
    {
        FileName = fileName;
        _saved = Image.Clone();
    }
}
