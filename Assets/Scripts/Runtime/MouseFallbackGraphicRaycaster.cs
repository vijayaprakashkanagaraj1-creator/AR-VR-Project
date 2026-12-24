using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace DressingRoom
{
    /// <summary>
    /// Allows desktop mouse clicks on a World-Space VR Canvas without interfering with
    /// XR controller rays handled by <see cref="TrackedDeviceGraphicRaycaster"/>.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MouseFallbackGraphicRaycaster : GraphicRaycaster
    {
        public override Camera eventCamera
        {
            get
            {
                Camera cam = base.eventCamera;
                return cam != null ? cam : Camera.main;
            }
        }

        public override void Raycast(PointerEventData eventData, List<RaycastResult> resultAppendList)
        {
            if (eventData is TrackedDeviceEventData)
            {
                return;
            }

            base.Raycast(eventData, resultAppendList);
        }
    }
}
