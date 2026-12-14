using UnityEngine;

namespace GreyPoint.BoneSpire;

public sealed class TrophyHalo : MonoBehaviour
{
    internal const float MountHeight = 5.65f;
    public Transform Ornament;
    public GameObject PreviewArrow;
    internal static Mesh ArrowMesh;
    private int stage = -1;

    internal static Transform[] Build(SpireBehaviour spire)
    {
        var halo = spire.gameObject.AddComponent<TrophyHalo>();
        spire.Halo = halo;
        halo.Ornament = BoneMesh.Create("trophy-halo.bsm", spire.transform);
        halo.Ornament.name = "BS_TrophyHalo";
        halo.Ornament.localPosition = Vector3.up * MountHeight;
        var mount = new GameObject("gp_bs_trophy_front").transform;
        mount.SetParent(halo.Ornament, false);
        mount.localPosition = Vector3.forward * .265f;
        halo.PreviewArrow = DirectionArrow(spire.transform);
        halo.Grow(0f);
        return new[] {mount};
    }
    internal void Placed() => PreviewArrow.SetActive(false);
    internal void SetDetail(int detail) => Ornament.gameObject.SetActive(detail < 3);
    internal void Grow(float coveredHeight)
    {
        int next = SpireRules.OrnamentStage(coveredHeight, MountHeight);
        if (next == stage) return;
        BoneMesh.SetOrnament(Ornament, next);
        stage = next;
    }

    private static GameObject DirectionArrow(Transform parent)
    {
        if (ArrowMesh == null)
        {
            ArrowMesh = new Mesh {name = "Trophy facing arrow"};
            ArrowMesh.vertices = new[] {new Vector3(-.055f,0,.37f), new Vector3(.055f,0,.37f),
                new Vector3(-.055f,0,.86f), new Vector3(.055f,0,.86f), new Vector3(-.22f,0,.86f),
                new Vector3(.22f,0,.86f), new Vector3(0,0,1.3f)};
            ArrowMesh.triangles = new[] {0,2,1,1,2,3,4,6,5};
            ArrowMesh.RecalculateNormals(); ArrowMesh.RecalculateBounds();
        }
        var arrow = new GameObject("TrophyFacingPreview");
        arrow.transform.SetParent(parent,false); arrow.transform.localPosition = Vector3.up*.13f;
        arrow.AddComponent<MeshFilter>().sharedMesh = ArrowMesh;
        var renderer = arrow.AddComponent<MeshRenderer>();
        renderer.sharedMaterial = BoneSpirePlugin.Palette[5];
        renderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return arrow;
    }
}
