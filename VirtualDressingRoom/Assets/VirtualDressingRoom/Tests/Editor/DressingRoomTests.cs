using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using VirtualDressingRoom;

namespace VirtualDressingRoom.Tests
{
    public class DressingRoomTests
    {
        private const string ScenePath = "Assets/VirtualDressingRoom/Scenes/VirtualDressingRoom.unity";

        [SetUp]
        public void OpenScene()
        {
            EditorSceneManager.OpenScene(ScenePath, OpenSceneMode.Single);
        }

        [Test]
        public void Avatar_HasValidHumanoidRig()
        {
            var manager = Object.FindFirstObjectByType<VirtualDressingRoomManager>();
            Assert.IsNotNull(manager, "VirtualDressingRoomManager must exist in scene.");

            Animator animator = manager.GetComponent<Animator>();
            Assert.IsNotNull(animator, "Animator component must exist on avatar.");
            Assert.IsNotNull(animator.avatar, "Avatar asset must be assigned.");
            Assert.IsTrue(animator.avatar.isHuman, "Avatar must be configured as Humanoid.");
            Assert.IsTrue(animator.avatar.isValid, "Humanoid Avatar must be valid.");
        }

        [Test]
        public void InitialState_WearsInnerwearOnly()
        {
            var manager = Object.FindFirstObjectByType<VirtualDressingRoomManager>();
            Assert.IsNotNull(manager);
            manager.ResetOutfit();

            Assert.AreEqual(VirtualDressingRoomManager.OutfitType.Innerwear, manager.CurrentOutfit);
            Assert.AreEqual(1, manager.GetActiveOutfitGroupCount());
            Assert.IsTrue(manager.GetOutfitGroup(VirtualDressingRoomManager.OutfitType.Innerwear).activeSelf);
        }

        [Test]
        public void UIButtons_AllExistAndSwitchSingleOutfit()
        {
            var manager = Object.FindFirstObjectByType<VirtualDressingRoomManager>();
            Assert.IsNotNull(manager);

            Button btn1 = GameObject.Find("Outfit1Button")?.GetComponent<Button>();
            Button btn2 = GameObject.Find("Outfit2Button")?.GetComponent<Button>();
            Button btn3 = GameObject.Find("Outfit3Button")?.GetComponent<Button>();
            Button btnXL = GameObject.Find("XLSizeButton")?.GetComponent<Button>();
            Button btnReset = GameObject.Find("ResetButton")?.GetComponent<Button>();

            Assert.IsNotNull(btn1, "Outfit 1 button missing.");
            Assert.IsNotNull(btn2, "Outfit 2 button missing.");
            Assert.IsNotNull(btn3, "Outfit 3 button missing.");
            Assert.IsNotNull(btnXL, "XL Size button missing.");
            Assert.IsNotNull(btnReset, "Reset button missing.");

            Assert.AreEqual("Outfit 1", btn1.GetComponentInChildren<Text>().text);
            Assert.AreEqual("Outfit 2", btn2.GetComponentInChildren<Text>().text);
            Assert.AreEqual("Outfit 3", btn3.GetComponentInChildren<Text>().text);
            Assert.AreEqual("XL Size", btnXL.GetComponentInChildren<Text>().text);
            Assert.AreEqual("Reset", btnReset.GetComponentInChildren<Text>().text);

            btn1.onClick.Invoke();
            Assert.AreEqual(VirtualDressingRoomManager.OutfitType.Outfit1, manager.CurrentOutfit);
            Assert.AreEqual(1, manager.GetActiveOutfitGroupCount());
            Assert.IsTrue(manager.GetOutfitGroup(VirtualDressingRoomManager.OutfitType.Outfit1).activeSelf);

            btn2.onClick.Invoke();
            Assert.AreEqual(VirtualDressingRoomManager.OutfitType.Outfit2, manager.CurrentOutfit);
            Assert.AreEqual(1, manager.GetActiveOutfitGroupCount());
            Assert.IsTrue(manager.GetOutfitGroup(VirtualDressingRoomManager.OutfitType.Outfit2).activeSelf);

            btn3.onClick.Invoke();
            Assert.AreEqual(VirtualDressingRoomManager.OutfitType.Outfit3, manager.CurrentOutfit);
            Assert.AreEqual(1, manager.GetActiveOutfitGroupCount());
            Assert.IsTrue(manager.GetOutfitGroup(VirtualDressingRoomManager.OutfitType.Outfit3).activeSelf);

            btnXL.onClick.Invoke();
            Assert.AreEqual(VirtualDressingRoomManager.OutfitType.OutfitXL, manager.CurrentOutfit);
            Assert.AreEqual(1, manager.GetActiveOutfitGroupCount());
            Assert.IsTrue(manager.GetOutfitGroup(VirtualDressingRoomManager.OutfitType.OutfitXL).activeSelf);

            btnReset.onClick.Invoke();
            Assert.AreEqual(VirtualDressingRoomManager.OutfitType.Innerwear, manager.CurrentOutfit);
            Assert.AreEqual(1, manager.GetActiveOutfitGroupCount());
            Assert.IsTrue(manager.GetOutfitGroup(VirtualDressingRoomManager.OutfitType.Innerwear).activeSelf);
        }

