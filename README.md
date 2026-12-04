# 凡人修仙传 FanRen · iOS 未签名 IPA + 悬浮修改器

把开源单机游戏 [MyUnityStudy/FanRen](https://github.com/MyUnityStudy/FanRen) 通过 GitHub Actions 云端编译为**未签名 IPA**，并内置**悬浮面板修改器**。IPA 由你自行签名安装。

> 本项目仅用于个人学习与单机娱乐。原游戏素材来自网络及《金庸群侠传3D重制版》《凡人修仙传》动画，原作者声明禁止商业用途。请勿分发牟利或上架 App Store。

---

## 一、包含内容

| 文件 | 作用 |
|---|---|
| `patches/Assets/Script/CheatMenu.cs` | 悬浮面板修改器（无限资源 / 无敌 / 一击必杀 / 快速升级） |
| `patches/Assets/Script/IOSDbPathFix.cs` | iOS 存档路径修复（解决只读沙盒导致无法存档） |
| `.github/workflows/build-ios.yml` | 云端编译 workflow：拉源码 → 注入补丁 → Unity 构建 → xcodebuild 导出未签名 IPA → Release 发布 |

### 修改器功能说明

游戏中点击左上角 **⚙ 修改器** 按钮展开面板：

- **无限资源**：所有道具数量改为 999999
- **角色无敌**：主角 HP/上限/防御拉满，每秒回写防止被覆盖
- **一击必杀**：主角攻击力拉满
- **快速升级**：主角数值全拉满 + 进行中任务全部完成
- **恢复原始数值**：清空存档（等同新游戏）

修改器通过反射读取原脚本的数据库字段，无需改动原游戏代码；非 iOS 平台同样可用（PC/Mac 编辑器里也能测）。

---

## 二、部署步骤（约 10 分钟）

### 步骤 1：新建 GitHub 仓库

1. 打开 <https://github.com/new>
2. 仓库名填 `FanRen-iOS-Cheat`（或任意名称），设为 **Public**
3. 勾选 "Add a README file"，点击 Create repository

### 步骤 2：上传本目录文件

把本文件夹里的文件按以下结构上传到仓库（网页拖拽上传即可，注意保持路径）：

```
FanRen-iOS-Cheat/
├── .github/
│   └── workflows/
│       └── build-ios.yml
├── patches/
│   └── Assets/
│       └── Script/
│           ├── CheatMenu.cs
│           └── IOSDbPathFix.cs
└── README.md
```

网页上传 `.github` 这种隐藏目录：点 "Add file" → "Create new file"，在文件名框里直接输入完整路径 `.github/workflows/build-ios.yml`，GitHub 会自动创建目录。

### 步骤 3：配置 Unity 许可证（关键）

Unity 云端编译需要许可证，免费 Personal 即可：

1. 本地安装 [Unity Hub](https://unity.com/download)，登录你的 Unity 账号
2. Unity Hub → 右上角头像 → **Licenses** → **Add License** → 获取 Personal 许可证
3. 找到许可证文件（`.ulf`），用文本编辑器打开，**复制全部内容**
4. 回到仓库 → **Settings** → **Secrets and variables** → **Actions** → **New repository secret**
5. Name 填 `UNITY_LICENSE`，Value 粘贴许可证全文，保存

> 不配这个 secret，编译会失败。这是 Unity 官方要求的，无法绕过。

### 步骤 4：触发编译

1. 打开仓库 **Actions** 标签页
2. 左侧选择 **Build FanRen Unsigned IPA (with Cheat Menu)**
3. 点击 **Run workflow** → 确认
4. 首次编译约 30–60 分钟（Unity 导入 + IL2CPP），耐心等待

### 步骤 5：下载 IPA

编译完成后有两种下载方式：

- **Release 页**：仓库首页右侧 Releases → `fanren-ipa-latest` → 下载 `FanRenCheat-unsigned.ipa`
- **Artifact**：Actions 运行记录页底部 Artifacts → `FanRenCheat-unsigned-ipa`

---

## 三、自签安装 IPA

未签名 IPA 不能直接装到未越狱 iPhone，需要自行签名。任选一种：

| 方式 | 说明 | 有效期 |
|---|---|---|
| **AltStore / AltPal** | 电脑端用 Apple ID 自签，需保持证书 | 7 天续签 |
| **Sideloadly** | Windows/Mac 图形化自签，操作简单 | 7 天 |
| **爱思助手 / 兔兔助手** | 国内工具，一键签名安装 | 7 天 |
| **TrollStore（巨魔）** | 永久安装不续签，需 iOS 14.0–16.6.1 等特定版本 | 永久 |
| **企业/超级签名** | 付费渠道，稳定 | 视渠道 |

推荐：系统版本支持的话用 **TrollStore** 一劳永逸；否则用 **Sideloadly** 每周续签。

---

## 四、常见问题

**Q：编译失败提示 Unity license 相关错误？**
A：`UNITY_LICENSE` secret 没配对或过期。重新生成 `.ulf` 全文粘贴。

**Q：提示找不到 `originData.db`？**
A：原仓库 `FanRenData/` 目录应包含该数据库。若缺失，从原仓库单独下载放回。

**Q：macOS runner 不够用？**
A：`macos-14` 是 GitHub 托管 runner，有免费额度。若你有自己的 macOS runner（如之前用的 `xcode-27`），把 workflow 里 `runs-on: macos-14` 改成 `runs-on: xcode-27`。

**Q：游戏在 iOS 上闪退/无法存档？**
A：检查 `IOSDbPathFix.cs` 是否正确注入，以及 `StreamingAssets/FanRenData/originData.db` 是否打进包。查看 Xcode 构建日志里的 `[IOSDbPathFix]` 输出。

**Q：能编译 Android 版吗？**
A：可以，改 `targetPlatform: Android`，导出 APK 无需签名。需要的话我可以再写一份。

---

## 五、技术备注

- 原工程 Unity 版本：**2021.3.15f1c1**（workflow 已锁定该版本）
- 原工程脚本：C# + 1000+ Lua 文件（JYX2 框架）
- 数据库：`Mono.Data.Sqlite` 读写 `originData.db`，`_rw` 后缀表为可写存档表
- 修改器用反射访问私有连接，未修改原脚本，升级原工程时重新注入补丁即可
