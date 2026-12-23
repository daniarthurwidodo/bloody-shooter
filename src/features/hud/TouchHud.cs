using BloodyShooter.Core;
using Godot;

namespace BloodyShooter.Features.Hud;

public partial class TouchHud : Control
{
    private const int NoTouch = -1;
    private const float LeftZoneRatio = 0.5f;
    private const float StickRadius = 90f;
    private const float KnobRadius = 36f;
    private const float JumpButtonRadius = 55f;
    private const float JumpButtonMargin = 110f;
    private const int ArcPointCount = 32;
    private const float OutlineWidth = 3f;

    private static readonly Color FillColor = new(1f, 1f, 1f, 0.15f);
    private static readonly Color PressedColor = new(1f, 1f, 1f, 0.35f);
    private static readonly Color OutlineColor = new(1f, 1f, 1f, 0.6f);

    [Signal] public delegate void LookDraggedEventHandler(Vector2 pixelDelta);

    [Export] public bool ShowOnDesktop { get; set; }

    private int _stickIndex = NoTouch;
    private int _lookIndex = NoTouch;
    private int _jumpIndex = NoTouch;
    private Vector2 _stickOrigin;
    private Vector2 _stickOffset;

    private Vector2 JumpButtonCenter => Size - new Vector2(JumpButtonMargin, JumpButtonMargin);

    public override void _Ready()
    {
        var isActive = Platform.IsMobile || ShowOnDesktop;
        Visible = isActive;
        SetProcessInput(isActive);
    }

    public override void _Input(InputEvent @event)
    {
        switch (@event)
        {
            case InputEventScreenTouch { Pressed: true } touch:
                StartTouch(touch.Index, touch.Position);
                break;
            case InputEventScreenTouch touch:
                EndTouch(touch.Index);
                break;
            case InputEventScreenDrag drag:
                MoveTouch(drag.Index, drag.Position, drag.Relative);
                break;
        }
    }

    public override void _Draw()
    {
        DrawOutlinedDisc(JumpButtonCenter, JumpButtonRadius, _jumpIndex != NoTouch ? PressedColor : FillColor);
        if (_stickIndex == NoTouch) return;
        DrawOutlinedDisc(_stickOrigin, StickRadius, FillColor);
        DrawCircle(_stickOrigin + _stickOffset * StickRadius, KnobRadius, PressedColor);
    }

    private void StartTouch(int index, Vector2 position)
    {
        if (position.DistanceTo(JumpButtonCenter) <= JumpButtonRadius) StartJump(index);
        else if (position.X < Size.X * LeftZoneRatio) StartStick(index, position);
        else if (_lookIndex == NoTouch) _lookIndex = index;
    }

    private void StartJump(int index)
    {
        if (_jumpIndex != NoTouch) return;
        _jumpIndex = index;
        Input.ActionPress(InputActions.Jump);
        QueueRedraw();
    }

    private void StartStick(int index, Vector2 position)
    {
        if (_stickIndex != NoTouch) return;
        _stickIndex = index;
        _stickOrigin = position;
        QueueRedraw();
    }

    private void EndTouch(int index)
    {
        if (index == _stickIndex) ReleaseStick();
        else if (index == _lookIndex) _lookIndex = NoTouch;
        else if (index == _jumpIndex) ReleaseJump();
        QueueRedraw();
    }

    private void ReleaseStick()
    {
        _stickIndex = NoTouch;
        SetStick(Vector2.Zero);
    }

    private void ReleaseJump()
    {
        _jumpIndex = NoTouch;
        Input.ActionRelease(InputActions.Jump);
    }

    private void MoveTouch(int index, Vector2 position, Vector2 relative)
    {
        if (index == _lookIndex) EmitSignal(SignalName.LookDragged, relative);
        if (index != _stickIndex) return;
        SetStick((position - _stickOrigin).LimitLength(StickRadius) / StickRadius);
        QueueRedraw();
    }

    private void SetStick(Vector2 offset)
    {
        _stickOffset = offset;
        SetAxisStrength(InputActions.MoveLeft, InputActions.MoveRight, offset.X);
        SetAxisStrength(InputActions.MoveForward, InputActions.MoveBack, offset.Y);
    }

    private static void SetAxisStrength(StringName negativeAction, StringName positiveAction, float value)
    {
        SetActionStrength(negativeAction, Mathf.Max(-value, 0f));
        SetActionStrength(positiveAction, Mathf.Max(value, 0f));
    }

    private static void SetActionStrength(StringName action, float strength)
    {
        if (strength <= 0f)
        {
            Input.ActionRelease(action);
            return;
        }
        Input.ActionPress(action, strength);
    }

    private void DrawOutlinedDisc(Vector2 center, float radius, Color fill)
    {
        DrawCircle(center, radius, fill);
        DrawArc(center, radius, 0f, Mathf.Tau, ArcPointCount, OutlineColor, OutlineWidth);
    }
}
