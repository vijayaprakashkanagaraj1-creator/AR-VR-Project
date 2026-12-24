using System;
using System.Collections.Generic;
using System.Threading;
using Cysharp.Threading.Tasks;
using Genies.Sdk;
using Genies.Sdk.Samples.Common;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.XR;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using XRInputDevice = UnityEngine.XR.InputDevice;

namespace DressingRoom
{
    /// <summary>
    /// Spawns and manages the male avatar on the center podium, handling outfit changes,
    /// incremental body size adjustments, podium grounding, and optional turntable rotation.
    /// </summary>
    public sealed class DressingRoomAvatarController : MonoBehaviour
    {
        [Header("Scene References")]
        [SerializeField] private Transform _avatarAnchor = null;
        [SerializeField] private Renderer _podiumSurfaceRenderer = null;
        [SerializeField] private RuntimeAnimatorController _animatorController = null;

        [Header("Avatar Placement & Interaction")]
        [SerializeField] private float _fallbackPodiumTopY = 0.42f;
        [SerializeField] private float _turntableSensitivity = 0.35f;
        [SerializeField] private float _vrTurntableSpeed = 95f;
        [SerializeField] private XRSimpleInteractable _podiumInteractable = null;

        private ManagedAvatar _avatar;
        private CancellationTokenSource _lifetimeCts;
        private bool _isBusy;
        private int _currentOutfitIndex;
        private int _currentSizeIndex;
        private int _outfitGeneration;
        private float _nextPaletteRetryTime;
        private readonly List<RendererMaterialTint> _cachedTints = new List<RendererMaterialTint>();
        private readonly List<Material> _sharedMaterialsBuffer = new List<Material>();
        private readonly List<int> _submeshTrianglesBuffer = new List<int>();
        private bool _isDragging;
        private Transform _vrDragInteractorTransform;
        private Vector3 _lastVrInteractorForward;

        private static readonly int BaseColorId = Shader.PropertyToID("_BaseColor");
        private static readonly int ColorId = Shader.PropertyToID("_Color");
        private static readonly int BaseMapId = Shader.PropertyToID("_BaseMap");
        private static readonly int SmoothnessId = Shader.PropertyToID("_Smoothness");

        private readonly struct RendererMaterialTint
        {
            public readonly Material Material;
            public readonly Color TargetColor;
            public readonly float Smoothness;

            public RendererMaterialTint(Material material, Color targetColor, float smoothness)
            {
                Material = material;
                TargetColor = targetColor;
                Smoothness = smoothness;
            }
        }

        public event Action StateChanged;

        public bool IsReady => _avatar != null && !_avatar.IsDisposed;
        public bool IsBusy => _isBusy;
        public int CurrentOutfitIndex => _currentOutfitIndex;
        public int OutfitCount => DressingRoomOutfitCatalog.Outfits.Length;
        public string CurrentOutfitName => DressingRoomOutfitCatalog.Outfits[_currentOutfitIndex].DisplayName;
        public int CurrentSizeIndex => _currentSizeIndex;
        public string CurrentSizeLabel => DressingRoomOutfitCatalog.Sizes[_currentSizeIndex].Label;

        public string NextSizeLabel
        {
            get
            {
                int nextIndex = (_currentSizeIndex + 1) % DressingRoomOutfitCatalog.Sizes.Length;
                return DressingRoomOutfitCatalog.Sizes[nextIndex].Label;
            }
        }

        private void Awake()
        {
            _lifetimeCts = new CancellationTokenSource();
            EnsureAnchorExists();

            if (_podiumInteractable != null)
            {
                _podiumInteractable.selectEntered.AddListener(OnPodiumSelectEntered);
                _podiumInteractable.selectExited.AddListener(OnPodiumSelectExited);
            }
        }

        private async void Start()
        {
            await InitializeAndSpawnAsync(_lifetimeCts.Token);
        }

