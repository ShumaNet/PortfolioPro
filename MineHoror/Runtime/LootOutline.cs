using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;

namespace MinePrototype
{
    [DisallowMultipleComponent]
    public sealed class LootOutline : MonoBehaviour
    {
        private const string PartName = "Interaction outline";
        [SerializeField] private Material _material;
        private readonly List<GameObject> _parts = new();
        private readonly List<Mesh> _meshes = new();

        public LootItem Target { get; private set; }

        public int PartCount =>
            _parts.Count;

        private void OnDisable() =>
            SetTarget(null);

        public void Configure(Material material) =>
            _material = material;

        public void SetTarget(LootItem target)
        {
            if (ReferenceEquals(Target, target))
                return;

            foreach (GameObject part in _parts)
            {
                if (part != null)
                {
                    part.SetActive(false);
                    Destroy(part);
                }
            }

            foreach (Mesh mesh in _meshes)
                Destroy(mesh);

            _parts.Clear();
            _meshes.Clear();
            Target = target;

            if (target == null || _material == null)
                return;

            foreach (Renderer source in target.GetComponentsInChildren<Renderer>())
            {
                if (source.enabled == false || source.name == PartName)
                    continue;

                Mesh mesh = source is SkinnedMeshRenderer skinned ? skinned.sharedMesh : source.GetComponent<MeshFilter>()?.sharedMesh;

                if (mesh == null)
                    continue;

                Mesh outlineMesh = CreateOutlineMesh(mesh);
                GameObject part = new(PartName);
                part.transform.SetParent(source.transform, false);
                part.layer = source.gameObject.layer;
                Renderer renderer;

                if (source is SkinnedMeshRenderer skin)
                {
                    SkinnedMeshRenderer outline = part.AddComponent<SkinnedMeshRenderer>();
                    outline.sharedMesh = outlineMesh;
                    outline.bones = skin.bones;
                    outline.rootBone = skin.rootBone;
                    outline.localBounds = skin.localBounds;
                    renderer = outline;
                }
                else
                {
                    part.AddComponent<MeshFilter>().sharedMesh = outlineMesh;
                    renderer = part.AddComponent<MeshRenderer>();
                }

                Material[] materials = new Material[mesh.subMeshCount];

                for (int index = 0; index < materials.Length; index++)
                    materials[index] = _material;

                renderer.sharedMaterials = materials;
                renderer.shadowCastingMode = ShadowCastingMode.Off;
                renderer.receiveShadows = false;
                _parts.Add(part);
            }
        }

        private Mesh CreateOutlineMesh(Mesh source)
        {
            if (source.isReadable == false)
                return source;

            Mesh mesh = Instantiate(source);
            Vector3[] vertices = mesh.vertices;
            Vector3[] normals = mesh.normals;
            Dictionary<Vector3, Vector3> smooth = new();

            if (normals.Length != vertices.Length)
            {
                mesh.RecalculateNormals();
                normals = mesh.normals;
            }

            for (int index = 0; index < vertices.Length; index++)
            {
                smooth.TryGetValue(vertices[index], out Vector3 normal);
                smooth[vertices[index]] = normal + normals[index];
            }

            for (int index = 0; index < vertices.Length; index++)
                normals[index] = smooth[vertices[index]].normalized;

            mesh.normals = normals;
            _meshes.Add(mesh);

            return mesh;
        }
    }
}
