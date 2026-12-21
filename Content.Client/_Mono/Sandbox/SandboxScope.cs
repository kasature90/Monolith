using System.Numerics;
using Content.Shared._Mono.Sandbox;
using Robust.Client.Graphics;
using Robust.Client.ResourceManagement;
using Robust.Client.UserInterface;
using Robust.Shared.Input;

namespace Content.Client._Mono.Sandbox;

public sealed class SandboxScope : Control
{
    public SandboxState? State;
    public Vector2? Aim;
    public List<Vector2> Route = new();
    public HashSet<NetEntity> Tracks = new();
    public HashSet<NetEntity> Selection = new();
    public event Action<Vector2>? Pick;
    public event Action<Vector2>? Hover;
    public event Action? Zoom;
    public float Radius { get; private set; } = 6000;
    private Vector2 _pan;
    private Vector2? _press;
    private Vector2 _start;
    private bool _dragging;
    private Font _font;
    private Color _background = Color.FromHex("#0b100f");
    private Color _grid = Color.FromHex("#283b34");
    private Color _own = Color.FromHex("#93e1ae");
    private Color _track = Color.FromHex("#b4cbd1");
    private Color _selected = Color.FromHex("#ffab67");

    public SandboxScope()
    {
        var cache = IoCManager.Resolve<IResourceCache>();
        _font = new VectorFont(cache.GetResource<FontResource>("/Fonts/NotoSans/NotoSans-Regular.ttf"), 10);
        MouseFilter = MouseFilterMode.Stop;
        RectClipContent = true;
    }

    private Vector2 Origin => State?.Origin ?? Vector2.Zero;
    private float Scale => MathF.Max(1, Math.Min(PixelSize.X, PixelSize.Y)) / (2 * Radius);
    private Vector2 Screen(Vector2 point) => PixelSize / 2f + (point - Origin - _pan) * new Vector2(Scale, -Scale);
    private Vector2 World(Vector2 point) => Origin + _pan + (point - PixelSize / 2f) / new Vector2(Scale, -Scale);

    public void Recenter() => _pan = Vector2.Zero;

    protected override void Draw(DrawingHandleScreen handle)
    {
        base.Draw(handle);
        handle.DrawRect(new UIBox2(Vector2.Zero, PixelSize), _background);
        if (State == null)
            return;
        var origin = Screen(Origin);
        handle.DrawLine(new Vector2(origin.X, 0), new Vector2(origin.X, PixelSize.Y), _grid);
        handle.DrawLine(new Vector2(0, origin.Y), new Vector2(PixelSize.X, origin.Y), _grid);
        for (var i = 1; i <= 4; i++)
            handle.DrawCircle(origin, Radius * Scale * i / 4f, _grid, false);
        handle.DrawCircle(origin, 4 * UIScale, _own);
        var previous = origin;
        for (var i = 0; i < Route.Count; i++)
        {
            var point = Screen(Route[i]);
            handle.DrawLine(previous, point, _own);
            handle.DrawCircle(point, 4 * UIScale, _own, false);
            handle.DrawString(_font, point + new Vector2(5, -4), (i + 1).ToString(), UIScale, _own);
            previous = point;
        }
        if (Aim is { } aim)
        {
            var point = Screen(aim);
            handle.DrawLine(previous, point, _selected);
            handle.DrawCircle(point, 8 * UIScale, _selected, false);
        }
        foreach (var contact in State.Tracks)
        {
            var point = Screen(contact.Position);
            if (!OnScreen(point))
                continue;
            var color = Tracks.Contains(contact.Id) ? _selected : _track;
            var d = new Vector2(3 * UIScale);
            handle.DrawRect(new UIBox2(point - d, point + d), color, contact.Locked);
            handle.DrawString(_font, point + new Vector2(6, -3), contact.Name ?? contact.Id.ToString(), UIScale, color);
        }
        foreach (var missile in State.Missiles)
        {
            var point = Screen(missile.Position);
            if (!OnScreen(point))
                continue;
            var color = Selection.Contains(missile.Id) ? Color.White : _own;
            handle.DrawCircle(point, 2.5f * UIScale, color);
            handle.DrawString(_font, point + new Vector2(4, 10), missile.Flight.ToString(), UIScale, color);
        }
    }

    private bool OnScreen(Vector2 point) => point.X >= 0 && point.Y >= 0 && point.X <= PixelSize.X && point.Y <= PixelSize.Y;

    protected override void KeyBindDown(GUIBoundKeyEventArgs args)
    {
        base.KeyBindDown(args);
        if (args.Handled || args.Function != EngineKeyFunctions.UIClick)
            return;
        _press = args.RelativePixelPosition;
        _start = _pan;
        _dragging = false;
        args.Handle();
    }

    protected override void KeyBindUp(GUIBoundKeyEventArgs args)
    {
        base.KeyBindUp(args);
        if (args.Function != EngineKeyFunctions.UIClick || _press == null)
            return;
        _press = null;
        if (!_dragging && OnScreen(args.RelativePixelPosition))
            Pick?.Invoke(World(args.RelativePixelPosition));
        args.Handle();
    }

    protected override void MouseMove(GUIMouseMoveEventArgs args)
    {
        base.MouseMove(args);
        var mouse = args.RelativePixelPosition;
        if (_press is { } start)
        {
            var delta = mouse - start;
            _dragging |= delta.LengthSquared() > 9f * UIScale * UIScale;
            if (_dragging)
                _pan = _start - delta / new Vector2(Scale, -Scale);
        }
        else
            Hover?.Invoke(World(mouse));
    }

    protected override void MouseWheel(GUIMouseWheelEventArgs args)
    {
        base.MouseWheel(args);
        if (State == null || _press != null || args.Delta.Y == 0)
            return;
        var point = World(args.RelativePixelPosition);
        Radius = Math.Clamp(Radius * (args.Delta.Y > 0 ? 0.8f : 1.25f), 100f, State.Range);
        _pan += point - World(args.RelativePixelPosition);
        Zoom?.Invoke();
        args.Handle();
    }
}