        private void Update()
        {
            HandleTurntableDrag();
        }

        private void LateUpdate()
        {
            MaintainOutfitPalette();
        }

        private void OnDestroy()
        {
            if (_podiumInteractable != null)
            {
                _podiumInteractable.selectEntered.RemoveListener(OnPodiumSelectEntered);
                _podiumInteractable.selectExited.RemoveListener(OnPodiumSelectExited);
            }

            _lifetimeCts?.Cancel();
            _lifetimeCts?.Dispose();
            _lifetimeCts = null;

            if (_avatar != null)
            {
                _avatar.Dispose();
                _avatar = null;
            }
        }

        public void NextOutfit()
        {
            int nextIndex = (_currentOutfitIndex + 1) % DressingRoomOutfitCatalog.Outfits.Length;
            ChangeOutfitAsync(nextIndex).Forget();
        }

        public void PreviousOutfit()
        {
            int count = DressingRoomOutfitCatalog.Outfits.Length;
            int prevIndex = (_currentOutfitIndex - 1 + count) % count;
            ChangeOutfitAsync(prevIndex).Forget();
        }

        public void IncreaseSizeByOne()
        {
            if (_isBusy || !IsReady)
            {
                return;
            }

            _currentSizeIndex = (_currentSizeIndex + 1) % DressingRoomOutfitCatalog.Sizes.Length;
            ApplyCurrentSizeAndGroundAsync(_lifetimeCts.Token).Forget();
        }

