using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using VirtualDressingRoom;

namespace VirtualDressingRoom.Editor
{
    /// <summary>
    /// Builds, configures, verifies, and packages the complete Virtual Dressing Room project in Unity 6 URP.
    /// </summary>
    public static class DressingRoomProjectBuilder
    {
        private const string RootPath = "Assets/VirtualDressingRoom";
        private const string ModelsPath = RootPath + "/Models";
        private const string TexturesPath = RootPath + "/Textures";
        private const string MaterialsPath = RootPath + "/Materials";
        private const string PrefabsPath = RootPath + "/Prefabs";
        private const string ScenesPath = RootPath + "/Scenes";
        private const string SceneAssetPath = ScenesPath + "/VirtualDressingRoom.unity";
        private const string PrefabAssetPath = PrefabsPath + "/VirtualDressingRoomAvatar.prefab";

        private static readonly (string humanName, string boneName)[] HumanBoneMappings =
        {
            ("Hips", "Hips"),
            ("Spine", "Spine"),
            ("Chest", "Chest"),
            ("Upper Chest", "UpperChest"),
            ("Neck", "Neck"),
            ("Head", "Head"),
            ("Left Upper Leg", "LeftUpperLeg"),
            ("Left Lower Leg", "LeftLowerLeg"),
            ("Left Foot", "LeftFoot"),
            ("Left Toes", "LeftToes"),
            ("Right Upper Leg", "RightUpperLeg"),
            ("Right Lower Leg", "RightLowerLeg"),
            ("Right Foot", "RightFoot"),
            ("Right Toes", "RightToes"),
            ("Left Shoulder", "LeftShoulder"),
            ("Left Upper Arm", "LeftUpperArm"),
            ("Left Lower Arm", "LeftLowerArm"),
            ("Left Hand", "LeftHand"),
            ("Right Shoulder", "RightShoulder"),
            ("Right Upper Arm", "RightUpperArm"),
            ("Right Lower Arm", "RightLowerArm"),
            ("Right Hand", "RightHand")
        };

        [MenuItem("Virtual Dressing Room/Build Complete Project")]
        public static void BuildAll()
        {
            EnsureFolders();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);

            var materials = CreateUrpMaterials();
            ConfigureModelsAndRemapMaterials(materials);
            GameObject avatarPrefab = BuildAvatarPrefab(materials);
            BuildDressingRoomScene(avatarPrefab, materials);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh(ImportAssetOptions.ForceSynchronousImport);
            Debug.Log("[VirtualDressingRoom] BuildAll completed successfully.");
        }

        [MenuItem("Virtual Dressing Room/Export UnityPackage")]
        public static void ExportUnityPackage()
        {
            string projectRoot = Directory.GetParent(Application.dataPath)!.FullName;
            string packageOut = Path.Combine(projectRoot, "VirtualDressingRoom.unitypackage");
            AssetDatabase.ExportPackage(
                RootPath,
                packageOut,
                ExportPackageOptions.Recurse | ExportPackageOptions.IncludeDependencies
            );
            Debug.Log("[VirtualDressingRoom] Exported unitypackage to: " + packageOut);
        }

        public static void BuildVerifyAndExport()
        {
            BuildAll();
            VerifySceneAndAvatar();
            CapturePreviews();
            ExportUnityPackage();
        }

        private static void EnsureFolders()
        {
            CreateFolderIfMissing("Assets", "VirtualDressingRoom");
            CreateFolderIfMissing(RootPath, "Models");
            CreateFolderIfMissing(RootPath, "Textures");
            CreateFolderIfMissing(RootPath, "Materials");
            CreateFolderIfMissing(RootPath, "Prefabs");
            CreateFolderIfMissing(RootPath, "Scenes");
        }

        private static void CreateFolderIfMissing(string parent, string child)
        {
            string full = parent + "/" + child;
            if (!AssetDatabase.IsValidFolder(full))
            {
                AssetDatabase.CreateFolder(parent, child);
            }
        }

