#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

/// <summary>Editor helpers: enable Read/Write on the FBX (needed to cut the mesh) and add the effect to a prefab/object.</summary>
public static class FatZombieSetup
{
    [MenuItem("Tools/Fat Zombie/Enable Read-Write On Selected Models")]
    static void EnableReadWrite()
    {
        int changed = 0;
        foreach (Object o in Selection.objects)
        {
            string path = AssetDatabase.GetAssetPath(o);
            var importer = AssetImporter.GetAtPath(path) as ModelImporter;
            if (importer == null || importer.isReadable) continue;
            importer.isReadable = true;
            importer.SaveAndReimport();
            changed++;
        }
        Debug.Log("Fat Zombie: Read/Write enabled on " + changed + " model(s).");
    }

    [MenuItem("Tools/Fat Zombie/Add Explosion To Selected Object")]
    static void AddExplosion()
    {
        foreach (GameObject go in Selection.gameObjects)
            if (go.GetComponent<ZombieExplosion>() == null)
                Undo.AddComponent<ZombieExplosion>(go);
    }
}
#endif