        private async UniTask InitializeAndSpawnAsync(CancellationToken ct)
        {
            SetBusy(true);
            try
            {
                if (!AvatarSdk.IsLoggedIn)
                {
                    await GeniesDemoBridge.InitializeDemoModeAsync();
                }

                if (ct.IsCancellationRequested)
                {
                    return;
                }

                _avatar = await AvatarSdk.LoadAvatarAsync(new LoadAvatarOptions.Test
                {
                    AvatarName = "MaleDressingAvatar",
                    Parent = _avatarAnchor,
                    PlayerAnimationController = _animatorController,
                    // Keep ShowLoadingSilhouette = true to avoid a Genies SDK deadlock in
                    // NativeAvatarsFactory.WaitUntilLoadedAllTexturesAsync when ShowLoadingSilhouette is false.
                    ShowLoadingSilhouette = true,
                    TargetLods = new[] { AvatarLods.High },
                });

                if (ct.IsCancellationRequested || _avatar == null || _avatar.Root == null)
                {
                    Debug.LogError("[DressingRoom] Failed to load male avatar on podium.", this);
                    return;
                }

                await WaitForDefinitionReadyAsync(_avatar, 20f, ct);

                _outfitGeneration++;
                ConfigureSpawnedAvatar(_avatar);

                await ApplyCurrentSizeAndGroundAsync(ct);
                RefreshOutfitPalette();
                RegroundAfterStreamingAsync(_outfitGeneration, ct).Forget();
            }
            catch (OperationCanceledException)
            {
                // Expected on scene teardown.
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DressingRoom] Error initializing male avatar: {ex.Message}\n{ex.StackTrace}", this);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async UniTaskVoid ChangeOutfitAsync(int targetIndex)
        {
            if (_isBusy || !IsReady || targetIndex == _currentOutfitIndex)
            {
                return;
            }

            SetBusy(true);
            try
            {
                _outfitGeneration++;
                _cachedTints.Clear();
                _currentOutfitIndex = targetIndex;
                StateChanged?.Invoke();

                await ApplyOutfitLoadoutAsync(_currentOutfitIndex, _lifetimeCts.Token);
                await ApplyCurrentSizeAndGroundAsync(_lifetimeCts.Token);
                RefreshOutfitPalette();
                RegroundAfterStreamingAsync(_outfitGeneration, _lifetimeCts.Token).Forget();
            }
            catch (OperationCanceledException)
            {
                // Expected on scene teardown.
            }
            catch (Exception ex)
            {
                Debug.LogError($"[DressingRoom] Failed to switch outfit: {ex.Message}\n{ex.StackTrace}", this);
            }
            finally
            {
                SetBusy(false);
            }
        }

        private async UniTask ApplyOutfitLoadoutAsync(int outfitIndex, CancellationToken ct)
        {
            if (!IsReady)
            {
                return;
            }

            // First attempt fast in-place replacement via SetEquippedAssetsAsync at High LOD.
            var loadout = DressingRoomOutfitCatalog.BuildLoadoutRequests(outfitIndex, lod: "0");
            await _avatar.SetEquippedAssetsAsync(loadout);
            ct.ThrowIfCancellationRequested();

            // Verify at least the primary wearable switched; otherwise spawn from local AvatarProfile resource
            // which resolves live CDN pipeline versions cleanly in Demo Mode without requiring login.
            string expectedWearable = DressingRoomOutfitCatalog.Outfits[outfitIndex].Wearables[0].AssetId;
            string expectedShortId = StripAssetPrefix(expectedWearable);
            if (!_avatar.IsAssetEquipped(expectedWearable) && !_avatar.IsAssetEquipped(expectedShortId))
            {
                var nextAvatar = await AvatarSdk.LoadFromLocalGameObjectAsync(
                    $"MaleOutfit{outfitIndex}",
                    showLoadingSilhouette: true,
                    lodsLevels: new[] { AvatarLods.High },
                    cancellationToken: ct);

                ct.ThrowIfCancellationRequested();

                if (nextAvatar != null && nextAvatar.Root != null)
                {
                    await WaitForDefinitionReadyAsync(nextAvatar, 20f, ct);

                    var previousAvatar = _avatar;
                    _avatar = nextAvatar;
                    ConfigureSpawnedAvatar(_avatar);

                    if (previousAvatar != null && !previousAvatar.IsDisposed)
                    {
                        previousAvatar.Dispose();
                    }
                }
            }

            await _avatar.SetColorsAsync(DressingRoomOutfitCatalog.MaleColors);
            ct.ThrowIfCancellationRequested();
        }

        private void ConfigureSpawnedAvatar(ManagedAvatar avatar)
        {
            if (avatar == null || avatar.Root == null)
            {
                return;
            }

            avatar.Root.name = "MaleDressingAvatar";
            if (_avatarAnchor != null)
            {
                avatar.Root.transform.SetParent(_avatarAnchor, false);
            }
            avatar.Root.transform.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);

            if (_animatorController != null)
            {
                avatar.SetAnimatorController(_animatorController);
            }

            if (avatar.Animator != null)
            {
                avatar.Animator.SetBool("Grounded", true);
                avatar.Animator.SetFloat("Speed", 0f);
            }
        }

        private static async UniTask WaitForDefinitionReadyAsync(ManagedAvatar avatar, float timeoutSeconds, CancellationToken ct)
        {
            float elapsed = 0f;
            while (avatar != null && !avatar.IsDisposed && !avatar.IsLoadingComplete && elapsed < timeoutSeconds)
            {
                await UniTask.NextFrame(ct);
                elapsed += Time.unscaledDeltaTime;
            }
        }

        private async UniTaskVoid RegroundAfterStreamingAsync(int generation, CancellationToken ct)
        {
            float[] delaySeconds = { 0.4f, 0.8f, 1.5f };
            for (int i = 0; i < delaySeconds.Length; i++)
            {
                await UniTask.Delay(TimeSpan.FromSeconds(delaySeconds[i]), cancellationToken: ct);
                if (generation != _outfitGeneration)
                {
                    return;
                }

                SnapAvatarFeetToPodium();
                RefreshOutfitPalette();
            }
        }

