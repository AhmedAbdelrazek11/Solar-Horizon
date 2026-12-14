using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Central place for every player input, built on the Input System package.
/// Keyboard/mouse and gamepad bindings are defined in code so no asset wiring is needed.
/// </summary>
public static class GameInput
{
    public static InputAction Thrust { get; private set; }   // W/S, triggers
    public static InputAction Strafe { get; private set; }   // A/D, left stick X
    public static InputAction Lift { get; private set; }     // Space/Ctrl, bumpers
    public static InputAction Roll { get; private set; }     // Q/E, d-pad X
    public static InputAction Look { get; private set; }     // mouse delta, right stick
    public static InputAction Boost { get; private set; }    // Left Shift, left stick press
    public static InputAction Brake { get; private set; }    // X, B button
    public static InputAction Scan { get; private set; }     // F (hold), A button
    public static InputAction Info { get; private set; }     // I, Y button
    public static InputAction AutoAlign { get; private set; }// T (hold), right stick press
    public static InputAction Pause { get; private set; }    // Esc, Start
    public static InputAction ToggleOrbits { get; private set; } // O, Select
    public static InputAction ToggleHud { get; private set; }    // H

    static bool _created;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ResetStatics() { _created = false; }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void InitOnBoot() { EnsureCreated(); }

    public static void EnsureCreated()
    {
        if (_created) return;
        _created = true;

        Thrust = new InputAction("Thrust", InputActionType.Value);
        Thrust.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/s").With("Positive", "<Keyboard>/w");
        Thrust.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/downArrow").With("Positive", "<Keyboard>/upArrow");
        Thrust.AddCompositeBinding("1DAxis").With("Negative", "<Gamepad>/leftTrigger").With("Positive", "<Gamepad>/rightTrigger");

        Strafe = new InputAction("Strafe", InputActionType.Value);
        Strafe.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/a").With("Positive", "<Keyboard>/d");
        Strafe.AddBinding("<Gamepad>/leftStick/x");

        Lift = new InputAction("Lift", InputActionType.Value);
        Lift.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/leftCtrl").With("Positive", "<Keyboard>/space");
        Lift.AddCompositeBinding("1DAxis").With("Negative", "<Gamepad>/leftShoulder").With("Positive", "<Gamepad>/rightShoulder");

        Roll = new InputAction("Roll", InputActionType.Value);
        Roll.AddCompositeBinding("1DAxis").With("Negative", "<Keyboard>/e").With("Positive", "<Keyboard>/q");
        Roll.AddCompositeBinding("1DAxis").With("Negative", "<Gamepad>/dpad/right").With("Positive", "<Gamepad>/dpad/left");

        Look = new InputAction("Look", InputActionType.Value);
        Look.AddBinding("<Mouse>/delta").WithProcessor("scaleVector2(x=0.05,y=0.05)");
        Look.AddBinding("<Gamepad>/rightStick").WithProcessor("stickDeadzone,scaleVector2(x=1.2,y=1.2)");

        Boost = Button("Boost", "<Keyboard>/leftShift", "<Gamepad>/leftStickPress");
        Boost.AddBinding("<Keyboard>/rightShift");
        Brake = Button("Brake", "<Keyboard>/x", "<Gamepad>/buttonEast");
        Scan = Button("Scan", "<Keyboard>/f", "<Gamepad>/buttonSouth");
        Info = Button("Info", "<Keyboard>/i", "<Gamepad>/buttonNorth");
        AutoAlign = Button("AutoAlign", "<Keyboard>/t", "<Gamepad>/rightStickPress");
        Pause = Button("Pause", "<Keyboard>/escape", "<Gamepad>/start");
        ToggleOrbits = Button("ToggleOrbits", "<Keyboard>/o", "<Gamepad>/select");
        ToggleHud = Button("ToggleHud", "<Keyboard>/h", null);

        foreach (var a in new[] { Thrust, Strafe, Lift, Roll, Look, Boost, Brake, Scan, Info, AutoAlign, Pause, ToggleOrbits, ToggleHud })
            a.Enable();
    }

    static InputAction Button(string name, string kb, string pad)
    {
        var a = new InputAction(name, InputActionType.Button);
        a.AddBinding(kb);
        if (!string.IsNullOrEmpty(pad)) a.AddBinding(pad);
        return a;
    }

    public static float ReadAxis(InputAction a) { EnsureCreated(); return a != null ? a.ReadValue<float>() : 0f; }
    public static Vector2 ReadLook() { EnsureCreated(); return Look != null ? Look.ReadValue<Vector2>() : Vector2.zero; }
    public static bool Held(InputAction a) { EnsureCreated(); return a != null && a.IsPressed(); }
    public static bool Pressed(InputAction a) { EnsureCreated(); return a != null && a.WasPressedThisFrame(); }
}
