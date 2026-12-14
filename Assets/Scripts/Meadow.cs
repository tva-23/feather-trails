using UnityEngine;
using UnityEngine.Rendering;
[ExecuteAlways]
public class Meadow : MonoBehaviour
{
    [System.Serializable]
    public class Cluster
    {
        public Mesh mesh;
        public Material[] materials;
        public Matrix4x4[] poses;
        public Vector3 center;
    }
    public Cluster[] clusters;
    void OnEnable() => RenderPipelineManager.beginCameraRendering += Draw;
    void OnDisable() => RenderPipelineManager.beginCameraRendering -= Draw;
    readonly Plane[] planes = new Plane[6];
    void Draw(ScriptableRenderContext ctx, Camera cam)
    {
        if (clusters == null || cam.cameraType == CameraType.Preview)
            return;
        GeometryUtility.CalculateFrustumPlanes(cam, planes);
        Vector3 eye = cam.transform.position;
        foreach (var patch in clusters)
        {
            float d = (patch.center - eye).sqrMagnitude;
            if (d > 1024 ||
                !GeometryUtility.TestPlanesAABB(planes, new Bounds(patch.center, new Vector3(14, 18, 14))))
                continue;
            for (int i = 0; i < patch.materials.Length; i++)
            {
                var rp = new RenderParams(patch.materials[i]) {
                    camera = cam, receiveShadows = true,
                    shadowCastingMode = d < 196 ? ShadowCastingMode.On : ShadowCastingMode.Off
                };
                Graphics.RenderMeshInstanced(rp, patch.mesh, i, patch.poses,
                                             d > 625   ? (patch.poses.Length + 2) / 3
                                             : d > 361 ? (patch.poses.Length + 1) / 2
                                                       : patch.poses.Length);
            }
        }
    }
}
