using UnityEngine.InputSystem;

namespace MudRider.Utilities
{
    /// <summary>
    /// Android's hardware/gesture back button arrives as the Escape key through the Input System.
    /// Screens poll this once per frame to close panels or pause.
    /// </summary>
    public static class BackInput
    {
        public static bool Pressed => Keyboard.current != null && Keyboard.current.escapeKey.wasPressedThisFrame;
    }
}