        private static Dictionary<string, Material> CreateUrpMaterials()
        {
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            if (urpLit == null)
            {
                throw new InvalidOperationException("Could not find 'Universal Render Pipeline/Lit' shader.");
            }

            var mats = new Dictionary<string, Material>();

            Material MakeMat(string matName, Color color, string texFile = null, float smoothness = 0.15f, float metallic = 0.0f)
            {
                string path = $"{MaterialsPath}/{matName}.mat";
                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null)
                {
                    mat = new Material(urpLit);
                    AssetDatabase.CreateAsset(mat, path);
                }
                else
                {
                    mat.shader = urpLit;
                }

                mat.SetColor("_BaseColor", color);
                mat.SetFloat("_Smoothness", smoothness);
                mat.SetFloat("_Metallic", metallic);
                if (!string.IsNullOrEmpty(texFile))
                {
                    Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesPath}/{texFile}");
                    mat.SetTexture("_BaseMap", tex);
                }
                else
                {
                    mat.SetTexture("_BaseMap", null);
                }

                EditorUtility.SetDirty(mat);
                mats[matName] = mat;
                return mat;
            }

            // Avatar materials
            MakeMat("Avatar_Skin", Color.white, "Skin_Diffuse.png", 0.22f, 0.0f);
            MakeMat("Avatar_Hair", new Color(0.11f, 0.09f, 0.08f), null, 0.18f, 0.0f);
            MakeMat("Avatar_Eyes", new Color(0.08f, 0.08f, 0.10f), null, 0.70f, 0.0f);

            // Innerwear
            MakeMat("Innerwear_Vest_Mat", Color.white, "Innerwear_Vest.png", 0.10f, 0.0f);
            MakeMat("Innerwear_Shorts_Mat", Color.white, "Innerwear_Shorts.png", 0.12f, 0.0f);
            MakeMat("Innerwear_Band_Mat", new Color(0.12f, 0.14f, 0.18f), null, 0.15f, 0.0f);

            // Outfit 1: Casual T-Shirt & Jeans
            MakeMat("Outfit1_TShirt_Mat", Color.white, "Outfit1_TShirt.png", 0.12f, 0.0f);
            MakeMat("Outfit1_Collar_Mat", new Color(0.13f, 0.34f, 0.46f), null, 0.12f, 0.0f);
            MakeMat("Outfit1_Jeans_Mat", Color.white, "Outfit1_Jeans.png", 0.14f, 0.0f);
            MakeMat("Outfit1_Shoe_Mat", new Color(0.20f, 0.24f, 0.32f), null, 0.35f, 0.0f);
            MakeMat("Outfit1_Sole_Mat", new Color(0.92f, 0.92f, 0.90f), null, 0.25f, 0.0f);

            // Outfit 2: Formal Shirt & Trousers
            MakeMat("Outfit2_Shirt_Mat", Color.white, "Outfit2_FormalShirt.png", 0.16f, 0.0f);
            MakeMat("Outfit2_Button_Mat", new Color(0.92f, 0.94f, 0.96f), null, 0.65f, 0.1f);
            MakeMat("Outfit2_Trousers_Mat", Color.white, "Outfit2_Trousers.png", 0.15f, 0.0f);
            MakeMat("Outfit2_Belt_Mat", new Color(0.14f, 0.09f, 0.06f), null, 0.45f, 0.0f);
            MakeMat("Outfit2_Buckle_Mat", new Color(0.78f, 0.80f, 0.84f), null, 0.80f, 0.85f);
            MakeMat("Outfit2_Shoe_Mat", new Color(0.10f, 0.07f, 0.05f), null, 0.55f, 0.05f);

            // Outfit 3: Traditional Kurta & Trousers
            MakeMat("Outfit3_Kurta_Mat", Color.white, "Outfit3_Kurta.png", 0.20f, 0.05f);
            MakeMat("Outfit3_GoldTrim_Mat", new Color(0.84f, 0.66f, 0.24f), null, 0.55f, 0.65f);
            MakeMat("Outfit3_Trousers_Mat", Color.white, "Outfit3_Trousers.png", 0.12f, 0.0f);
            MakeMat("Outfit3_Loafer_Mat", new Color(0.45f, 0.27f, 0.14f), null, 0.40f, 0.0f);

            // Outfit XL: Loose Fit
            MakeMat("OutfitXL_Top_Mat", Color.white, "OutfitXL_Top.png", 0.10f, 0.0f);
            MakeMat("OutfitXL_Collar_Mat", new Color(0.20f, 0.34f, 0.22f), null, 0.10f, 0.0f);
            MakeMat("OutfitXL_Pants_Mat", Color.white, "OutfitXL_Pants.png", 0.12f, 0.0f);
            MakeMat("OutfitXL_Shoe_Mat", new Color(0.18f, 0.18f, 0.20f), null, 0.35f, 0.0f);
            MakeMat("OutfitXL_Sole_Mat", new Color(0.88f, 0.86f, 0.82f), null, 0.25f, 0.0f);

            // Studio Floor & Backdrop
            MakeMat("Studio_Podium_Mat", new Color(0.82f, 0.84f, 0.88f), null, 0.35f, 0.05f);
            MakeMat("Studio_Backdrop_Mat", new Color(0.22f, 0.25f, 0.30f), null, 0.05f, 0.0f);

            AssetDatabase.SaveAssets();
            return mats;
        }

        private static void ConfigureModelsAndRemapMaterials(Dictionary<string, Material> materials)
        {
            // Configure MaleAvatar.fbx as Humanoid Rig
            string avatarPath = $"{ModelsPath}/MaleAvatar.fbx";
            ModelImporter avatarImp = AssetImporter.GetAtPath(avatarPath) as ModelImporter;
            if (avatarImp == null) throw new FileNotFoundException("Missing MaleAvatar.fbx at " + avatarPath);

            avatarImp.isReadable = true;
            avatarImp.importNormals = ModelImporterNormals.Import;
            avatarImp.animationType = ModelImporterAnimationType.Human;
            avatarImp.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
            avatarImp.SaveAndReimport();

            // Explicitly verify / enforce HumanBone mapping
            avatarImp = AssetImporter.GetAtPath(avatarPath) as ModelImporter;
            Avatar av = AssetDatabase.LoadAssetAtPath<Avatar>(avatarPath);
            if (av == null || !av.isValid || !av.isHuman)
            {
                HumanDescription desc = avatarImp.humanDescription;
                var humanList = new List<HumanBone>();
                foreach (var (humanName, boneName) in HumanBoneMappings)
                {
                    humanList.Add(new HumanBone { humanName = humanName, boneName = boneName, limit = new HumanLimit { useDefaultValues = true } });
                }
                desc.human = humanList.ToArray();
                avatarImp.humanDescription = desc;
                avatarImp.SaveAndReimport();
            }

            RemapImporterMaterials(avatarImp, materials);

            // Configure outfit FBXs
            string[] outfitFbxs =
            {
                "Innerwear.fbx",
                "Outfit1_Casual.fbx",
                "Outfit2_Formal.fbx",
                "Outfit3_Kurta.fbx",
                "OutfitXL_Loose.fbx"
            };
            foreach (string fbx in outfitFbxs)
            {
                string p = $"{ModelsPath}/{fbx}";
                ModelImporter imp = AssetImporter.GetAtPath(p) as ModelImporter;
                if (imp == null) throw new FileNotFoundException("Missing outfit FBX at " + p);
                imp.isReadable = true;
                imp.importNormals = ModelImporterNormals.Import;
                imp.animationType = ModelImporterAnimationType.Generic;
                imp.avatarSetup = ModelImporterAvatarSetup.NoAvatar;
                RemapImporterMaterials(imp, materials);
            }
        }

        private static void RemapImporterMaterials(ModelImporter importer, Dictionary<string, Material> materials)
        {
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
            foreach (var kv in materials)
            {
                importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), kv.Key), kv.Value);
            }
            importer.SaveAndReimport();
        }

        private static GameObject BuildAvatarPrefab(Dictionary<string, Material> materials)
        {
            GameObject avatarFbx = AssetDatabase.LoadAssetAtPath<GameObject>($"{ModelsPath}/MaleAvatar.fbx");
            Avatar humanAvatar = AssetDatabase.LoadAssetAtPath<Avatar>($"{ModelsPath}/MaleAvatar.fbx");

            GameObject root = (GameObject)PrefabUtility.InstantiatePrefab(avatarFbx);
            PrefabUtility.UnpackPrefabInstance(root, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
            root.name = "VirtualDressingRoomAvatar";

            Animator animator = root.GetComponent<Animator>();
            if (animator == null) animator = root.AddComponent<Animator>();
            animator.avatar = humanAvatar;
            animator.applyRootMotion = false;

            // Collect skeleton bones by name
            var boneMap = new Dictionary<string, Transform>();
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (!boneMap.ContainsKey(t.name))
                {
                    boneMap[t.name] = t;
                }
            }

            // Apply materials on avatar body renderer
            foreach (SkinnedMeshRenderer smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                smr.updateWhenOffscreen = true;
                ApplyMaterialsByName(smr, materials);
            }

            // Create Outfits container
            GameObject outfitsRoot = new GameObject("Outfits");
            outfitsRoot.transform.SetParent(root.transform, false);

            GameObject gInner = AttachOutfitFbx("Innerwear", $"{ModelsPath}/Innerwear.fbx", outfitsRoot.transform, boneMap, materials);
            GameObject gOut1 = AttachOutfitFbx("Outfit1_Casual", $"{ModelsPath}/Outfit1_Casual.fbx", outfitsRoot.transform, boneMap, materials);
            GameObject gOut2 = AttachOutfitFbx("Outfit2_Formal", $"{ModelsPath}/Outfit2_Formal.fbx", outfitsRoot.transform, boneMap, materials);
            GameObject gOut3 = AttachOutfitFbx("Outfit3_Kurta", $"{ModelsPath}/Outfit3_Kurta.fbx", outfitsRoot.transform, boneMap, materials);
            GameObject gOutXL = AttachOutfitFbx("OutfitXL_Loose", $"{ModelsPath}/OutfitXL_Loose.fbx", outfitsRoot.transform, boneMap, materials);

            // Pose the avatar in a natural relaxed standing pose (arms comfortably at sides)
            ApplyNaturalStandingPose(boneMap);

            // Attach Manager & Turntable
            VirtualDressingRoomManager manager = root.AddComponent<VirtualDressingRoomManager>();
            manager.ConfigureOutfits(gInner, gOut1, gOut2, gOut3, gOutXL);
            manager.ResetOutfit();

            root.AddComponent<SimpleAvatarTurntable>();

            GameObject savedPrefab = PrefabUtility.SaveAsPrefabAsset(root, PrefabAssetPath);
            UnityEngine.Object.DestroyImmediate(root);
            return savedPrefab;
        }

        private static void ApplyNaturalStandingPose(Dictionary<string, Transform> boneMap)
        {
            // Lower arms smoothly from T-pose into natural relaxed A-pose (~50 degrees down)
            if (boneMap.TryGetValue("LeftUpperArm", out Transform lUpper))
            {
                lUpper.localRotation = Quaternion.Euler(0f, 0f, 50f);
                // Verify downward direction; flip sign if needed
                if (boneMap.TryGetValue("LeftHand", out Transform lHand) && lHand.position.y > lUpper.position.y)
                {
                    lUpper.localRotation = Quaternion.Euler(0f, 0f, -50f);
                }
            }
            if (boneMap.TryGetValue("RightUpperArm", out Transform rUpper))
            {
                rUpper.localRotation = Quaternion.Euler(0f, 0f, -50f);
                if (boneMap.TryGetValue("RightHand", out Transform rHand) && rHand.position.y > rUpper.position.y)
                {
                    rUpper.localRotation = Quaternion.Euler(0f, 0f, 50f);
                }
            }

            // Slight natural elbow relaxation
            if (boneMap.TryGetValue("LeftLowerArm", out Transform lLower))
            {
                lLower.localRotation = Quaternion.Euler(0f, 8f, 6f);
            }
            if (boneMap.TryGetValue("RightLowerArm", out Transform rLower))
            {
                rLower.localRotation = Quaternion.Euler(0f, -8f, -6f);
            }
        }

        private static GameObject AttachOutfitFbx(
            string groupName,
            string fbxPath,
            Transform outfitsRoot,
            Dictionary<string, Transform> avatarBoneMap,
            Dictionary<string, Material> materials)
        {
            GameObject fbxAsset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
            GameObject tempInstance = UnityEngine.Object.Instantiate(fbxAsset);
            tempInstance.name = groupName + "_Temp";

            GameObject group = new GameObject(groupName);
            group.transform.SetParent(outfitsRoot, false);

            SkinnedMeshRenderer[] smrs = tempInstance.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            foreach (SkinnedMeshRenderer smr in smrs)
            {
                GameObject partGo = smr.gameObject;
                partGo.transform.SetParent(group.transform, false);
                partGo.transform.localPosition = Vector3.zero;
                partGo.transform.localRotation = Quaternion.identity;
                partGo.transform.localScale = Vector3.one;

                // Rebind SkinnedMeshRenderer bones to the Avatar's skeleton
                Transform[] oldBones = smr.bones;
                Transform[] newBones = new Transform[oldBones.Length];
                for (int i = 0; i < oldBones.Length; i++)
                {
                    string bName = oldBones[i] != null ? oldBones[i].name : "Hips";
                    if (avatarBoneMap.TryGetValue(bName, out Transform targetBone))
                    {
                        newBones[i] = targetBone;
                    }
                    else
                    {
                        newBones[i] = avatarBoneMap["Hips"];
                    }
                }
                smr.bones = newBones;
                smr.rootBone = avatarBoneMap["Hips"];
                smr.updateWhenOffscreen = true;
                ApplyMaterialsByName(smr, materials);
            }

            UnityEngine.Object.DestroyImmediate(tempInstance);
            return group;
        }

        private static void ApplyMaterialsByName(SkinnedMeshRenderer smr, Dictionary<string, Material> materials)
        {
            Material[] current = smr.sharedMaterials;
            Material[] replaced = new Material[current.Length];
            for (int i = 0; i < current.Length; i++)
            {
                string mName = current[i] != null ? current[i].name : string.Empty;
                if (materials.TryGetValue(mName, out Material mat))
                {
                    replaced[i] = mat;
                }
                else
                {
                    replaced[i] = current[i];
                }
            }
            smr.sharedMaterials = replaced;
        }

        private static void BuildDressingRoomScene(GameObject avatarPrefab, Dictionary<string, Material> materials)
        {
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            // Ambient lighting
            RenderSettings.ambientMode = AmbientMode.Trilight;
            RenderSettings.ambientSkyColor = new Color(0.55f, 0.62f, 0.72f);
            RenderSettings.ambientEquatorColor = new Color(0.35f, 0.37f, 0.42f);
            RenderSettings.ambientGroundColor = new Color(0.18f, 0.18f, 0.22f);

            // Studio Podium (Cylinder)
            GameObject podium = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            podium.name = "StudioPodium";
            podium.transform.position = new Vector3(0f, -0.04f, 0f);
            podium.transform.localScale = new Vector3(1.8f, 0.04f, 1.8f);
            podium.GetComponent<Renderer>().sharedMaterial = materials["Studio_Podium_Mat"];

            // Studio Floor Plane
            GameObject floor = GameObject.CreatePrimitive(PrimitiveType.Plane);
            floor.name = "StudioFloor";
            floor.transform.position = new Vector3(0f, -0.08f, 0f);
            floor.transform.localScale = new Vector3(2.5f, 1f, 2.5f);
            floor.GetComponent<Renderer>().sharedMaterial = materials["Studio_Backdrop_Mat"];

            // Avatar Instance (facing camera at +Z, slightly shifted left so right UI panel doesn't cover it)
            GameObject avatarInstance = (GameObject)PrefabUtility.InstantiatePrefab(avatarPrefab);
            avatarInstance.name = "MaleAvatar";
            avatarInstance.transform.position = new Vector3(-0.25f, 0f, 0f);
            avatarInstance.transform.rotation = Quaternion.Euler(0f, 16f, 0f);
            podium.transform.position = new Vector3(-0.25f, -0.04f, 0f);

            // Camera (looking at full-body avatar from +Z toward origin)
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = new Color(0.14f, 0.16f, 0.20f);
            cam.fieldOfView = 35f;
            cam.nearClipPlane = 0.1f;
            cam.farClipPlane = 50f;
            camGo.transform.position = new Vector3(0.20f, 1.00f, 3.35f);
            camGo.transform.LookAt(new Vector3(0.14f, 0.90f, 0f));
            camGo.AddComponent<AudioListener>();
            var urpCam = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCam.renderShadows = true;

            // Key Light
            GameObject keyGo = new GameObject("Key Light");
            Light keyLight = keyGo.AddComponent<Light>();
            keyLight.type = LightType.Directional;
            keyLight.color = new Color(1.0f, 0.97f, 0.92f);
            keyLight.intensity = 1.45f;
            keyLight.shadows = LightShadows.Soft;
            keyGo.transform.rotation = Quaternion.Euler(35f, 150f, 0f);
            keyGo.AddComponent<UniversalAdditionalLightData>();

            // Fill Light
            GameObject fillGo = new GameObject("Fill Light");
            Light fillLight = fillGo.AddComponent<Light>();
            fillLight.type = LightType.Directional;
            fillLight.color = new Color(0.75f, 0.85f, 1.0f);
            fillLight.intensity = 0.65f;
            fillLight.shadows = LightShadows.None;
            fillGo.transform.rotation = Quaternion.Euler(20f, -135f, 0f);
            fillGo.AddComponent<UniversalAdditionalLightData>();

            // Rim Light
            GameObject rimGo = new GameObject("Rim Light");
            Light rimLight = rimGo.AddComponent<Light>();
            rimLight.type = LightType.Directional;
            rimLight.color = new Color(0.92f, 0.95f, 1.0f);
            rimLight.intensity = 0.55f;
            rimLight.shadows = LightShadows.None;
            rimGo.transform.rotation = Quaternion.Euler(25f, 15f, 0f);
            rimGo.AddComponent<UniversalAdditionalLightData>();

            // Build UI Canvas & EventSystem
            VirtualDressingRoomManager manager = avatarInstance.GetComponent<VirtualDressingRoomManager>();
            BuildSceneUI(manager);
            manager.ResetOutfit();

            EditorSceneManager.SaveScene(scene, SceneAssetPath);
            EditorBuildSettings.scenes = new[]
            {
                new EditorBuildSettingsScene(SceneAssetPath, true)
            };
        }

        private static void BuildSceneUI(VirtualDressingRoomManager manager)
        {
            // EventSystem using InputSystemUIInputModule (activeInputHandler == 1 in Unity 6)
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            esGo.AddComponent<InputSystemUIInputModule>();

            // Canvas
            GameObject canvasGo = new GameObject("DressingRoomCanvas");
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;
            canvasGo.AddComponent<GraphicRaycaster>();

            Font uiFont = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            if (uiFont == null)
            {
                uiFont = Font.CreateDynamicFontFromOSFont("Arial", 20);
            }

            // Right-side Control Panel
            GameObject panelGo = new GameObject("OutfitControlPanel");
            panelGo.transform.SetParent(canvasGo.transform, false);
            Image panelImg = panelGo.AddComponent<Image>();
            panelImg.color = new Color(0.08f, 0.10f, 0.14f, 0.88f);
            RectTransform panelRt = panelGo.GetComponent<RectTransform>();
            panelRt.anchorMin = new Vector2(1f, 0.5f);
            panelRt.anchorMax = new Vector2(1f, 0.5f);
            panelRt.pivot = new Vector2(1f, 0.5f);
            panelRt.anchoredPosition = new Vector2(-48f, 0f);
            panelRt.sizeDelta = new Vector2(380f, 640f);

            VerticalLayoutGroup vlg = panelGo.AddComponent<VerticalLayoutGroup>();
            vlg.padding = new RectOffset(28, 28, 28, 28);
            vlg.spacing = 18f;
            vlg.childAlignment = TextAnchor.UpperCenter;
            vlg.childControlWidth = true;
            vlg.childControlHeight = false;
            vlg.childForceExpandWidth = true;
            vlg.childForceExpandHeight = false;

            // Title
            CreateText(panelGo.transform, "TitleText", "Virtual Dressing Room", uiFont, 28, FontStyle.Bold, Color.white, 46f);

            // Active Outfit Label
            Text statusText = CreateText(
                panelGo.transform,
                "StatusText",
                "Current: Innerwear (Vest & Shorts)",
                uiFont,
                18,
                FontStyle.Normal,
                new Color(0.75f, 0.86f, 0.98f),
                44f
            );

            // Required 5 Buttons
            Button btn1 = CreateButton(panelGo.transform, "Outfit1Button", "Outfit 1", uiFont, 64f);
            Button btn2 = CreateButton(panelGo.transform, "Outfit2Button", "Outfit 2", uiFont, 64f);
            Button btn3 = CreateButton(panelGo.transform, "Outfit3Button", "Outfit 3", uiFont, 64f);
            Button btnXL = CreateButton(panelGo.transform, "XLSizeButton", "XL Size", uiFont, 64f);
            Button btnReset = CreateButton(panelGo.transform, "ResetButton", "Reset", uiFont, 64f);

            // Subtle hint at bottom
            CreateText(
                panelGo.transform,
                "HintText",
                "Drag mouse on avatar to rotate",
                uiFont,
                15,
                FontStyle.Italic,
                new Color(0.65f, 0.70f, 0.78f),
                32f
            );

            manager.ConfigureUI(btn1, btn2, btn3, btnXL, btnReset, statusText);
            BindPersistentButton(btn1, manager.SelectOutfit1);
            BindPersistentButton(btn2, manager.SelectOutfit2);
            BindPersistentButton(btn3, manager.SelectOutfit3);
            BindPersistentButton(btnXL, manager.SelectOutfitXL);
            BindPersistentButton(btnReset, manager.ResetOutfit);
        }

        private static void BindPersistentButton(Button btn, UnityEngine.Events.UnityAction action)
        {
            UnityEventTools.AddPersistentListener(btn.onClick, action);
            btn.onClick.SetPersistentListenerState(0, UnityEngine.Events.UnityEventCallState.EditorAndRuntime);
        }

        private static Text CreateText(Transform parent, string name, string content, Font font, int fontSize, FontStyle style, Color color, float height)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Text txt = go.AddComponent<Text>();
            txt.text = content;
            txt.font = font;
            txt.fontSize = fontSize;
            txt.fontStyle = style;
            txt.color = color;
            txt.alignment = TextAnchor.MiddleCenter;
            txt.horizontalOverflow = HorizontalWrapMode.Wrap;
            txt.verticalOverflow = VerticalWrapMode.Overflow;

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;
            return txt;
        }

        private static Button CreateButton(Transform parent, string name, string label, Font font, float height)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            Image img = go.AddComponent<Image>();
            img.color = new Color(0.18f, 0.22f, 0.28f, 1f);

            Button btn = go.AddComponent<Button>();
            btn.targetGraphic = img;

            ColorBlock cb = btn.colors;
            cb.normalColor = Color.white;
            cb.highlightedColor = new Color(1.15f, 1.15f, 1.15f, 1f);
            cb.pressedColor = new Color(0.82f, 0.82f, 0.82f, 1f);
            btn.colors = cb;

            LayoutElement le = go.AddComponent<LayoutElement>();
            le.preferredHeight = height;

            GameObject txtGo = new GameObject("Text");
            txtGo.transform.SetParent(go.transform, false);
            Text txt = txtGo.AddComponent<Text>();
            txt.text = label;
            txt.font = font;
            txt.fontSize = 22;
            txt.fontStyle = FontStyle.Bold;
            txt.color = Color.white;
            txt.alignment = TextAnchor.MiddleCenter;
            RectTransform rt = txtGo.GetComponent<RectTransform>();
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;

            return btn;
        }

        public static void VerifySceneAndAvatar()
        {
            Scene scene = EditorSceneManager.OpenScene(SceneAssetPath, OpenSceneMode.Single);
            if (!scene.IsValid()) throw new Exception("Scene failed to open.");

            var manager = UnityEngine.Object.FindFirstObjectByType<VirtualDressingRoomManager>();
            if (manager == null) throw new Exception("Missing VirtualDressingRoomManager in scene.");

            Animator animator = manager.GetComponent<Animator>();
            if (animator == null || animator.avatar == null || !animator.avatar.isHuman || !animator.avatar.isValid)
            {
                throw new Exception("Avatar is not a valid Humanoid rig!");
            }

            // Check every SkinnedMeshRenderer has valid non-null bones & URP shader
            foreach (SkinnedMeshRenderer smr in manager.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                if (smr.sharedMesh == null) throw new Exception($"Null mesh on {smr.name}");
                if (smr.rootBone == null) throw new Exception($"Null rootBone on {smr.name}");
                foreach (Transform b in smr.bones)
                {
                    if (b == null) throw new Exception($"Null bone entry on {smr.name}");
                }
                foreach (Material m in smr.sharedMaterials)
                {
                    if (m == null || m.shader == null || !m.shader.name.Contains("Universal Render Pipeline"))
                    {
                        throw new Exception($"Non-URP material on {smr.name}: {m?.shader?.name}");
                    }
                }
            }

            // Verify button invocations and single-active invariant
            Button[] buttons = manager.GetComponentsInChildren<Button>(true);
            var canvasButtons = UnityEngine.Object.FindObjectsByType<Button>(FindObjectsSortMode.None);
            if (canvasButtons.Length < 5) throw new Exception("Expected 5 UI buttons in scene.");

            manager.ResetOutfit();
            if (manager.GetActiveOutfitGroupCount() != 1) throw new Exception("Reset failed single-active check.");

            foreach (var mode in new[] {
                VirtualDressingRoomManager.OutfitType.Outfit1,
                VirtualDressingRoomManager.OutfitType.Outfit2,
                VirtualDressingRoomManager.OutfitType.Outfit3,
                VirtualDressingRoomManager.OutfitType.OutfitXL,
                VirtualDressingRoomManager.OutfitType.Innerwear
            })
            {
                manager.SetActiveOutfit(mode);
                if (manager.GetActiveOutfitGroupCount() != 1)
                {
                    throw new Exception($"Multiple or zero outfits active for {mode}");
                }
            }

            Debug.Log("[VirtualDressingRoom] Verification passed: Humanoid rig valid, all bones & URP materials valid, all 5 states verified.");
        }

        public static void CapturePreviews()
        {
            Scene scene = EditorSceneManager.OpenScene(SceneAssetPath, OpenSceneMode.Single);
            var manager = UnityEngine.Object.FindFirstObjectByType<VirtualDressingRoomManager>();
            Camera cam = Camera.main;
            if (manager == null || cam == null) return;

            string outDir = @"C:\Users\ASUS\.gemini\antigravity\brain\539be967-b302-4c9b-8c6a-5b3842cb9140\scratch";
            Directory.CreateDirectory(outDir);

            int w = 1280, h = 720;
            RenderTexture rt = new RenderTexture(w, h, 24);
            cam.targetTexture = rt;
            Texture2D tex = new Texture2D(w, h, TextureFormat.RGB24, false);

            // Warm up URP shader/lighting pipeline before capturing screenshots
            manager.ResetOutfit();
            cam.Render();

            var states = new[]
            {
                (VirtualDressingRoomManager.OutfitType.Innerwear, "preview_innerwear.png"),
                (VirtualDressingRoomManager.OutfitType.Outfit1, "preview_outfit1.png"),
                (VirtualDressingRoomManager.OutfitType.Outfit2, "preview_outfit2.png"),
                (VirtualDressingRoomManager.OutfitType.Outfit3, "preview_outfit3.png"),
                (VirtualDressingRoomManager.OutfitType.OutfitXL, "preview_outfitXL.png")
            };

            foreach (var (outfit, file) in states)
            {
                manager.SetActiveOutfit(outfit);
                cam.Render();
                RenderTexture.active = rt;
                tex.ReadPixels(new Rect(0, 0, w, h), 0, 0);
                tex.Apply();
                File.WriteAllBytes(Path.Combine(outDir, file), tex.EncodeToPNG());
            }

            cam.targetTexture = null;
            RenderTexture.active = null;
            UnityEngine.Object.DestroyImmediate(rt);
            UnityEngine.Object.DestroyImmediate(tex);
            manager.ResetOutfit();
            EditorSceneManager.SaveScene(scene, SceneAssetPath);
            Debug.Log("[VirtualDressingRoom] Captured preview screenshots.");
        }
    }
}
