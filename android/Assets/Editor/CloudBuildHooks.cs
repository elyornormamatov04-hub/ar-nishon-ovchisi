using UnityEngine;

/// <summary>
/// Entry point for Unity Build Automation (cloud build).
/// In the Unity Cloud Dashboard: Build target › Advanced settings › Script hooks ›
///   Pre-Export Method Name:  CloudBuildHooks.PreExport
/// It generates the scenes, prefabs, materials and Android/ARCore settings before the cloud
/// builder exports the APK (the same work as the menu "AR Nishon Ovchisi › 1. Set Up Project").
/// </summary>
public static class CloudBuildHooks
{
    public static void PreExport()
    {
        Debug.Log("[ARTargetHunter] Cloud pre-export: generating scenes, prefabs and Android/ARCore settings…");
        ARTargetHunter.EditorTools.ProjectSetup.Setup();
        Debug.Log("[ARTargetHunter] Cloud pre-export finished.");
    }
}
