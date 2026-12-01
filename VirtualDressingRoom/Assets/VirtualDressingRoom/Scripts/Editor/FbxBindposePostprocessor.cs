using UnityEditor;
using UnityEngine;

namespace VirtualDressingRoom.Editor
{
    /// <summary>
    /// Ensures FBX skinned meshes in Assets/VirtualDressingRoom/Models have accurate bindposes
    /// matching their skeleton transforms at bind time.
    /// </summary>
    public class FbxBindposePostprocessor : AssetPostprocessor
    {
        private void OnPostprocessModel(GameObject root)
        {
            if (!assetPath.StartsWith("Assets/VirtualDressingRoom/Models/"))
            {
                return;
            }

            foreach (SkinnedMeshRenderer smr in root.GetComponentsInChildren<SkinnedMeshRenderer>(true))
            {
                Mesh mesh = smr.sharedMesh;
                Transform[] bones = smr.bones;
                if (mesh == null || bones == null || bones.Length == 0)
                {
                    continue;
                }

                Matrix4x4 meshWorld = smr.transform.localToWorldMatrix;
                Matrix4x4[] bindposes = new Matrix4x4[bones.Length];
                for (int i = 0; i < bones.Length; i++)
                {
                    bindposes[i] = bones[i] != null
                        ? bones[i].worldToLocalMatrix * meshWorld
                        : Matrix4x4.identity;
                }
                mesh.bindposes = bindposes;
                mesh.RecalculateBounds();
            }
        }
    }
}
