using System;
using System.IO;
using System.Reflection;
using UnityEngine;

/// <summary>
/// iOS 存档路径修复补丁。
///
/// 原项目 MyDBManager 里数据库路径写死为：
///   Application.dataPath + "/../FanRenData/originData.db"
/// 在 iOS 上 Application.dataPath 位于只读的 App Bundle 内，无法写入，
/// 会导致存档失败、剧情无法推进。
///
/// 本补丁在场景加载前用反射把 MyDBManager 的 dbFilePath 改为
/// 可写的 Application.persistentDataPath，并把初始 db 从包内拷贝过去。
/// 非 iOS 平台不做任何改动，保证 PC/Mac 编辑器行为不变。
///
/// 用法：放到 Assets/Script/ 下即可，自动执行，无需手动调用。
/// </summary>
public static class IOSDbPathFix
{
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Patch()
    {
#if UNITY_IOS && !UNITY_EDITOR
        try
        {
            PatchDbPathForIOS();
            Debug.Log("[IOSDbPathFix] iOS 数据库路径已迁移到 persistentDataPath");
        }
        catch (Exception e)
        {
            Debug.LogError("[IOSDbPathFix] 路径修复失败: " + e.Message);
        }
#else
        // 编辑器/PC 保持原样
#endif
    }

    private static void PatchDbPathForIOS()
    {
        // 目标可写目录
        string destDir = Path.Combine(Application.persistentDataPath, "FanRenData");
        if (!Directory.Exists(destDir)) Directory.CreateDirectory(destDir);
        string destDb = Path.Combine(destDir, "originData.db");

        // 源数据库：打包时放在 StreamingAssets/FanRenData/originData.db
        string srcDb = Path.Combine(Application.streamingAssetsPath, "FanRenData", "originData.db");
        if (!File.Exists(destDb) && File.Exists(srcDb))
        {
            File.Copy(srcDb, destDb);
            Debug.Log("[IOSDbPathFix] 已拷贝初始数据库到 " + destDb);
        }
        else if (!File.Exists(destDb))
        {
            // 兜底：用旧路径尝试拷贝（若可访问）
            string legacy = Path.Combine(Application.dataPath, "..", "FanRenData", "originData.db");
            if (File.Exists(legacy)) File.Copy(legacy, destDb);
            else Debug.LogWarning("[IOSDbPathFix] 未找到初始 originData.db，游戏可能首次运行无数据");
        }

        // 反射修改 MyDBManager 单例的私有字段 dbFilePath
        var mgr = MyDBManager.GetInstance();
        var field = typeof(MyDBManager).GetField("dbFilePath", BindingFlags.NonPublic | BindingFlags.Instance);
        if (field != null)
        {
            field.SetValue(mgr, destDb);
            Debug.Log("[IOSDbPathFix] dbFilePath => " + destDb);
        }
        else
        {
            Debug.LogError("[IOSDbPathFix] 找不到 dbFilePath 字段，补丁失效");
        }
    }
}
