using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

namespace VirtualDressingRoom
{
    /// <summary>
    /// Allows smooth horizontal drag rotation of the avatar in the 3D scene
    /// without blocking UI button interactions.
    /// </summary>
    public class SimpleAvatarTurntable : MonoBehaviour
    {
        [SerializeField] private float rotationSpeed = 0.35f;

        private bool _isDragging;

        private void Update()
        {
            Mouse mouse = Mouse.current;
            if (mouse == null) return;

            if (mouse.leftButton.wasPressedThisFrame)
            {
                bool overUI = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                _isDragging = !overUI;
            }
            else if (mouse.leftButton.wasReleasedThisFrame)
            {
                _isDragging = false;
            }

            if (_isDragging && mouse.leftButton.isPressed)
            {
                float deltaX = mouse.delta.ReadValue().x;
                if (Mathf.Abs(deltaX) > 0.01f)
                {
                    transform.Rotate(Vector3.up, -deltaX * rotationSpeed, Space.World);
                }
            }
        }
    }
}
