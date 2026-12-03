// HK Tenement Pack - model import post-processor
// Runs only for models inside an ".../HKTenementPack/Models/" folder.
//  * Converts the "<name>_Collider" child into a MeshCollider (its MeshRenderer is removed)
//  * Ensures an LODGroup on the root (LOD0 -> LOD1 -> culled) with tuned transition heights
//  * Marks every GameObject static (batching, occlusion, contribute GI, reflection probes)
using UnityEditor;
using UnityEngine;

namespace HKTenementPack.Editor
{
    public class HKTenementModelPostprocessor : AssetPostprocessor
    {
        const string FolderToken = "/HKTenementPack/Models/";

        // LOD0 is shown while the building covers > 30% of screen height, LOD1 down to 1.5%, then culled.
        const float Lod0Height = 0.30f;
        const float Lod1Height = 0.015f;

        public override uint GetVersion() { return 3; }

        static bool IsOurs(string path)
        {
            return path.Replace('\\', '/').Contains(FolderToken);
        }

        void OnPostprocessModel(GameObject root)
        {
            if (!IsOurs(assetPath)) return;

            Renderer lod0 = null, lod1 = null;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
            {
                if (t.name.EndsWith("_Collider"))
                {
                    var mf = t.GetComponent<MeshFilter>();
                    if (mf != null)
                    {
                        var mc = t.gameObject.AddComponent<MeshCollider>();
                        mc.sharedMesh = mf.sharedMesh;
                        // keep the MeshFilter so the mesh stays a referenced sub-asset; drop only the renderer
                        var mr = t.GetComponent<MeshRenderer>();
                        if (mr != null) Object.DestroyImmediate(mr);
                    }
                }
                else if (t.name.EndsWith("_LOD0")) lod0 = t.GetComponent<Renderer>();
                else if (t.name.EndsWith("_LOD1")) lod1 = t.GetComponent<Renderer>();
            }

            if (lod0 != null && lod1 != null)
            {
                var group = root.GetComponent<LODGroup>();
                if (group == null) group = root.AddComponent<LODGroup>();
                group.SetLODs(new[]
                {
                    new LOD(Lod0Height, new[] { lod0 }),
                    new LOD(Lod1Height, new[] { lod1 }),
                });
                group.fadeMode = LODFadeMode.None;
                group.RecalculateBounds();
            }

            const StaticEditorFlags flags = StaticEditorFlags.ContributeGI | StaticEditorFlags.OccluderStatic |
                                            StaticEditorFlags.OccludeeStatic | StaticEditorFlags.BatchingStatic |
                                            StaticEditorFlags.ReflectionProbeStatic;
            foreach (Transform t in root.GetComponentsInChildren<Transform>(true))
                GameObjectUtility.SetStaticEditorFlags(t.gameObject, flags);
        }
    }
}