        private void MaintainOutfitPalette()
        {
            if (!IsReady || _isBusy)
            {
                return;
            }

            var colorScheme = DressingRoomOutfitCatalog.Outfits[_currentOutfitIndex].ColorScheme;
            if (!colorScheme.OverrideColors)
            {
                return;
            }

            if (_cachedTints.Count == 0)
            {
                if (Time.unscaledTime >= _nextPaletteRetryTime)
                {
                    _nextPaletteRetryTime = Time.unscaledTime + 0.25f;
                    RefreshOutfitPalette();
                }

                return;
            }

            for (int i = 0; i < _cachedTints.Count; i++)
            {
                if (_cachedTints[i].Material == null)
                {
                    RefreshOutfitPalette();
                    return;
                }
            }

            for (int i = 0; i < _cachedTints.Count; i++)
            {
                if (NeedsRetint(_cachedTints[i]))
                {
                    ApplyMaterialTint(_cachedTints[i]);
                }
            }
        }

        /// <summary>
        /// Maps the active outfit's curated palette onto each URP/Lit clothing and footwear submesh
        /// while leaving skin, hair, eyebrows, and eyes untouched.
        /// </summary>
        private void RefreshOutfitPalette()
        {
            _cachedTints.Clear();

            if (!IsReady || _avatar.Root == null)
            {
                return;
            }

            var colorScheme = DressingRoomOutfitCatalog.Outfits[_currentOutfitIndex].ColorScheme;
            if (!colorScheme.OverrideColors)
            {
                return;
            }

            var renderers = _avatar.Root.GetComponentsInChildren<Renderer>(includeInactive: false);
            if (renderers == null || renderers.Length == 0)
            {
                return;
            }

            float avatarMinY = float.MaxValue;
            float avatarMaxY = float.MinValue;
            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer rend = renderers[r];
                if (rend == null || !rend.enabled)
                {
                    continue;
                }

                avatarMinY = Mathf.Min(avatarMinY, rend.bounds.min.y);
                avatarMaxY = Mathf.Max(avatarMaxY, rend.bounds.max.y);
            }

            if (avatarMinY >= avatarMaxY)
            {
                return;
            }

            for (int r = 0; r < renderers.Length; r++)
            {
                Renderer rend = renderers[r];
                if (rend == null || !rend.enabled)
                {
                    continue;
                }

                _sharedMaterialsBuffer.Clear();
                rend.GetSharedMaterials(_sharedMaterialsBuffer);
                if (_sharedMaterialsBuffer.Count == 0)
                {
                    continue;
                }

                MeshFilter mf = rend is SkinnedMeshRenderer ? null : rend.GetComponent<MeshFilter>();
                Mesh mesh = rend is SkinnedMeshRenderer smr
                    ? smr.sharedMesh
                    : (mf != null ? mf.sharedMesh : null);

                bool canReadSubmeshes = mesh != null && mesh.isReadable && mesh.bounds.size.y >= 0.85f;
                Vector3[] vertices = canReadSubmeshes ? mesh.vertices : null;
                float meshMinY = canReadSubmeshes ? mesh.bounds.min.y : 0f;
                float meshSpanY = canReadSubmeshes ? Mathf.Max(0.01f, mesh.bounds.size.y) : 1f;

                float rendererMinNorm = Mathf.InverseLerp(avatarMinY, avatarMaxY, rend.bounds.min.y);
                float rendererMaxNorm = Mathf.InverseLerp(avatarMinY, avatarMaxY, rend.bounds.max.y);
                float rendererCenterNorm = Mathf.InverseLerp(avatarMinY, avatarMaxY, rend.bounds.center.y);

                for (int subIdx = 0; subIdx < _sharedMaterialsBuffer.Count; subIdx++)
                {
                    Material mat = _sharedMaterialsBuffer[subIdx];
                    if (!IsTintableGarmentMaterial(mat))
                    {
                        continue;
                    }

                    float subMinNorm = rendererMinNorm;
                    float subMaxNorm = rendererMaxNorm;
                    float subCenterNorm = rendererCenterNorm;

                    if (canReadSubmeshes && vertices != null && subIdx < mesh.subMeshCount)
                    {
                        ComputeSubmeshHeightBand(
                            mesh, subIdx, vertices, meshMinY, meshSpanY,
                            ref subMinNorm, ref subMaxNorm, ref subCenterNorm);
                    }

                    if (!TryResolveSubmeshTint(
                        mat.name, subMinNorm, subMaxNorm, subCenterNorm, colorScheme,
                        out Color targetColor, out float targetSmoothness))
                    {
                        continue;
                    }

                    var tint = new RendererMaterialTint(mat, targetColor, targetSmoothness);
                    _cachedTints.Add(tint);
                    ApplyMaterialTint(tint);
                }
            }
        }

