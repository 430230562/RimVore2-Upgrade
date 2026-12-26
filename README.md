# RimVore-2 Upgrade v0.7.1

## 编译

1. 用 Visual Studio / Rider 打开 `Source/RimVore2Upgrade/RimVore2Upgrade.csproj`
2. 引用路径改为你本机的：
   - `RimWorldWin64_Data/Managed/Assembly-CSharp.dll`
   - `UnityEngine*.dll`（同目录）
   - `0Harmony.dll`（Harmony mod 的 Assemblies）
   - `RimVore2.dll`（RimVore-2 的 Assemblies）
3. 目标框架：.NET Framework 4.7.2（或与当前 RimWorld 一致）
4. 编译输出 `RimVore2Upgrade.dll` 放到本 mod 的 `Assemblies/` 文件夹

## 依赖

- Harmony
- RimVore-2

可选 DLC：Biotech（基因提取）、Royalty（灵能提取）
