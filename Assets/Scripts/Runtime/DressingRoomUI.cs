using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit.UI;

namespace DressingRoom
{
    /// <summary>
    /// Binds the three side-panel buttons (Previous Outfit, Next Outfit, Increase Size +1)
    /// and status readouts to <see cref="DressingRoomAvatarController"/>.
    /// </summary>
    public sealed class DressingRoomUI : MonoBehaviour
    {
        [Header("Controller")]
        [SerializeField] private DressingRoomAvatarController _avatarController = null;

        [Header("Side Panel Buttons")]
        [SerializeField] private Button _previousOutfitButton = null;
        [SerializeField] private Button _nextOutfitButton = null;
        [SerializeField] private Button _increaseSizeButton = null;

        [Header("Labels")]
        [SerializeField] private TMP_Text _outfitStatusText = null;
        [SerializeField] private TMP_Text _sizeStatusText = null;
        [SerializeField] private TMP_Text _increaseSizeButtonLabel = null;
        [SerializeField] private TMP_Text _loadingStatusText = null;

        private void Awake()
        {
            EnsureCanvasRaycasterReady();
            EnsureInputModuleReady();
        }

        private void EnsureCanvasRaycasterReady()
        {
            Canvas canvas = GetComponent<Canvas>();
            if (canvas != null && canvas.renderMode == RenderMode.WorldSpace)
            {
                if (canvas.worldCamera == null)
                {
                    canvas.worldCamera = Camera.main;
                }

                if (!TryGetComponent<MouseFallbackGraphicRaycaster>(out _))
                {
                    var mouseRaycaster = gameObject.AddComponent<MouseFallbackGraphicRaycaster>();
                    mouseRaycaster.ignoreReversedGraphics = false;
                }
            }
        }

        private void OnEnable()
        {
            if (_previousOutfitButton != null)
            {
                _previousOutfitButton.onClick.AddListener(OnPreviousOutfitClicked);
            }

            if (_nextOutfitButton != null)
            {
                _nextOutfitButton.onClick.AddListener(OnNextOutfitClicked);
            }

            if (_increaseSizeButton != null)
            {
                _increaseSizeButton.onClick.AddListener(OnIncreaseSizeClicked);
            }

            if (_avatarController != null)
            {
                _avatarController.StateChanged += RefreshView;
            }

            RefreshView();
        }

        private void OnDisable()
        {
            if (_previousOutfitButton != null)
            {
                _previousOutfitButton.onClick.RemoveListener(OnPreviousOutfitClicked);
            }

            if (_nextOutfitButton != null)
            {
                _nextOutfitButton.onClick.RemoveListener(OnNextOutfitClicked);
            }

            if (_increaseSizeButton != null)
            {
                _increaseSizeButton.onClick.RemoveListener(OnIncreaseSizeClicked);
            }

            if (_avatarController != null)
            {
                _avatarController.StateChanged -= RefreshView;
            }
        }

        private void OnPreviousOutfitClicked()
        {
            _avatarController?.PreviousOutfit();
        }

        private void OnNextOutfitClicked()
        {
            _avatarController?.NextOutfit();
        }

        private void OnIncreaseSizeClicked()
        {
            _avatarController?.IncreaseSizeByOne();
        }

        private void RefreshView()
        {
            if (_avatarController == null)
            {
                return;
            }

            bool interactive = _avatarController.IsReady && !_avatarController.IsBusy;

            if (_previousOutfitButton != null)
            {
                _previousOutfitButton.interactable = interactive;
            }

            if (_nextOutfitButton != null)
            {
                _nextOutfitButton.interactable = interactive;
            }

            if (_increaseSizeButton != null)
            {
                _increaseSizeButton.interactable = interactive;
            }

            if (_outfitStatusText != null)
            {
                _outfitStatusText.text =
                    $"Outfit {_avatarController.CurrentOutfitIndex + 1}/{_avatarController.OutfitCount}: {_avatarController.CurrentOutfitName}";
            }

            if (_sizeStatusText != null)
            {
                _sizeStatusText.text = $"Current Size: {_avatarController.CurrentSizeLabel}";
            }

            if (_increaseSizeButtonLabel != null)
            {
                _increaseSizeButtonLabel.text =
                    $"Size +1 ({_avatarController.CurrentSizeLabel} -> {_avatarController.NextSizeLabel})";
            }

            if (_loadingStatusText != null)
            {
                if (!_avatarController.IsReady)
                {
                    _loadingStatusText.text = "Loading male avatar...";
                    _loadingStatusText.gameObject.SetActive(true);
                }
                else if (_avatarController.IsBusy)
                {
                    _loadingStatusText.text = "Updating outfit...";
                    _loadingStatusText.gameObject.SetActive(true);
                }
                else
                {
                    _loadingStatusText.text = "Point & Trigger UI  |  A/B or Drag rotates";
                    _loadingStatusText.gameObject.SetActive(true);
                }
            }
        }

        private static void EnsureInputModuleReady()
        {
            EventSystem eventSystem = EventSystem.current != null
                ? EventSystem.current
                : FindFirstObjectByType<EventSystem>();

            if (eventSystem == null)
            {
                var esGo = new GameObject("EventSystem");
                eventSystem = esGo.AddComponent<EventSystem>();
            }

            if (eventSystem.TryGetComponent<XRUIInputModule>(out var xrUiInputModule))
            {
                xrUiInputModule.enabled = true;
                xrUiInputModule.enableBuiltinActionsAsFallback = true;
                xrUiInputModule.enableXRInput = true;
                xrUiInputModule.enableMouseInput = true;
                xrUiInputModule.enableTouchInput = true;
                return;
            }

            if (!eventSystem.TryGetComponent<InputSystemUIInputModule>(out var inputModule))
            {
                xrUiInputModule = eventSystem.gameObject.AddComponent<XRUIInputModule>();
                xrUiInputModule.enableBuiltinActionsAsFallback = true;
                xrUiInputModule.enableXRInput = true;
                xrUiInputModule.enableMouseInput = true;
                xrUiInputModule.enableTouchInput = true;
                xrUiInputModule.enabled = true;
                return;
            }

            if (inputModule.actionsAsset == null || inputModule.point == null || inputModule.leftClick == null)
            {
                inputModule.AssignDefaultActions();
            }

            inputModule.enabled = true;
        }
    }
}