        private static bool IsTintableGarmentMaterial(Material mat)
        {
            if (mat == null || mat.shader == null)
            {
                return false;
            }

            // Skin, eyes, hair, eyebrows, and lashes use Shader Graphs/Mega*; garments & shoes use URP Lit.
            return string.Equals(mat.shader.name, "Universal Render Pipeline/Lit", StringComparison.OrdinalIgnoreCase);
        }

        private void ComputeSubmeshHeightBand(
            Mesh mesh,
            int subMeshIndex,
            Vector3[] vertices,
            float meshMinY,
            float meshSpanY,
            ref float minNorm,
            ref float maxNorm,
            ref float centerNorm)
        {
            _submeshTrianglesBuffer.Clear();
            mesh.GetTriangles(_submeshTrianglesBuffer, subMeshIndex);
            if (_submeshTrianglesBuffer.Count == 0)
            {
                return;
            }

            float localMin = float.MaxValue;
            float localMax = float.MinValue;
            double sum = 0.0;
            int count = 0;

            for (int i = 0; i < _submeshTrianglesBuffer.Count; i++)
            {
                int vertIdx = _submeshTrianglesBuffer[i];
                if (vertIdx < 0 || vertIdx >= vertices.Length)
                {
                    continue;
                }

                float y = vertices[vertIdx].y;
                if (y < localMin) localMin = y;
                if (y > localMax) localMax = y;
                sum += y;
                count++;
            }

            if (count == 0)
            {
                return;
            }

            minNorm = Mathf.Clamp01((localMin - meshMinY) / meshSpanY);
            maxNorm = Mathf.Clamp01((localMax - meshMinY) / meshSpanY);
            centerNorm = Mathf.Clamp01(((float)(sum / count) - meshMinY) / meshSpanY);
        }

        private static bool TryResolveSubmeshTint(
            string materialName,
            float minNorm,
            float maxNorm,
            float centerNorm,
            DressingRoomOutfitCatalog.OutfitColorScheme colorScheme,
            out Color targetColor,
            out float targetSmoothness)
        {
            string lowerName = string.IsNullOrEmpty(materialName) ? string.Empty : materialName.ToLowerInvariant();

            if (lowerName.Contains("shoe") || lowerName.Contains("boot") || lowerName.Contains("sneaker") || lowerName.Contains("ugg"))
            {
                targetColor = colorScheme.ShoeColor;
                targetSmoothness = colorScheme.ShoeSmoothness;
                return true;
            }

            if (lowerName.Contains("pant") || lowerName.Contains("short") || lowerName.Contains("jean") || lowerName.Contains("trouser"))
            {
                targetColor = colorScheme.BottomColor;
                targetSmoothness = 0.22f;
                return true;
            }

            if (lowerName.Contains("shirt") || lowerName.Contains("hoodie") || lowerName.Contains("jacket") || lowerName.Contains("polo"))
            {
                targetColor = colorScheme.TopColor;
                targetSmoothness = 0.22f;
                return true;
            }

            // Skip anything localized purely in the head/hair/face region.
            if (minNorm >= 0.76f || centerNorm >= 0.80f)
            {
                targetColor = default;
                targetSmoothness = 0.25f;
                return false;
            }

            if (maxNorm <= 0.22f || centerNorm <= 0.14f)
            {
                targetColor = colorScheme.ShoeColor;
                targetSmoothness = colorScheme.ShoeSmoothness;
                return true;
            }

            if (centerNorm < 0.50f && maxNorm < 0.62f)
            {
                targetColor = colorScheme.BottomColor;
                targetSmoothness = 0.22f;
                return true;
            }

            targetColor = colorScheme.TopColor;
            targetSmoothness = 0.22f;
            return true;
        }

