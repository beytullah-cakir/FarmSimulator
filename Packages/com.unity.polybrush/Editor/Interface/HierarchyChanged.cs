
using UnityEngine;
using UnityEngine.Polybrush;

namespace UnityEditor.Polybrush
{
    [InitializeOnLoad]
    static class HierarchyChanged
    {
        static HierarchyChanged()
        {
            EditorApplication.hierarchyChanged += () =>
            {
                foreach (var gameObject in Selection.gameObjects)
                {
                    var mesh = Util.GetMesh(gameObject);

                    // if the mesh is an instance managed by polybrush check that it's not a duplicate.
                    if (EditableObject.TryGetMeshId(mesh, out EntityId id))
                    {
                        if (id != gameObject.GetEntityId() && EditorUtility.EntityIdToObject(id) != null)
                        {
                            mesh = PolyMeshUtility.DeepCopy(mesh);
                            mesh.name = EditableObject.GetMeshInstanceName(gameObject);

                            var mf = gameObject.GetComponent<MeshFilter>();
                            var sf = gameObject.GetComponent<SkinnedMeshRenderer>();
                            var polyMesh = gameObject.GetComponent<PolybrushMesh>();

                            if (polyMesh != null)
                            {
                                polyMesh.SetMesh(mesh);
                                PrefabUtility.RecordPrefabInstancePropertyModifications(polyMesh);
                            }
                            else if (mf != null)
                                mf.sharedMesh = mesh;
                            else if (sf != null)
                                sf.sharedMesh = mesh;
                        }
                    }
                }
            };
        }
    }
}
