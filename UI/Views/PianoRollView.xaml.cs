using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Linq;
using ProDAW.UI.ViewModels;
using ProDAW.Core.Models;

// NOTE: this file implements a basic interactive piano roll for demo purposes.

namespace ProDAW.UI.Views;

public partial class PianoRollView : UserControl
{
    public PianoRollView()
    {
        InitializeComponent();
        Loaded += OnLoaded;
        DataContextChanged += (_, _) => RenderNotes();
    }

    private void OnLoaded(object sender, RoutedEventArgs e) => RenderNotes();

    private Rectangle? _selectedRect;
    private MidiNote? _selectedNote;
    private bool _isDragging;
    private bool _isResizing;
    private Point _dragStart;

    private void RenderNotes()
    {
        NoteCanvas.Children.Clear();

        var project = App.Services?.ProjectManager?.Current;
        if (project is null) return;
        // Determine selected pattern from DataContext if available
        PatternViewModel? selectedPattern = null;
        if (DataContext is MainViewModel mvm)
            selectedPattern = mvm.Patterns.FirstOrDefault();

        foreach (var pattern in project.Patterns)
        {
            var isSelectedPattern = selectedPattern is not null && pattern.Id == selectedPattern.Model.Id;
            foreach (var note in pattern.Notes)
            {
                var rect = new Rectangle
                {
                    Width = Math.Max(8, note.DurationBeats * 32),
                    Height = 10,
                    Fill = new SolidColorBrush(isSelectedPattern ? Color.FromRgb(74, 200, 120) : Color.FromRgb(74, 144, 217)),
                    RadiusX = 2,
                    RadiusY = 2,
                    Stroke = isSelectedPattern ? new SolidColorBrush(Colors.White) : null,
                    StrokeThickness = isSelectedPattern ? 1 : 0
                };
                Canvas.SetLeft(rect, note.StartBeat * 32);
                Canvas.SetTop(rect, (127 - note.Pitch) * 3);
                rect.Tag = (pattern, note);
                NoteCanvas.Children.Add(rect);
            }
        }
    }

    private void NoteCanvas_MouseLeftButtonDown(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        NoteCanvas.Focus();
        var pos = e.GetPosition(NoteCanvas);
        var hit = VisualTreeHelper.HitTest(NoteCanvas, pos)?.VisualHit;
        var project = App.Services?.ProjectManager?.Current;
        if (project is null) return;

        // If clicked on an existing rect, select it and start dragging/resizing
        if (hit is Rectangle r && r.Tag is ValueTuple<Pattern, MidiNote> tup)
        {
            _selectedRect = r;
            _selectedNote = tup.Item2;
            _dragStart = pos;
            var left = Canvas.GetLeft(r);
            var rightEdge = left + r.Width;
            // If clicked near right edge, start resizing
            if (Math.Abs(pos.X - rightEdge) < 6)
                _isResizing = true;
            else
                _isDragging = true;
            // snapshot for undo
            App.Services?.ProjectManager?.PushSnapshot();
            return;
        }

        // Otherwise add a note to selected pattern
        PatternViewModel? selectedPattern = null;
        if (DataContext is MainViewModel mvm)
            selectedPattern = mvm.Patterns.FirstOrDefault();

        var pattern = selectedPattern?.Model ?? project.Patterns.FirstOrDefault() ?? new Pattern { Name = "Pattern 1" };
        if (!project.Patterns.Contains(pattern)) project.Patterns.Add(pattern);

        var beat = pos.X / 32.0;
        var pitch = 127 - (int)(pos.Y / 3.0);
        App.Services?.ProjectManager?.PushSnapshot();
        var note = new MidiNote { StartBeat = beat, DurationBeats = 1, Pitch = Math.Clamp(pitch, 0, 127) };
        pattern.Notes.Add(note);
        RenderNotes();
    }

    private void NoteCanvas_MouseMove(object sender, System.Windows.Input.MouseEventArgs e)
    {
        if (!_isDragging && !_isResizing) return;
        var pos = e.GetPosition(NoteCanvas);
        if (_selectedRect is null || _selectedNote is null) return;
        if (_isDragging)
        {
            var dx = pos.X - _dragStart.X;
            var newLeft = Canvas.GetLeft(_selectedRect) + dx;
            Canvas.SetLeft(_selectedRect, Math.Max(0, newLeft));
            _selectedNote.StartBeat = Math.Max(0, Canvas.GetLeft(_selectedRect) / 32.0);
            _dragStart = pos;
        }
        else if (_isResizing)
        {
            var left = Canvas.GetLeft(_selectedRect);
            var newWidth = Math.Max(8, pos.X - left);
            _selectedRect.Width = newWidth;
            _selectedNote.DurationBeats = Math.Max(0.125, newWidth / 32.0);
        }
    }

    private void NoteCanvas_MouseLeftButtonUp(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        _isDragging = false;
        _isResizing = false;
        _selectedRect = null;
        _selectedNote = null;
    }

    private void NoteCanvas_KeyDown(object sender, System.Windows.Input.KeyEventArgs e)
    {
        // Delete selected note
        if (e.Key == System.Windows.Input.Key.Delete || e.Key == System.Windows.Input.Key.Back)
        {
            if (_selectedNote is not null)
            {
                App.Services?.ProjectManager?.PushSnapshot();
                var project = App.Services?.ProjectManager?.Current;
                if (project is null) return;
                foreach (var pattern in project.Patterns)
                {
                    if (pattern.Notes.Remove(_selectedNote)) break;
                }
                RenderNotes();
            }
        }
        // Quantize with Q
        if (e.Key == System.Windows.Input.Key.Q)
        {
            App.Services?.ProjectManager?.PushSnapshot();
            var project = App.Services?.ProjectManager?.Current;
            if (project is null) return;
            foreach (var pattern in project.Patterns)
            {
                foreach (var note in pattern.Notes)
                {
                    note.StartBeat = Math.Round(note.StartBeat * 4) / 4.0; // quantize to 16th
                }
            }
            RenderNotes();
        }
    }
}