        private static bool NeedsRetint(RendererMaterialTint tint)
        {
            Material mat = tint.Material;
            if (mat == null)
            {
                return false;
            }

            if (mat.HasProperty(BaseColorId) && mat.GetColor(BaseColorId) != tint.TargetColor)
            {
                return true;
            }

            if (mat.HasProperty(BaseMapId) && mat.GetTexture(BaseMapId) != null)
            {
                return true;
            }

            return false;
        }

        private static void ApplyMaterialTint(RendererMaterialTint tint)
        {
            Material mat = tint.Material;
            if (mat == null)
            {
                return;
            }

            if (mat.HasProperty(BaseMapId))
            {
                mat.SetTexture(BaseMapId, null);
            }

            if (mat.HasProperty(BaseColorId))
            {
                mat.SetColor(BaseColorId, tint.TargetColor);
            }

            if (mat.HasProperty(ColorId))
            {
                mat.SetColor(ColorId, tint.TargetColor);
            }

            if (mat.HasProperty(SmoothnessId))
            {
                mat.SetFloat(SmoothnessId, tint.Smoothness);
            }
        }

        private static string StripAssetPrefix(string assetId)
        {
            if (string.IsNullOrEmpty(assetId))
            {
                return string.Empty;
            }

            int slashIndex = assetId.LastIndexOf('/');
            return slashIndex >= 0 ? assetId.Substring(slashIndex + 1) : assetId;
        }

        private async UniTask ApplyCurrentSizeAndGroundAsync(CancellationToken ct)
        {
            if (!IsReady)
            {
                return;
            }

            var sizePreset = DressingRoomOutfitCatalog.Sizes[_currentSizeIndex];

            foreach (var kvp in sizePreset.BodyAttributes)
            {
                if (_avatar.IsBodyAttributeAvailable(kvp.Key))
                {
                    _avatar.SetBodyAttribute(kvp.Key, kvp.Value);
                }
            }

            if (_avatar.Root != null)
            {
                _avatar.Root.transform.localScale = Vector3.one * sizePreset.UniformScale;
            }

            StateChanged?.Invoke();

            // Wait one frame so SkinnedMeshRenderer bounds reflect updated outfit, proportions, and scale.
            await UniTask.NextFrame(ct);
            SnapAvatarFeetToPodium();
        }

        private void SnapAvatarFeetToPodium()
        {
            if (!IsReady || _avatar.Root == null)
            {
                return;
            }

            var renderers = _avatar.Root.GetComponentsInChildren<Renderer>(includeInactive: false);
            if (renderers == null || renderers.Length == 0)
            {
                return;
            }

            bool hasBounds = false;
            float minY = float.MaxValue;

            foreach (var r in renderers)
            {
                if (r == null || !r.enabled)
                {
                    continue;
                }

                minY = Mathf.Min(minY, r.bounds.min.y);
                hasBounds = true;
            }

            if (!hasBounds)
            {
                return;
            }

            float podiumTopY = _podiumSurfaceRenderer != null
                ? _podiumSurfaceRenderer.bounds.max.y
                : _fallbackPodiumTopY;

            float deltaY = podiumTopY - minY;
            Vector3 pos = _avatar.Root.transform.position;
            pos.y += deltaY;
            _avatar.Root.transform.position = pos;
        }