        [Test]
        public void EventSystem_UsesInputSystemUIInputModule()
        {
            var es = Object.FindFirstObjectByType<EventSystem>();
            Assert.IsNotNull(es, "EventSystem must exist in scene.");
            Assert.IsNotNull(es.GetComponent<InputSystemUIInputModule>(), "EventSystem must use InputSystemUIInputModule for Unity 6 Input System.");
        }

        [Test]
        public void AllOutfits_BoundToAvatarSkeletonAndUseURPLit()
        {
            var manager = Object.FindFirstObjectByType<VirtualDressingRoomManager>();
            Assert.IsNotNull(manager);

            SkinnedMeshRenderer[] renderers = manager.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Assert.GreaterOrEqual(renderers.Length, 11, "Expected avatar body + all 5 outfit pairs.");

            foreach (SkinnedMeshRenderer smr in renderers)
            {
                Assert.IsNotNull(smr.sharedMesh, $"Missing mesh on {smr.name}");
                Assert.IsNotNull(smr.rootBone, $"Missing rootBone on {smr.name}");
                Assert.IsTrue(smr.rootBone.IsChildOf(manager.transform), $"RootBone on {smr.name} is not part of avatar hierarchy.");
                foreach (Transform bone in smr.bones)
                {
                    Assert.IsNotNull(bone, $"Null bone on {smr.name}");
                    Assert.IsTrue(bone.IsChildOf(manager.transform), $"Bone {bone.name} on {smr.name} is not attached to avatar.");
                }
                foreach (Material mat in smr.sharedMaterials)
                {
                    Assert.IsNotNull(mat, $"Null material on {smr.name}");
                    Assert.IsTrue(mat.shader.name.Contains("Universal Render Pipeline"), $"Non-URP shader on {smr.name}: {mat.shader.name}");
                }
            }
        }

        [Test]
        public void XLOutfit_IsVisiblyLooserThanOutfit1()
        {
            var manager = Object.FindFirstObjectByType<VirtualDressingRoomManager>();
            Assert.IsNotNull(manager);

            GameObject g1 = manager.GetOutfitGroup(VirtualDressingRoomManager.OutfitType.Outfit1);
            GameObject gXL = manager.GetOutfitGroup(VirtualDressingRoomManager.OutfitType.OutfitXL);

            Bounds b1 = ComputeCombinedBounds(g1);
            Bounds bXL = ComputeCombinedBounds(gXL);

            Assert.Greater(bXL.size.x, b1.size.x, "XL outfit width should exceed Outfit 1 width.");
            Assert.Greater(bXL.size.z, b1.size.z, "XL outfit depth should exceed Outfit 1 depth.");
        }

        private static Bounds ComputeCombinedBounds(GameObject group)
        {
            SkinnedMeshRenderer[] smrs = group.GetComponentsInChildren<SkinnedMeshRenderer>(true);
            Bounds combined = smrs[0].sharedMesh.bounds;
            for (int i = 1; i < smrs.Length; i++)
            {
                combined.Encapsulate(smrs[i].sharedMesh.bounds);
            }
            return combined;
        }
    }
}
