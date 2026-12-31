# 署名与许可说明

本插件「dsh-pet-stock」是一个非官方的个人向 DSH 桌宠，使用社区同人角色 **DeepSeek 鲸鱼娘**（社区昵称“大肥鱼”）。

## 角色来源

- 角色原型：**上善无形**「溟月」。
- 蓝白女仆二设：**ZipZipPipe**。
- 社区图集：[DeepSeek 鲸鱼娘 · 角色图集](https://iphsiibl.github.io/deepseek-whale-girl-gallery/)（仓库：[Iphsiibl/deepseek-whale-girl-gallery](https://github.com/Iphsiibl/deepseek-whale-girl-gallery)）。
- 桌宠动作素材：**YunYueSama** 的 [codex-deepseek-pet](https://github.com/YunYueSama/codex-deepseek-pet) 项目。

角色形象按 [CC BY-NC-SA 4.0](https://creativecommons.org/licenses/by-nc-sa/4.0/deed.zh-hans) 授权：需要署名、**不得用于商业用途**、改编作品须以相同方式共享。本插件及其派生素材据此以 CC BY-NC-SA 4.0 发布。与深度求索（DeepSeek）官方无隶属或背书关系。

## 必须保留的素材署名

使用、展示或分发本插件及其派生作品时，请保留以下署名：

```text
作者：YunYueSama
仓库：https://github.com/YunYueSama/codex-deepseek-pet
```

本插件使用了上述仓库中的桌宠动作图集，**已作修改**：

- 来源文件（`assets/whale/v4/`）：
  - `idle-front-512.webp`：使用帧 0、1、2，用于待机与自动眨眼。
  - `dense-wave-512.webp`：使用帧 1、3、6、8、11、14、17、20、23、25、28、31，用于点击后的挥手动画。
  - `inbetween-jump-512.webp`：使用帧 13、19、21、23、27、31，用于拖拽时的“被拎起”和松手后的落地区间。
- 处理方式：按源仓库 `manifest.v4.json` 的图集网格定位、裁切并等比缩放为 212×256 的透明图像，再保存为透明 PNG。这 21 帧保存在本包的 `assets/pet-png/` 中，随插件分发，供原生桌宠窗口读取。
- 插件图标：由 `idle-front-512.webp` 第 0 帧的头部区域裁切并等比缩放为透明 PNG（`icon.png`），没有另外绘制角色。
- 动画时间轴参考该仓库 `manifest.v4.json` 中 `wave`、`jump`、`land` 片段，并将相邻重复帧的时长合并；界面部分的待机、点击、拖拽、落地和纯数字浮层由本插件重新编排。
- 本插件未复制或修改该仓库的源代码，只使用上述动作图集并进行裁切、缩放和桌面交互编排。

YunYueSama 对其有权授权的新增贡献适用《大肥鱼项目署名许可 1.0》，全文见 [`licenses/YunYueSama-ATTRIBUTION-1.0.txt`](licenses/YunYueSama-ATTRIBUTION-1.0.txt)，第三方权利边界见 [`licenses/YunYueSama-ASSET_LICENSE.md`](licenses/YunYueSama-ASSET_LICENSE.md)。该许可不替代底层角色设计可能需要的授权；角色设计仍按 CC BY-NC-SA 4.0 处理。

## 本项目许可

本插件的原创代码、文档与界面编排以 CC BY-NC-SA 4.0 发布，全文见 [`licenses/CC-BY-NC-SA-4.0.txt`](licenses/CC-BY-NC-SA-4.0.txt)。原生桌宠 `native/PetStock.cs` 及其编译产物 `native/PetStock.exe` 是本项目代码，使用系统自带的 .NET Framework 4.x WPF，不随包分发第三方库；DSH 等保持各自许可。公开行情数据来自腾讯行情接口，仅用于展示，不构成投资建议。

私人使用时，请保留本说明及 `licenses/` 目录下的许可文本。
