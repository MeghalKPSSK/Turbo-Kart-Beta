using UnityEngine; using UnityEngine.InputSystem; using UnityEngine.InputSystem.LowLevel;
namespace PMW
{
    /// Menus with a controller: the left stick or the cross moves the pointer, A presses, B goes back, Start opens and shuts them. It works the mouse and keyboard the menus already listen to, so every page has it.
    public class Pad : MonoBehaviour
    {
        bool down, back; Vector2 at; float run;
        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)] static void Begin() { if (!FindAnyObjectByType<Pad>()) DontDestroyOnLoad(new GameObject("Pad").AddComponent<Pad>().gameObject); }
        void Update()
        {
            var g = Gamepad.current; var m = Mouse.current; var k = Keyboard.current; if (g == null || m == null || k == null) return;
            if (back) { back = false; InputSystem.QueueStateEvent(k, new KeyboardState()); } if (Title.Open && !Menu.Open) return;
            if (!Menu.Open) { if (g.startButton.wasPressedThisFrame && !Intro.Playing && !Story.On) Escape(k); return; }
            if (g.startButton.wasPressedThisFrame || g.buttonEast.wasPressedThisFrame) { Escape(k); return; }
            var s = g.leftStick.ReadValue(); var d = g.dpad.ReadValue(); if (d.sqrMagnitude > s.sqrMagnitude) s = d; var l = s.magnitude; run = l > .2f ? Mathf.MoveTowards(run, 1, Time.unscaledDeltaTime * 2) : 0; at = m.position.ReadValue(); var press = g.buttonSouth.isPressed; if (l < .2f && press == down) return;
            at += s * (l < .2f ? 0 : Screen.height * Time.unscaledDeltaTime * (.35f + run * .75f)); at = new Vector2(Mathf.Clamp(at.x, 0, Screen.width - 1), Mathf.Clamp(at.y, 0, Screen.height - 1)); m.WarpCursorPosition(at); var q = new MouseState { position = at }; if (press) q = q.WithButton(MouseButton.Left); InputSystem.QueueStateEvent(m, q); down = press;
        }
        void Escape(Keyboard k) { InputSystem.QueueStateEvent(k, new KeyboardState(Key.Escape)); back = true; }
    }
}
