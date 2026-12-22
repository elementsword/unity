// ============================================================
// 入口 5：AssetPostprocessor —— 资源导入时自动执行
// 放在：Assets/Editor/07_TextureImportRule.cs
// 验收：把 png 拖进 Assets/Art/UI/ → Inspector 里已是 Sprite、Mipmap 已关
//      手动改回 Default 再右键 Reimport → 又变回 Sprite
// ============================================================

using UnityEditor;
using UnityEngine;

public class TextureImportRule : AssetPostprocessor
{
    // 贴图导入“前”调用：此时修改 importer 的设置会生效
    void OnPreprocessTexture()
    {
        // assetPath 是 "Assets/..." 形式的相对路径，永远用 / 分隔
        if (!assetPath.Contains("/Art/UI/"))
            return;   // 只处理 UI 目录，其他贴图不动

        var importer = (TextureImporter)assetImporter;   // 当前正在导入的贴图导入器

        importer.textureType = TextureImporterType.Sprite;                       // UI 图用 Sprite
        importer.mipmapEnabled = false;                                          // UI 不需要 mipmap
        importer.textureCompression = TextureImporterCompression.CompressedHQ;    // 高质量压缩
        importer.spritePixelsPerUnit = 100f;                                     // 常用 100 PPU
        importer.maxTextureSize = 2048;                                          // 限制最大尺寸

        Debug.Log($"[导入规则] 贴图已按 UI 规范处理：{assetPath}");
    }

    // 模型导入“前”调用
    void OnPreprocessModel()
    {
        if (!assetPath.Contains("/Art/Characters/"))
            return;

        var importer = (ModelImporter)assetImporter;

        importer.globalScale = 1f;          // 统一缩放，避免每个模型手动改
        importer.importCameras = false;     // 角色模型一般不带相机/灯光
        importer.importLights = false;

        Debug.Log($"[导入规则] 模型已按角色规范处理：{assetPath}");
    }

    // 一批资源导入“后”调用：适合做跨资产检查（命名、依赖、缺失材质）
    void OnPostprocessAllAssets(
        string[] importedAssets,
        string[] deletedAssets,
        string[] movedAssets,
        string[] movedFromAssetPaths)
    {
        foreach (string path in importedAssets)
        {
            if (path.EndsWith(".prefab"))
                Debug.Log($"[导入规则] Prefab 发生变化：{path}");
        }
    }

    // 版本号变化会让 Unity 重新导入受影响的资源。
    // 改了上面的规则、想让已存在的旧资源也重新应用时，把这个数字 +1。
    public override uint GetVersion()
    {
        return 2;
    }

    // 注意：如果是在 OnPostprocessTexture 等“导入后”的回调里改 importer 设置，
    // 必须调用 importer.SaveAndReimport() 或 AssetDatabase.ImportAsset(path, ForceUpdate)，
    // 否则设置不会生效——这是新手最常踩的坑。
}
