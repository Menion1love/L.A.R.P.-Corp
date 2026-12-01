#if UNITY_EDITOR
using System.Collections.Generic;
using Unity.AI.Navigation;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace Project.EditorTools
{
    public static class ApartmentDecorEditor
    {
        private const string DecorModelsFolder = "Assets/Project/Art/Decor/Models";
        private const string DecorMaterialsFolder = "Assets/Project/Art/Decor/Materials";

        private static readonly string[] BaseDecorKits =
        {
            "Decor_Room2_Workstation",
            "Decor_Room3_LivingKitchen",
            "Decor_Room1_Storage",
            "Decor_Alcove_Utility",
        };

        private static readonly string[] DeepEnvPropsKits =
        {
            "EnvProps_ArchiveDen",
            "EnvProps_FloorCablesAndRunners",
            "EnvProps_MainRoomDeep",
            "EnvProps_OfficeDeep",
        };

        [MenuItem("L.A.R.P. Corp/Verify & Rebuild Apartment Decor")]
        public static void VerifyAndRebuildApartmentDecor()
        {
            var matMap = new Dictionary<string, Material>();
            string[] matGuids = AssetDatabase.FindAssets("t:Material", new[] { DecorMaterialsFolder });
            foreach (string guid in matGuids)
            {
                string path = AssetDatabase.GUIDToAssetPath(guid);
                var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat != null)
                    matMap[mat.name] = mat;
            }

            var allKits = new List<string>(BaseDecorKits.Length + DeepEnvPropsKits.Length);
            allKits.AddRange(BaseDecorKits);
            allKits.AddRange(DeepEnvPropsKits);

            // Ensure all 8 decor FBX importers bind external URP materials and have zero colliders.
            foreach (string kit in allKits)
            {
                string fbxPath = $"{DecorModelsFolder}/{kit}.fbx";
                var importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (importer == null) continue;

                importer.addCollider = false;
                importer.importAnimation = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
                importer.materialSearch = ModelImporterMaterialSearch.RecursiveUp;

                foreach (var kvp in matMap)
                {
                    var id = new AssetImporter.SourceAssetIdentifier(typeof(Material), kvp.Key);
                    importer.AddRemap(id, kvp.Value);
                }

                importer.SaveAndReimport();
            }

            GameObject flatGo = GameObject.Find("Flat");
            if (flatGo == null)
            {
                Debug.LogWarning("[L.A.R.P. Decor] Объект Flat не найден в активной сцене.");
                return;
            }

            int baseSpawned = RebuildGroup(flatGo.transform, "Apartment_Decor", BaseDecorKits);
            int deepSpawned = RebuildGroup(flatGo.transform, "Environment_Details_Props", DeepEnvPropsKits);

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log(
                $"[L.A.R.P. Decor] Готово: проверено {matMap.Count} URP-материалов, " +
                $"размещено {baseSpawned}/{BaseDecorKits.Length} базовых комплектов в Flat/Apartment_Decor " +
                $"и {deepSpawned}/{DeepEnvPropsKits.Length} комплектов глубокого сет-дрессинга в Flat/Environment_Details_Props."
            );
        }

        [MenuItem("L.A.R.P. Corp/Rebake Apartment NavMesh")]
        public static void RebakeApartmentNavMesh()
        {
            var surfaces = Object.FindObjectsByType<NavMeshSurface>();
            if (surfaces == null || surfaces.Length == 0)
            {
                Debug.LogWarning("[L.A.R.P. NavMesh] В активной сцене не найдено ни одного NavMeshSurface.");
                return;
            }

            foreach (var surface in surfaces)
            {
                Undo.RecordObject(surface, "Rebake NavMeshSurface");
                surface.BuildNavMesh();
                EditorUtility.SetDirty(surface);
            }

            EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());
            Debug.Log($"[L.A.R.P. NavMesh] Перезапечено поверхностей NavMeshSurface: {surfaces.Length}.");
        }

        private static int RebuildGroup(Transform flatTransform, string groupName, string[] kitNames)
        {
            Transform existing = flatTransform.Find(groupName);
            if (existing != null)
            {
                Undo.DestroyObjectImmediate(existing.gameObject);
            }

            var rootGo = new GameObject(groupName);
            Undo.RegisterCreatedObjectUndo(rootGo, $"Create {groupName}");
            rootGo.transform.SetParent(flatTransform, false);
            rootGo.transform.localPosition = Vector3.zero;
            rootGo.transform.localRotation = Quaternion.identity;
            rootGo.transform.localScale = Vector3.one;

            int spawned = 0;
            foreach (string kit in kitNames)
            {
                string fbxPath = $"{DecorModelsFolder}/{kit}.fbx";
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (prefab == null)
                {
                    Debug.LogWarning($"[L.A.R.P. Decor] Не найден FBX: {fbxPath}");
                    continue;
                }

                var instance = PrefabUtility.InstantiatePrefab(prefab, rootGo.transform) as GameObject;
                if (instance != null)
                {
                    instance.name = kit;
                    instance.transform.localPosition = Vector3.zero;
                    instance.transform.localRotation = Quaternion.identity;
                    instance.transform.localScale = Vector3.one;
                    spawned++;
                }
            }

            return spawned;
        }
    }
}
#endif