        private void OnPodiumSelectEntered(SelectEnterEventArgs args)
        {
            if (args?.interactorObject == null)
            {
                return;
            }

            _vrDragInteractorTransform = args.interactorObject.GetAttachTransform(args.interactableObject);
            if (_vrDragInteractorTransform != null)
            {
                _lastVrInteractorForward = _vrDragInteractorTransform.forward;
            }
        }

        private void OnPodiumSelectExited(SelectExitEventArgs args)
        {
            _vrDragInteractorTransform = null;
        }

        private void HandleTurntableDrag()
        {
            if (_avatarAnchor == null)
            {
                return;
            }

            // 1. VR ray-drag rotation when holding Trigger on the podium
            if (_vrDragInteractorTransform != null)
            {
                Vector3 currentForward = _vrDragInteractorTransform.forward;
                float angleDelta = Vector3.SignedAngle(
                    new Vector3(_lastVrInteractorForward.x, 0f, _lastVrInteractorForward.z),
                    new Vector3(currentForward.x, 0f, currentForward.z),
                    Vector3.up);
                _lastVrInteractorForward = currentForward;

                if (Mathf.Abs(angleDelta) > 0.01f)
                {
                    _avatarAnchor.Rotate(Vector3.up, -angleDelta * 3.0f, Space.World);
                }
            }

            // 2. VR controller face buttons (A/X = rotate left, B/Y = rotate right)
            float vrButtonTurn = 0f;
            if (IsButtonPressed(XRNode.RightHand, UnityEngine.XR.CommonUsages.primaryButton) ||
                IsButtonPressed(XRNode.LeftHand, UnityEngine.XR.CommonUsages.primaryButton))
            {
                vrButtonTurn -= 1f;
            }

            if (IsButtonPressed(XRNode.RightHand, UnityEngine.XR.CommonUsages.secondaryButton) ||
                IsButtonPressed(XRNode.LeftHand, UnityEngine.XR.CommonUsages.secondaryButton))
            {
                vrButtonTurn += 1f;
            }

            if (Mathf.Abs(vrButtonTurn) > 0.01f)
            {
                _avatarAnchor.Rotate(Vector3.up, vrButtonTurn * _vrTurntableSpeed * Time.deltaTime, Space.World);
            }

            // 3. Desktop Mouse drag fallback (for Editor Play testing without headset)
            if (Mouse.current == null)
            {
                return;
            }

            if (Mouse.current.leftButton.wasPressedThisFrame)
            {
                bool overUi = EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
                _isDragging = !overUi;
            }
            else if (Mouse.current.leftButton.wasReleasedThisFrame)
            {
                _isDragging = false;
            }

            if (_isDragging && Mouse.current.leftButton.isPressed)
            {
                float deltaX = Mouse.current.delta.ReadValue().x;
                if (Mathf.Abs(deltaX) > 0.01f)
                {
                    _avatarAnchor.Rotate(Vector3.up, -deltaX * _turntableSensitivity, Space.World);
                }
            }
        }

        private static bool IsButtonPressed(XRNode node, InputFeatureUsage<bool> usage)
        {
            XRInputDevice device = InputDevices.GetDeviceAtXRNode(node);
            return device.isValid && device.TryGetFeatureValue(usage, out bool pressed) && pressed;
        }

        private void EnsureAnchorExists()
        {
            if (_avatarAnchor != null)
            {
                return;
            }

            var anchorGo = new GameObject("PodiumAvatarAnchor");
            anchorGo.transform.SetPositionAndRotation(new Vector3(0f, _fallbackPodiumTopY, 0f), Quaternion.Euler(0f, 180f, 0f));
            _avatarAnchor = anchorGo.transform;
        }

        private void SetBusy(bool busy)
        {
            _isBusy = busy;
            StateChanged?.Invoke();
        }
    }
}
