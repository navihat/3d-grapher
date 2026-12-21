using UnityEngine;
#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
#endif

namespace Grapher.Tracking.Calibration
{
    public partial class RuntimeCalibrationOverlay
    {
        private void RegisterCornerTap()
        {
            var now = Time.unscaledTime;
            if (now - _firstTapTime > TapWindowSeconds)
            {
                _tapCount = 1;
                _firstTapTime = now;
            }
            else
            {
                _tapCount++;
                if (_tapCount >= RequiredTapCount)
                {
                    _tapCount = 0;
                    _firstTapTime = -10f;
                    ToggleVisibility();
                }
            }
        }

        private static bool IsToggleKeyPressed()
        {
#if ENABLE_INPUT_SYSTEM
            var keyboard = Keyboard.current;
            if (keyboard != null && keyboard.f9Key.wasPressedThisFrame)
            {
                return true;
            }
#endif
#if ENABLE_LEGACY_INPUT_MANAGER
            if (Input.GetKeyDown(KeyCode.F9))
            {
                return true;
            }
#endif
            return false;
        }

        private bool TryGetCornerTapThisFrame()
        {
            if (!TryGetPrimaryPressPositionThisFrame(out var screenPos))
            {
                return false;
            }

            var scale = Screen.dpi > 0 ? Mathf.Max(1f, Screen.dpi / 160f) : 1f;
            var cornerPx = HotspotBaseSizePx * scale;
            return IsInCornerHotspot(screenPos, Screen.width, Screen.height, cornerPx, _hotspotCorner);
        }

        private static bool TryGetPrimaryPressPositionThisFrame(out Vector2 screenPos)
        {
#if ENABLE_INPUT_SYSTEM
            var touchscreen = Touchscreen.current;
            if (touchscreen != null)
            {
                var touches = touchscreen.touches;
                for (var i = 0; i < touches.Count; i++)
                {
                    var touch = touches[i];
                    if (touch.press.wasPressedThisFrame)
                    {
                        screenPos = touch.position.ReadValue();
                        return true;
                    }
                }
            }

            var mouse = Mouse.current;
            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                screenPos = mouse.position.ReadValue();
                return true;
            }
#elif ENABLE_LEGACY_INPUT_MANAGER
            if (Input.touchCount > 0)
            {
                for (var i = 0; i < Input.touchCount; i++)
                {
                    var touch = Input.GetTouch(i);
                    if (touch.phase == TouchPhase.Began)
                    {
                        screenPos = touch.position;
                        return true;
                    }
                }
                screenPos = Vector2.zero;
                return false;
            }

            if (Input.GetMouseButtonDown(0))
            {
                screenPos = Input.mousePosition;
                return true;
            }
#endif
            screenPos = Vector2.zero;
            return false;
        }

        /// <summary>
        /// Kiểm tra tọa độ màn hình (gốc dưới-trái theo hệ tọa độ Unity Screen) có nằm trong vùng chạm của góc chỉ định hay không.
        /// </summary>
        public static bool IsInCornerHotspot(
            Vector2 screenPos,
            int screenWidth,
            int screenHeight,
            float cornerPx,
            HotspotCorner corner)
        {
            if (screenWidth <= 0 || screenHeight <= 0 || cornerPx <= 0f)
            {
                return false;
            }

            if (screenPos.x < 0f || screenPos.x > screenWidth || screenPos.y < 0f || screenPos.y > screenHeight)
            {
                return false;
            }

            switch (corner)
            {
                case HotspotCorner.TopLeft:
                    return screenPos.x <= cornerPx && screenPos.y >= screenHeight - cornerPx;
                case HotspotCorner.TopRight:
                    return screenPos.x >= screenWidth - cornerPx && screenPos.y >= screenHeight - cornerPx;
                case HotspotCorner.BottomLeft:
                    return screenPos.x <= cornerPx && screenPos.y <= cornerPx;
                case HotspotCorner.BottomRight:
                    return screenPos.x >= screenWidth - cornerPx && screenPos.y <= cornerPx;
                default:
                    return false;
            }
        }
    }
}
