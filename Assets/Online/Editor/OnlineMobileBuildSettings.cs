using UnityEditor;
using UnityEditor.Build;
using UnityEngine;

namespace DroneExpress.Online.Editor
{
    public static class OnlineMobileBuildSettings
    {
        [MenuItem("Drone Express/Online/Prepare Mobile Settings")]
        public static void Prepare()
        {
            PlayerSettings.Android.forceInternetPermission = true;
            PlayerSettings.Android.targetArchitectures |= AndroidArchitecture.ARM64;
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.Android, ScriptingImplementation.IL2CPP);
            PlayerSettings.SetScriptingBackend(NamedBuildTarget.iOS, ScriptingImplementation.IL2CPP);
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.LandscapeLeft;
            // Do not replace package IDs, signing keys, SDK versions, or offline input settings.
            AssetDatabase.SaveAssets();
            Debug.Log("Mobile online settings prepared: landscape, Android INTERNET/ARM64, IL2CPP. Install Android/iOS build modules and test on devices before shipping.");
        }

        public static void Validate(BuildTarget target)
        {
            if (target != BuildTarget.Android && target != BuildTarget.iOS) return;
            var named = target == BuildTarget.Android ? NamedBuildTarget.Android : NamedBuildTarget.iOS;
            if (PlayerSettings.GetScriptingBackend(named) != ScriptingImplementation.IL2CPP)
                throw new BuildFailedException("Mobile online builds require IL2CPP. Run Drone Express/Online/Prepare Mobile Settings.");
            if (target == BuildTarget.Android && (!PlayerSettings.Android.forceInternetPermission ||
                (PlayerSettings.Android.targetArchitectures & AndroidArchitecture.ARM64) == 0))
                throw new BuildFailedException("Android online requires INTERNET and ARM64. Run Drone Express/Online/Prepare Mobile Settings.");
            if (PlayerSettings.defaultInterfaceOrientation == UIOrientation.Portrait ||
                PlayerSettings.defaultInterfaceOrientation == UIOrientation.PortraitUpsideDown ||
                (PlayerSettings.defaultInterfaceOrientation == UIOrientation.AutoRotation &&
                 (PlayerSettings.allowedAutorotateToPortrait || PlayerSettings.allowedAutorotateToPortraitUpsideDown)))
                throw new BuildFailedException("Online mobile controls require landscape orientation. Run Drone Express/Online/Prepare Mobile Settings.");
        }
    }
}
