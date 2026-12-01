#if UNITY_EDITOR
using System.Linq;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

namespace Project.EditorTools
{
    public static class LarpSleepSetupEditor
    {
        private const string SleepFbxPath = "Assets/Project/Art/Animations/Sleeping Idle(1).fbx";
        private const string ControllerPath = "Assets/Project/Art/Animations/PlayerAnimator.controller";

        [MenuItem("L.A.R.P. Corp/Verify Sleep Animation Setup")]
        public static void VerifySleepAnimationSetup()
        {
            var importer = AssetImporter.GetAtPath(SleepFbxPath) as ModelImporter;
            if (importer == null)
            {
                Debug.LogError($"[L.A.R.P. Sleep] Не найден файл анимации: {SleepFbxPath}");
                return;
            }

            bool dirtyImporter = false;
            if (importer.animationType != ModelImporterAnimationType.Human)
            {
                importer.animationType = ModelImporterAnimationType.Human;
                dirtyImporter = true;
            }
            if (importer.avatarSetup != ModelImporterAvatarSetup.CreateFromThisModel)
            {
                importer.avatarSetup = ModelImporterAvatarSetup.CreateFromThisModel;
                dirtyImporter = true;
            }

            var clips = importer.clipAnimations;
            if (clips == null || clips.Length == 0)
                clips = importer.defaultClipAnimations;

            if (clips != null && clips.Length > 0)
            {
                for (int i = 0; i < clips.Length; i++)
                {
                    if (!clips[i].loopTime || !clips[i].loopPose)
                    {
                        clips[i].loopTime = true;
                        clips[i].loopPose = true;
                        clips[i].lockRootRotation = true;
                        clips[i].lockRootHeightY = true;
                        clips[i].lockRootPositionXZ = true;
                        dirtyImporter = true;
                    }
                }
                if (dirtyImporter)
                    importer.clipAnimations = clips;
            }

            if (dirtyImporter)
                importer.SaveAndReimport();

            AnimationClip sleepClip = AssetDatabase.LoadAllAssetsAtPath(SleepFbxPath)
                .OfType<AnimationClip>()
                .FirstOrDefault(c => !c.name.StartsWith("__preview__"));

            var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(ControllerPath);
            if (controller == null || sleepClip == null)
            {
                Debug.LogError("[L.A.R.P. Sleep] Не удалось загрузить PlayerAnimator.controller или AnimationClip сна.");
                return;
            }

            if (!controller.parameters.Any(p => p.name == "IsSleeping"))
                controller.AddParameter("IsSleeping", AnimatorControllerParameterType.Bool);

            var sm = controller.layers[0].stateMachine;
            var sleepState = sm.states.Select(s => s.state).FirstOrDefault(s => s.name == "Sleeping");
            if (sleepState == null)
            {
                sleepState = sm.AddState("Sleeping", new Vector3(340f, -90f, 0f));
            }
            sleepState.motion = sleepClip;

            EditorUtility.SetDirty(controller);
            AssetDatabase.SaveAssets();
            Debug.Log($"[L.A.R.P. Sleep] Готово: '{sleepClip.name}' (Loop={sleepClip.isLooping}) привязан к состоянию 'Sleeping' в {ControllerPath}.");
        }
    }
}
#endif
