using UnityEngine;
using GLTFast;

public class GltfImportLifetime : MonoBehaviour
{
    private GltfImport gltfImport;

    public void Initialize(GltfImport importer)
    {
        gltfImport = importer;
    }

    private void OnDestroy()
    {
        if (gltfImport != null)
        {
            gltfImport.Dispose();
            gltfImport = null;
        }
    }
}
