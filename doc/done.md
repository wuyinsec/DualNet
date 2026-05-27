# done.md

## 2026-05-27 仓库发布准备：关于页增加 GitHub 项目主页
- 需求来源：用户要求在 GitHub 中新建项目仓库，并把仓库链接放在软件“关于”窗口的合适位置，补充合适说明。
- 完成内容：关于窗口新增“项目主页”卡片，展示 `https://github.com/wuyinsec/DualNet`，说明可用于查看源码、反馈问题和跟踪后续版本，并支持点击打开系统默认浏览器。
- 完成内容：新增 `README.md`，用于 GitHub 仓库首页展示 DualNet 定位、功能边界、技术栈和构建/发布命令。
- 完成内容：完善 `.gitignore`，排除 `.tmp_build/`、`.tmp_pdf_pages/`、`publish/` 等构建与临时输出，避免推送无关产物。
- 涉及文件：`src/DualNet/Views/InfoWindow.xaml.cs`、`.gitignore`、`README.md`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-github-about` 通过，0 警告，0 错误。
- Git 结果：本地仓库已初始化，默认分支为 `main`，首个提交信息为 `Initial DualNet project`，远程地址已配置为 `https://github.com/wuyinsec/DualNet.git`。
- GitHub 结果：用户已在浏览器中创建远程仓库 `https://github.com/wuyinsec/DualNet`；远程初始提交只包含 GitHub 自动生成的 `README.md`，后续将合并远程初始提交并推送本地完整项目。
- 注意事项：本轮不修改网卡配置、路由写入、连接检测、启停回滚、托盘和系统设置逻辑。

## 2026-05-27 文案优化：更新日志合并与使用教程重写
- 需求来源：用户反馈更新日志显得过于频繁，使用教程说明不清楚，需要简化合并，并体现从 2026-05-10 开始持续开发。
- 完成内容：应用内更新日志改为 7 个阶段版本，从 2026-05-10 项目启动到 2026-05-27 测试包与品牌整理，合并小改动，减少开发流水感。
- 完成内容：重写文档版和应用内使用教程，按“选模式、配方案、填检测目标、启用关闭、看状态、排查、系统配置”的实际使用顺序说明。
- 涉及文件：`src/DualNet/Services/ReleaseNoteService.cs`、`src/DualNet/Views/InfoWindow.xaml.cs`、`doc/USER_GUIDE.md`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v69-docs-release-notes` 通过，0 警告，0 错误。
- 验证结果：第一次发布时旧目录中的 `DualNet.exe` 正被运行进程占用，未强制结束进程；先发布到 `publish\DualNet-win-x64-v69`，进程退出后已同步更新默认发布目录 `publish\DualNet-win-x64` 和压缩包 `publish\DualNet-win-x64.zip`。
- 验证结果：`dotnet publish` 成功；发布版 EXE 可提取 32x32 自定义图标；默认发布包已生成 SHA256 校验值。
- 注意事项：本轮只调整说明文案、文档和重新打包，不点击真实启用/关闭，不写入网卡、路由或 DNS。

## 2026-05-27 发布打包：Windows x64 自包含单文件包
- 需求来源：用户要求直接打包一个 Windows 64 位版本，用于分享给别人测试，且对方不一定安装 .NET。
- 完成内容：使用 Release + `win-x64` + `--self-contained true` + `PublishSingleFile=true` 发布，生成单文件 `DualNet.exe`。
- 完成内容：发布目录为 `publish\DualNet-win-x64`，分享压缩包为 `publish\DualNet-win-x64.zip`。
- 验证结果：`dotnet publish` 成功；发布目录仅包含 `DualNet.exe`；`ExtractAssociatedIcon` 可从发布版 EXE 提取到 32x32 自定义图标；已生成 SHA256 校验值。
- 注意事项：本次没有点击真实启用/关闭，不写入网卡、路由或 DNS；发布包未做代码签名，首次在其他电脑运行可能出现 Windows SmartScreen 提醒。

## 2026-05-27 打包修复：为 DualNet.exe 嵌入品牌图标
- 需求来源：用户反馈资源管理器中的 `DualNet.exe` 仍显示默认程序图标，并确认使用现有 DualNet 品牌图标，同时在项目文件夹保留一份图标。
- 完成内容：新增多尺寸 Windows ICO 图标，工程内路径为 `src/DualNet/Assets/DualNet.ico`，项目根目录同步保留 `DualNet.ico`。
- 完成内容：在 `src/DualNet/DualNet.csproj` 中设置 `ApplicationIcon`，让构建输出的 `DualNet.exe` 嵌入该图标。
- 涉及文件：`DualNet.ico`、`src/DualNet/Assets/DualNet.ico`、`src/DualNet/DualNet.csproj`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v67-app-icon` 通过，0 警告，0 错误；`ExtractAssociatedIcon` 可从构建输出的 `DualNet.exe` 提取到 32x32 图标。
- 注意事项：本轮只调整图标和打包配置，不点击真实启用/关闭，不写入网卡、路由或 DNS；Windows 资源管理器可能缓存旧图标，查看新构建目录通常最直观。

## 2026-05-27 UI 原型：生成 Figma 可导入设计画板
- 需求来源：用户要求将 DualNet 软件原型设计画到 Figma。
- 执行情况：已创建 Figma 设计文件 `DualNet 中文一比一原型`，并写入中文原型画板。
- Figma 文件：`https://www.figma.com/design/YxkYxoohRydXd2o5i9eDOE`
- 完成内容：Figma 中已生成主窗口深色未启用、浅色已连接、深色处理中、设置菜单、方案配置、系统配置、启停进度和诊断工具窗口。
- 完成内容：原型按当前 WPF 小窗口结构还原，主窗口尺寸保持 330 x 500，文案使用中文，配色按深色/浅色主题和电源键状态区分。
- 本地辅助文件：`doc/ui-prototypes/figma-dualnet-prototype.svg`、`doc/ui-prototypes/figma-dualnet-prototype-spec.md`。
- 注意事项：Figma 写入成功；后续尝试读取元数据/截图时触发 Figma Starter 计划 MCP 调用次数限制，无法在本轮继续拉取截图复核。本次未修改 WPF 应用代码，未执行真实网络启用/关闭。

## 2026-05-24 UI 修复：主按钮随权限提示隐藏自动居中放大

- 需求来源：用户反馈当“需要管理员权限”提示块不显示时，主按钮仍停留在紧凑位置，页面中下方空白过大。
- 完成内容：主按钮根据 `RestartAdminVisibility` 自适应布局；权限提示显示时保持 126 高度紧凑状态，提示隐藏时跨入中间可用区域并垂直居中。
- 完成内容：提示隐藏时同步放大电源键、光晕、处理中旋转环、主文案和副文案，使页面视觉重心更稳定。
- 涉及文件：`src/DualNet/Views/MainWindow.xaml`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v66-action-auto-center` 通过，0 警告，0 错误。
- 注意事项：本轮只调整首页布局和按钮尺寸，不点击真实启用/关闭，不写入网卡、路由或 DNS。

## 2026-05-24 UI 修复：移除主按钮外层矩形框

- 需求来源：用户反馈首页电源按钮外侧的大圆角矩形框不需要。
- 完成内容：主按钮外层改为透明点击区域，取消整块区域的底色、边框和状态换色。
- 完成内容：保留中间电源键、呼吸光晕、处理中旋转环、文字和原有点击命令。
- 涉及文件：`src/DualNet/Views/MainWindow.xaml`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v65-no-action-frame` 通过，0 警告，0 错误。
- 注意事项：本轮只调整 UI，不点击真实启用/关闭，不写入网卡、路由或 DNS。

## 2026-05-24 UI 打磨：全局微交互质感增强

- 需求来源：用户希望从软件设计全局考虑，增强其它地方交互，让软件整体更丝滑。
- 完成内容：主题层增加窗口打开短淡入，统一按钮悬停、边框和按压反馈，菜单增加轻量阴影，表格行增加悬停高亮。
- 完成内容：输入框和下拉框增加悬停/聚焦高亮，下拉框展开时箭头状态变化；复选框改为统一圆角样式，避免系统默认控件突兀。
- 完成内容：配置窗口的内网/外网折叠编辑区展开时增加淡入和轻微上滑，可点击配置卡片悬停时有反馈。
- 涉及文件：`src/DualNet/Themes/DarkTheme.xaml`、`src/DualNet/Views/ConfigWindow.xaml`、`src/DualNet/Views/ConfigWindow.xaml.cs`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v64-interactions` 通过，0 警告，0 错误。
- 注意事项：本轮只做 UI 微交互，不新增功能，不点击真实启用/关闭，不写入网卡、路由或 DNS。

## 2026-05-24 UI 修复：电源键主按钮动态光晕

- 需求来源：用户反馈正式 WPF 主按钮缺少已确认 HTML 原型里的外围动态效果。
- 完成内容：主操作按钮新增柔光面、呼吸光环和处理中旋转虚线环；未启用态使用淡蓝方向，已连接态跟随强调色，处理中跟随等待色。
- 完成内容：动效限制在按钮内部固定视觉层，保留主按钮原有 `ToggleDualModeCommand`、处理中禁用逻辑、遮罩和启用/关闭进度窗口。
- 涉及文件：`src/DualNet/Views/MainWindow.xaml`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v63-power-halo` 通过，0 警告，0 错误。
- 注意事项：本轮只做 UI 动效和文档更新，未点击真实启用/关闭，不写入网卡、路由或 DNS；需要用户打开正式窗口确认动效观感。

## 2026-05-24 UI 修复：主操作区凸显与设置菜单合并

- 需求来源：用户反馈主按钮被状态卡遮盖且不够明显，应作为首页最主体操作；同时指出设置菜单中相似功能重复，需要合并。
- 问题原因：主窗口 330 x 460 时，状态卡摘要、主按钮、管理员提示和底部状态同时占用纵向空间，主按钮被压缩到中间区域，视觉层级不够高。
- 完成内容：主窗口保持 330 宽度，高度调整为 500；状态卡移除首页“守护”行并压缩间距，减少对主操作区的挤压。
- 完成内容：启停按钮改为完整主操作区，圆形电源键从 64 增大到 76，按钮区域增加独立边界、状态底色和更醒目的文字。
- 完成内容：设置菜单合并分组为“外观 / 诊断工具 / 帮助”；调试日志、网络检测、方案推荐、DNS 诊断归入诊断工具，使用教程、更新日志、关于归入帮助。
- 涉及文件：`src/DualNet/Views/MainWindow.xaml`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/USER_GUIDE.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v62-action-layout-menu` 通过，0 警告，0 错误。
- 注意事项：本轮只调整 UI 和菜单分组，未点击真实启用/关闭，不写入网卡、路由或 DNS。

## 2026-05-24 自查修复：电源键按钮对比度与死代码

- 检查结论：v60 电源键按钮功能绑定正确，但浅色主题已连接态为蓝色按钮时，电源图标仍使用深色主文本刷，存在对比度不足风险。
- 检查结论：`PrimaryActionGlyph` 已不再被主窗口使用，继续保留会让后续维护误以为旧按钮图标仍生效。
- 完成内容：电源图标改为按状态切换颜色，已连接态使用 `PrimaryButtonTextBrush`，处理中回到主文本色，保证深浅主题下可见。
- 完成内容：深色未启动态按钮底色从灰蓝灰调整为更明确的淡蓝暗色，增强“可点击”感；浅色未启动态保持淡蓝。
- 完成内容：移除 `PrimaryActionGlyph` 死代码和对应属性通知；关闭成功时在 `DisableDualModeAsync` 内同步恢复按钮说明为“应用当前方案”。
- 涉及文件：`src/DualNet/Views/MainWindow.xaml`、`src/DualNet/ViewModels/MainViewModel.cs`、`src/DualNet/Themes/DarkTheme.xaml`、`src/DualNet/Services/AppThemeService.cs`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v61-review-polish` 通过，0 警告，0 错误。
- 注意事项：本轮未点击真实启用/关闭，不写入网卡、路由或 DNS。

## 2026-05-24 UI 落地：电源键式启停按钮

- 需求来源：用户确认 HTML 原型方案 4 的电源键式启停按钮，要求直接实现到正式应用，并注意功能是否受影响。
- 完成内容：主窗口启停按钮从系统开关式改为居中圆形电源键式，中心使用 WPF 矢量路径图标，不依赖字体字符。
- 完成内容：按钮文案改为“点我启动 / 应用当前方案”“点我关闭 / 恢复启用前状态”“正在处理 / 请稍候，不要关闭”。
- 完成内容：保留原 `ToggleDualModeCommand`、`IsOperationBusy` 禁用逻辑、遮罩和启用/关闭进度窗口；本轮不改网卡配置、路由写入、连接检测和回滚流程。
- 完成内容：启动时如果读取到上次启用会话，按钮会显示“点我关闭 / 恢复启用前状态”，避免已连接状态下出现启动提示。
- 涉及文件：`src/DualNet/Views/MainWindow.xaml`、`src/DualNet/ViewModels/MainViewModel.cs`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/USER_GUIDE.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v60-power-action` 通过，0 警告，0 错误；静态检查确认主按钮仍绑定 `ToggleDualModeCommand`，处理中仍依赖 `IsOperationBusy`。
- 注意事项：本轮未点击真实启用/关闭，不写入网卡、路由或 DNS；需要用户打开应用确认按钮观感和状态文案。

## 2026-05-24 UI 原型：方案 4 居中电源键文案精简

- 需求来源：用户指出方案 4 的电源按钮区域显示仍怪，希望只保留一个居中按钮、去掉外框，同时保留类似“点击启用当前方案”的提示但要更精简易懂。
- 完成内容：方案 4 的电源键区域去掉外层边框、底色和阴影，只保留居中的拟态电源按钮与柔光动效。
- 完成内容：按钮中心从字体字符改为稳定 SVG 电源图标，避免不同系统字体下显示成方块或空心缺失。
- 完成内容：按钮下方恢复两行短提示：未启用为“点我启动 / 应用当前方案”，已连接为“点我关闭 / 恢复启用前状态”，处理中为“正在处理 / 请稍候，不要关闭”。
- 完成内容：未启动态配色从偏灰调整为淡蓝可点击感，已连接态继续使用青绿色，处理中保持低饱和琥珀/灰蓝提示等待。
- 涉及文件：`doc/ui-prototypes/main-window-action-options.html`、`doc/requirements.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：已通过本地浏览器预览检查，确认方案 4 电源区域未被裁切，外框为 0，SVG 图标存在；未启用态显示“点我启动”，已连接态显示“点我关闭”。

## 2026-05-24 UI 原型：方案 4 拟态动态电源键

- 需求来源：用户希望仅修改 HTML 原型，按既定淡蓝配色完善方案 4，并让按钮具备动态效果和拟态化质感。
- 完成内容：方案 4 的电源键区域改为淡蓝/青绿色拟态底座，增加软阴影、浮起、按压和柔光背景。
- 完成内容：启用态增加轻微呼吸光圈；处理中状态增加旋转环和脉冲效果；浅色模式下按钮使用淡蓝玻璃感配色。
- 涉及文件：`doc/ui-prototypes/main-window-action-options.html`、`doc/todo.md`、`doc/done.md`。
- 验证结果：已进行文件级检查，确认原型包含 `powerBreathLight`、`powerBusySpin` 和浅色方案 4 样式；本轮未修改 WPF 正式界面。

## 2026-05-24 UI 落地：方案 B 开关式启停按钮

- 需求来源：用户确认喜欢方案 B，并要求启停按钮稍微大一点，浅色模式下按钮演示呈淡蓝色。
- 完成内容：主窗口状态卡右上角从模式徽标改为“方案配置”按钮，点击后打开当前方案配置。
- 完成内容：当前模式移动到方案摘要第一行右侧，作为右对齐徽标展示，不新增摘要行，避免 330 x 460 小窗被撑高。
- 完成内容：启停按钮改为系统开关式布局，高度调整为 68；左侧展示动作文字和说明，右侧展示开关轨道和圆形滑块。
- 完成内容：浅色主题的未启用按钮底色从灰色改为淡蓝色；HTML 原型中的方案 B 同步加大并改为淡蓝演示。
- 涉及文件：`src/DualNet/Views/MainWindow.xaml`、`src/DualNet/Services/AppThemeService.cs`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/ui-prototypes/main-window-action-options.html`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v59-switch-action` 通过，0 警告，0 错误。
- 注意事项：本轮未点击真实启用/关闭，不写入网卡、路由或 DNS；需要用户打开应用确认深色/浅色下的实际观感。

## 2026-05-24 UI 原型：模式位置与启用按钮方案

- 需求来源：用户希望把当前模式移动到状态摘要内红框位置，原位置保留“方案配置”按钮，并重新设计观感更成熟的启用按钮。
- 完成内容：新增 `doc/ui-prototypes/main-window-action-options.html`，提供 4 套可选主界面方案：“状态卡 + 稳态主按钮”“系统开关式”“紧凑命令条”“VPN 电源键式”。
- 完成内容：每套方案都遵守同一信息结构：状态卡右上角为“方案配置”，当前模式放到摘要区右侧；按钮覆盖待启用、已连接、处理中三种状态，并支持深色/浅色预览切换。
- 文档处理：已在 `doc/requirements.md` 记录为待确认 UI 变更候选，在 `doc/todo.md` 追加“用户确认后落地 WPF 主窗口”。
- 验证结果：已进行文件级检查，确认原型包含 4 套方案、4 个“方案配置”按钮和 4 个模式徽标；本轮未修改正式 WPF 源码，未执行真实启用/关闭网络操作。

## 2026-05-24 UI 重构：窄版小窗与分类系统配置

- 需求来源：用户确认主窗口需要更小、更窄，并指出新增功能后频繁显示不全，要求先形成合理自适应方案再执行。
- 设计结论：主窗口应作为固定小工具，只承载状态、方案摘要、启停按钮和底部连通状态；诊断和高级功能应进入齿轮菜单、托盘菜单或独立窗口。配置类窗口应使用固定 Header、可滚动 Content、固定 Footer。
- 完成内容：主窗口从 390 x 500 重构为 330 x 460 窄版单列布局，状态信息由并排卡片改为纵向标签和值，避免窄窗口文本拥挤。
- 完成内容：首页继续保留齿轮菜单入口，但不再承载功能卡片；底部连通状态固定完整显示。
- 完成内容：系统配置窗口改为分类设置页，分为“常规 / 关闭 / 自动化”，各分类内容独立滚动，保存/取消按钮固定。
- 完成内容：应用内更新日志新增 0.6.3“窄版小窗与分类设置”。
- 涉及文件：`src/DualNet/Views/MainWindow.xaml`、`src/DualNet/Views/SystemSettingsWindow.xaml`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v58-layout-system-settings` 通过，0 警告，0 错误。
- 注意事项：本轮未点击启用/关闭，不写入真实网卡、路由或 DNS；需要用户实际打开确认窄版窗口和分类系统配置的视觉效果。

## 2026-05-24 UI 修复：首页去工具箱与连通状态显示

- 需求来源：用户反馈不需要首页工具箱区域，并指出当前底部连通状态显示不出来。
- Bug 原因：主窗口固定 390 x 570，工具箱区域占用三行按钮和标题空间，底部连通状态条被挤到窗口边缘，导致状态文本只能显示一部分。
- 完成内容：移除首页工具箱区域，保留状态卡、启停按钮、管理员提示和底部连通状态。
- 完成内容：网络检测、方案推荐、DNS 诊断、调试日志和使用教程入口继续保留在齿轮菜单中，避免丢失功能。
- 完成内容：主窗口高度从 570 收回到 500，底部连通状态条固定完整展示。
- 完成内容：应用内更新日志新增 0.6.2“首页去工具箱与状态条修复”。
- 涉及文件：`src/DualNet/Views/MainWindow.xaml`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v57-no-toolbox` 通过，0 警告，0 错误。
- 注意事项：本轮未点击启用/关闭，不写入真实网卡、路由或 DNS；需用户打开新构建确认底部状态条实际显示效果。

## 2026-05-24 功能收尾：安全脚本钩子

- 需求来源：用户要求继续完成剩余未做功能；todo 中仅剩可实现功能项为启用前/启用后脚本钩子。
- 完成内容：`AppSettings` 新增脚本钩子开关，以及启用前、启用后、关闭后三个脚本路径，继续保存到 `%APPDATA%\DualNet\app-settings.json`。
- 完成内容：新增 `ScriptHookService`，仅支持 `.ps1`、`.cmd`、`.bat`、`.exe` 完整本地路径，执行输出写入调试日志，30 秒超时自动停止。
- 完成内容：系统配置窗口新增“脚本钩子（高级）”，支持手填或选择本地脚本，保存时校验路径和扩展名。
- 完成内容：启用流程接入启用前脚本，失败时取消继续写入；启用后和关闭后脚本作为可选收尾动作，失败只提示和记录，不反向打乱已完成网络状态。
- 完成内容：应用内更新日志和使用教程补充脚本钩子说明。
- 涉及文件：`src/DualNet/Models/AppSettings.cs`、`src/DualNet/Services/ScriptHookService.cs`、`src/DualNet/ViewModels/MainViewModel.cs`、`src/DualNet/Views/SystemSettingsWindow.xaml`、`src/DualNet/Views/SystemSettingsWindow.xaml.cs`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/USER_GUIDE.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v56-script-hooks` 通过，0 警告，0 错误。
- 注意事项：本轮未点击真实启用/关闭，不写入网卡、路由或 DNS；脚本执行效果需用户用自定义测试脚本复测。

## 2026-05-24 自测重构：紧凑主界面与弹窗打开逻辑收束

- 需求来源：用户要求重新检查代码是否还有设计不合理处，直接重构，并希望整体 UI 再小一点。
- 检查结论：v54 工具台方向正确，但 420 x 620 对常驻网络小工具仍偏大；主窗口多个弹窗入口重复设置 Owner 并调用 ShowDialog，后续维护成本偏高。
- 完成内容：主窗口从 420 x 620 收紧到 390 x 570，保留状态卡、启停按钮、工具箱和底部检测状态。
- 完成内容：同步压缩状态卡、工具箱按钮、主按钮、权限提示和底部状态栏的字号、间距与卡片 padding，减少占屏。
- 完成内容：新增 `ShowOwnedDialog(Window window)`，方案配置以外的弹窗入口统一复用，减少重复代码。
- 完成内容：应用内更新日志新增 0.6.0“紧凑工具台与代码收束”。
- 涉及文件：`src/DualNet/Views/MainWindow.xaml`、`src/DualNet/Views/MainWindow.xaml.cs`、`src/DualNet/Themes/DarkTheme.xaml`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v55-compact` 通过，0 警告，0 错误；启动 `.tmp_build\DualNet-v55-compact\DualNet.exe` 冒烟测试，进程可启动并保持响应。
- 注意事项：本轮未点击启用/关闭，不写入真实网卡、路由或 DNS；紧凑后仍需用户重点确认非管理员权限提示出现时是否拥挤。

## 2026-05-23 UI 改进：主界面成熟工具台改版

- 需求来源：用户反馈 UI 仍不像成熟工具，希望参考优秀作品进一步改进。
- 参考结论：成熟网络工具通常优先展示 profile/方案状态，把诊断能力组织成工具箱，并保持高密度、可扫描的信息层级；DualNet 旧版主界面入口过多藏在齿轮菜单中，首页更像单按钮状态页。
- 完成内容：主窗口从 340 x 500 调整为 420 x 620，保持固定小工具定位，但信息密度更接近桌面工具控制台。
- 完成内容：首页状态卡集中展示连接状态、当前模式、方案、网卡、默认出口、内网路由、检测目标和路由守护状态。
- 完成内容：首页新增“工具箱”，直接进入方案配置、网络检测、方案推荐、DNS 诊断、调试日志和使用教程；齿轮菜单保留高级入口。
- 完成内容：新增 `DashboardCardStyle`、`StatusBadgeStyle`、`MetricTileStyle`、`DashboardToolButtonStyle` 等主界面样式，减少旧版大卡片和单按钮带来的玩具感。
- 涉及文件：`src/DualNet/Views/MainWindow.xaml`、`src/DualNet/Themes/DarkTheme.xaml`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v54-dashboard` 通过，0 警告，0 错误；启动 `.tmp_build\DualNet-v54-dashboard\DualNet.exe` 冒烟测试，进程可启动并保持响应。
- 注意事项：本轮只验证启动和布局编译，未点击启用/关闭，不写入真实网卡、路由或 DNS；浅色/深色下的最终观感仍需用户实际打开确认。

## 2026-05-23 自测完善：诊断可读性与使用教程

- 需求来源：用户要求先帮忙测试设计是否到位，记录并完善问题，最后更新文档并给出新增功能使用教程。
- 自测结论：新增诊断功能能构建和启动，但存在四个易用性问题：菜单名偏技术化；网络检测有失败原因但缺少下一步建议；方案推荐展示数字分数不直观；新增功能没有统一教程入口。
- 完成内容：设置菜单中的新增入口调整为“网络检测 / 方案推荐 / DNS 诊断”，并新增“使用教程”入口。
- 完成内容：网络检测结果新增“建议”列，异常时提示重新选择网卡、检查 IPv4、改填 IP:端口、确认端口开放或打开诊断快照。
- 完成内容：方案推荐从数字分数改为高/中/低推荐度，并新增“下一步”列，明确只提示、不自动切换。
- 完成内容：新增应用内使用教程窗口，解释方案配置、启停、网络检测、方案推荐、DNS 诊断和诊断快照。
- 完成内容：新增文档版教程 `doc/USER_GUIDE.md`。
- 涉及文件：`src/DualNet/Models/ConnectivityMonitorResult.cs`、`src/DualNet/Models/EnvironmentRecommendation.cs`、`src/DualNet/Services/ConnectivityMonitorService.cs`、`src/DualNet/Services/EnvironmentRecommendationService.cs`、`src/DualNet/Views/ConnectivityMonitorWindow.xaml`、`src/DualNet/Views/EnvironmentRecommendationWindow.xaml`、`src/DualNet/Views/MainWindow.xaml`、`src/DualNet/Views/MainWindow.xaml.cs`、`src/DualNet/Views/InfoWindow.xaml.cs`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/USER_GUIDE.md`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v53-guide` 通过，0 警告，0 错误；启动 `.tmp_build\DualNet-v53-guide\DualNet.exe` 冒烟测试，进程可启动并保持响应。
- 注意事项：本轮未点击启用/关闭，不写入真实网卡、路由或 DNS；新增教程和诊断可读性仍建议用户按真实现场复测。

## 2026-05-23 功能增强：P2 只读诊断工具

- 需求来源：用户要求继续根据 todo 一次性完成所有计划，并记得自测。
- 完成内容：设置菜单新增“连通性监控”，按当前方案展示内外网目标、网关、检测类型、延迟和失败原因，检测过程只读，不写系统网络配置。
- 完成内容：新增 `NetworkProbeService` 和 `ConnectivityMonitorService`，轻量支持 HTTP/HTTPS 请求、TCP 端口和 Ping 检测，并按配置网卡源 IP 进行探测。
- 完成内容：设置菜单新增“环境推荐”，根据当前网卡、网关、IP 网段、网卡名称和 Wi-Fi SSID 对已有方案评分推荐；只提示，不自动切换。
- 完成内容：设置菜单新增“DNS 提示”，解释双网下 DNS 顺序、内网域名和公网域名慢的风险，明确当前不写 hosts、NRPT 或系统 DNS 策略。
- 完成内容：三个诊断窗口的分析和探测均后台执行，避免读取网卡或网络请求期间卡住 UI。
- 涉及文件：`src/DualNet/Models/ConnectivityMonitorResult.cs`、`src/DualNet/Models/EnvironmentRecommendation.cs`、`src/DualNet/Models/DnsStrategyInsight.cs`、`src/DualNet/Services/NetworkProbeService.cs`、`src/DualNet/Services/ConnectivityMonitorService.cs`、`src/DualNet/Services/EnvironmentRecommendationService.cs`、`src/DualNet/Services/DnsStrategyService.cs`、`src/DualNet/Views/ConnectivityMonitorWindow.xaml`、`src/DualNet/Views/ConnectivityMonitorWindow.xaml.cs`、`src/DualNet/Views/EnvironmentRecommendationWindow.xaml`、`src/DualNet/Views/EnvironmentRecommendationWindow.xaml.cs`、`src/DualNet/Views/DnsStrategyWindow.xaml`、`src/DualNet/Views/DnsStrategyWindow.xaml.cs`、`src/DualNet/Views/MainWindow.xaml`、`src/DualNet/Views/MainWindow.xaml.cs`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v52-diagnostics` 通过，0 警告，0 错误；启动 `.tmp_build\DualNet-v52-diagnostics\DualNet.exe` 冒烟测试，进程可启动并保持响应。
- 注意事项：本轮未点击启用或关闭，不写入真实网卡、路由或 DNS；新增窗口需要用户在真实网络环境下检查诊断信息是否符合现场预期。

## 2026-05-23 功能调整：开机自启动设置与复测清单移除

- 需求来源：用户要求去掉复测清单，并在系统配置中新增开机自启动设置且实现真实功能。
- 完成内容：设置菜单移除“复测清单”入口，同时删除应用内复测清单窗口工厂方法，避免后续误用。
- 完成内容：`AppSettings` 新增 `StartWithWindows` 字段，继续保存到 `%APPDATA%\DualNet\app-settings.json`。
- 完成内容：系统配置窗口新增“开机时自动启动 DualNet”选项，保存时写入或删除当前用户 Windows 启动项。
- 完成内容：新增 `StartupService`，使用 `HKCU\Software\Microsoft\Windows\CurrentVersion\Run` 的 `DualNet` 值实现自启动，不需要管理员权限。
- 完成内容：应用启动时根据系统配置同步启动项，程序路径变化后可修正注册表中的启动路径。
- 涉及文件：`src/DualNet/Models/AppSettings.cs`、`src/DualNet/Services/StartupService.cs`、`src/DualNet/Views/SystemSettingsWindow.xaml`、`src/DualNet/Views/SystemSettingsWindow.xaml.cs`、`src/DualNet/Views/MainWindow.xaml`、`src/DualNet/Views/MainWindow.xaml.cs`、`src/DualNet/Views/InfoWindow.xaml.cs`、`src/DualNet/App.xaml.cs`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v51-startup` 通过，0 警告，0 错误；启动 `.tmp_build\DualNet-v51-startup\DualNet.exe` 冒烟测试，进程可启动并保持响应。
- 注意事项：未在本机手动切换开机自启动，以免改动用户真实登录启动项；该功能需用户在系统配置中勾选保存后复测。

## 2026-05-23 功能增强：移除刷新按钮与托盘快速操作

- 需求来源：用户认为主界面设置旁边的刷新按钮没有必要，并要求继续按 todo 推进。
- 完成内容：移除主窗口右上角刷新按钮，并删除 `MainViewModel` 中对应的刷新命令和轻量刷新方法，避免误导用户以为会执行网络检测。
- 完成内容：托盘右键菜单改为打开时动态生成，显示当前 DualNet 状态。
- 完成内容：托盘菜单新增快速启用/关闭 DualNet、打开诊断日志、切换最近方案；退出仍沿用已有安全退出路径，启用状态下会先尝试关闭回滚。
- 完成内容：托盘切换最近方案仅在未启用且未处理中可用，已启用或正在写入配置时禁用，避免会话状态和当前方案记录不一致。
- 涉及文件：`src/DualNet/Views/MainWindow.xaml`、`src/DualNet/ViewModels/MainViewModel.cs`、`src/DualNet/Services/TrayIconService.cs`、`src/DualNet/App.xaml.cs`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v47-tray` 通过，0 警告，0 错误；启动 `.tmp_build\DualNet-v47-tray\DualNet.exe` 冒烟测试，进程可启动并保持响应。
- 注意事项：未通过托盘实际点击“启用/关闭”，避免在当前环境中写入真实网卡或路由配置；该路径复用主按钮现有启停流程。

## 2026-05-23 体验优化：界面精修与方案选中导出

- 需求来源：用户反馈整体界面仍不够美观，窗口宽度略大；方案导出需要支持单个或指定几个配置导出。
- 完成内容：重调深色/浅色主题基础色，收紧卡片圆角、按钮高度、输入框和阴影层级，让各窗口视觉更统一。
- 完成内容：主窗口宽度从 360 收紧到 340；配置窗口、系统配置窗口、方案列表和启停进度窗口同步收紧边距或宽度。
- 完成内容：启停进度窗口改为小型圆角窗口，保留状态图形、步骤列表、进度条和日志；成功后自动关闭，失败时保留查看。
- 完成内容：方案列表新增勾选框，支持“导出选中”；每个方案卡片新增“导出”；顶部保留“导出全部”和“备份”。
- 涉及文件：`src/DualNet/Themes/DarkTheme.xaml`、`src/DualNet/Services/AppThemeService.cs`、`src/DualNet/Views/MainWindow.xaml`、`src/DualNet/Views/OperationProgressWindow.xaml`、`src/DualNet/Views/OperationProgressWindow.xaml.cs`、`src/DualNet/Views/ProfileListWindow.xaml`、`src/DualNet/Views/ProfileListWindow.xaml.cs`、`src/DualNet/ViewModels/SiteProfileViewModel.cs`、`src/DualNet/Views/ConfigWindow.xaml`、`src/DualNet/Views/SystemSettingsWindow.xaml`、`src/DualNet/Services/ReleaseNoteService.cs`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v49-ui-export` 通过，0 警告，0 错误。
- 注意事项：本轮未关闭用户当前正在运行的 DualNet 进程；启动冒烟时检测到已有 DualNet 单实例进程，新的测试进程会立即退出，需用户关闭旧实例后再直接运行新构建复测视觉。

## 2026-05-23 Bug 修复与交互调整：单网公网检测误报和启停进度窗口

- Bug 现象：用户在单网模式下选择 Wi-Fi，检测目标为 `www.baidu.com`，首页显示已连接，但底部出现“单网检测异常”，并且状态详情仍停留在“正在检测当前方案的网络可达性”。
- 原因分析：单网模式此前强依赖绑定所选网卡源 IP 发起检测；如果源 IP 绑定失败、网卡 Id 变化或 DHCP 刚刷新，公网域名会被误报异常。底部状态详情在检测完成后没有更新为实际检测结果，造成“标题异常、详情仍在检测”的割裂体验。
- 修复内容：单网模式检测目标时保留绑定源 IP 优先逻辑，但绑定检测失败后增加一次不绑定源 IP 的系统默认出口兜底检测；双网模式仍保持严格按内外网网卡绑定检测，避免掩盖分流错误。
- 修复内容：连接检测完成后同步更新底部状态详情，显示检测结论和目标地址。
- 交互调整：取消启用前预检确认页调用，改为启用/关闭小型进度窗口，展示阶段、结果和日志；启用成功或关闭成功后自动关闭，失败时保留窗口便于查看原因。
- 涉及文件：`src/DualNet/Services/ConnectionCheckService.cs`、`src/DualNet/ViewModels/MainViewModel.cs`、`src/DualNet/Views/OperationProgressWindow.xaml`、`src/DualNet/Views/OperationProgressWindow.xaml.cs`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v48-progress` 通过，0 警告，0 错误；启动 `.tmp_build\DualNet-v48-progress\DualNet.exe` 冒烟测试，进程可启动并保持响应。
- 注意事项：本轮未真实点击启用写系统配置；单网公网域名误报需要用户在真实 Wi-Fi DHCP 场景复测。

## 2026-05-23 自测重构：启用流程稳定性和网卡刷新性能

- 检查结论：核心设计方向正确，但发现三个值得立即处理的工程问题：启用流程中部分 `netsh`/`route` 系统命令仍同步运行在 UI 线程；启用失败时若路由已写入但后续 metric/默认路由清理失败，可能只恢复网卡而没有统一清理已写路由；网卡刷新时每张网卡都会单独启动一次 `netsh interface ipv4 show interfaces` 读取 metric，多网卡环境会拖慢界面。
- 重构内容：启用流程中的网卡配置、路由应用和路由优先级调整改为 `Task.Run` 后台执行，保留原有执行顺序和阶段提示，减少遮罩转圈卡住。
- 重构内容：新增启用失败统一回滚逻辑，失败时先清理已应用路由，再恢复启用前网卡配置；只有路由清理和网卡恢复都成功后才清理启用会话。
- 重构内容：网卡 metric 读取改为一次执行 `netsh interface ipv4 show interfaces`，按接口索引匹配到所有网卡，避免刷新列表时为每张网卡重复启动命令。
- 重构内容：启停流程、连接检测和路由守护补充兜底异常日志，降低 fire-and-forget 异步任务静默失败的风险。
- 涉及文件：`src/DualNet/ViewModels/MainViewModel.cs`、`src/DualNet/Services/NetworkAdapterService.cs`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v47-refactor` 通过，0 警告，0 错误；启动 `.tmp_build\DualNet-v47-refactor\DualNet.exe` 冒烟测试，进程可启动并保持响应。
- 注意事项：本轮没有真实点击启用写系统网络配置；仍需要用户在真实双网环境复测外网速度、默认路由清理和启用/失败回滚时的界面流畅度。

## 2026-05-23 Bug 修复：双网外网仍慢的默认路由残留问题

- Bug 现象：用户真实复测后反馈双网模式下外网仍然慢，说明公网流量仍可能被内网默认路由影响。
- 原因分析：v37 已将双网策略调整为“外网唯一默认出口，内网只走显式静态路由”，但默认路由清理仍依赖当前内网网卡对象的 `Gateway` 字段。静态内网写入 `gateway=none` 后该字段可能为空，导致系统中残留的内网 `0.0.0.0/0` 活动默认路由没有被清理；DHCP 也可能在启用后重新下发内网默认路由。
- 修复内容：`RouteService.RemoveDefaultRoute()` 改为读取活动 IPv4 路由表，按接口索引/接口 IP 匹配属于内网网卡的所有 `0.0.0.0/0` 默认路由，逐条使用 `netsh ... store=active` 删除并复查。
- 修复内容：双网启用时在设置外网低 metric 后再次复查内网默认路由，若仍存在则继续清理；清理失败时不再静默显示已连接。
- 修复内容：路由漂移守护发现内网默认路由重新出现时，从只提示升级为自动尝试清理，并写入调试日志。
- 修复内容：预检页和更新日志补充新的默认路由清理说明。
- 涉及文件：`src/DualNet/Services/RouteService.cs`、`src/DualNet/ViewModels/MainViewModel.cs`、`src/DualNet/Services/NetworkPreflightService.cs`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v46` 通过，0 警告，0 错误；启动 `.tmp_build\DualNet-v46\DualNet.exe` 冒烟测试，进程可启动并保持响应。
- 注意事项：本轮未在用户真实双网环境点击启用；仍需要用户用诊断快照确认启用后内网接口不再保留 `0.0.0.0/0` 默认路由。若公网 IP 速度正常但域名仍慢，下一步应重点检查 DNS 顺序或内网 DNS 超时。

## 2026-05-21 主体功能：v38-v45 长期可用性增强

- 实现范围：按用户确认，不再受旧实现方式限制，直接完成 v38 至 v45 的核心能力。
- v38：新增启用前预检确认页，展示网卡配置、默认出口、内网路由、接口 metric、内网默认路由清理和检测目标；存在阻断风险时不允许继续启用。
- v39：双网方案支持多条内网路由规则，每行一条 CIDR 或 `/32`，可加备注；启用时逐条应用，失败会回滚本轮已应用路由。
- v40：调试日志规则测试升级为流量去向解释器，支持 IP、域名和 URL，展示解析 IP、命中规则、出口网卡、网关和 metric。
- v41：首页补充默认出口、内网路由、检测目标和路由守护状态，减少用户必须打开调试日志才能理解当前状态的问题。
- v42：诊断快照支持复制、导出和最近两次关键行对比。
- v43：双网启用后加入路由漂移守护，检测内网默认路由是否重新出现；当前先提示并记录日志，不自动修复。
- v44：配置页按基础信息、网卡配置、路由规则和检测目标重新组织，多路由规则输入框支持备注和错误定位。
- v45：方案列表支持搜索、复制、导入、导出、备份和锁定防误删。
- 涉及文件：`src/DualNet/Models/`、`src/DualNet/Services/`、`src/DualNet/ViewModels/MainViewModel.cs`、`src/DualNet/Views/`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v45` 通过，0 警告，0 错误；启动 `.tmp_build\DualNet-v45\DualNet.exe` 冒烟测试，进程可启动并保持响应。
- 注意事项：本轮未点击真实启用按钮，未写入本机网卡、路由或 DNS；多路由和路由守护仍需要用户在真实双网环境复测。

## 2026-05-21 文档维护：下一轮 todo 优先级重排

- 调整原因：用户确认可以参考同类成熟工具，并要求从易用性、界面美观和设计合理性出发，按实现优先级重新整理后续任务。
- 整理原则：先做真实现场安全性和可解释性，再做方案管理效率，最后做高级增强。
- 完成内容：在 `doc/todo.md` 新增“下一轮实现优先级（待用户确认）”，拆分为 P0、P1、P2 和暂缓/不做。
- 注意事项：该排序仍待用户确认，暂未写入 `doc/requirements.md` 作为正式需求变更。

## 2026-05-21 产品调研：同类成熟工具功能对比

- 调研范围：NetSetMan、TCP/IP Manager、Simple IP Config、NetRouteView、NETworkManager，以及 Microsoft 关于多默认网关、路由表和接口 metric 的官方说明。
- 结论：DualNet 不应扩展成大而全网络工具，核心定位应保持为“现场双网分流配置器 + 路由可解释诊断工具”。
- 可借鉴方向：多内网路由网段、启用前路由预检/差异预览、路由命中测试、诊断快照导出、方案导入导出/客户分组、托盘快速切换、连通性监控和路由漂移守护。
- 暂不建议方向：全局“外网不通自动走内网/内网不通自动走外网”、透明代理/VPN、驱动级流量接管、复杂域名分流。
- 文档处理：已在 `doc/todo.md` 中加入待确认候选项；本次未修改源码，未新增已确认需求。

## 2026-05-21 Bug 修复：双网模式外网慢和公网 IP 不通

- Bug 现象：用户真实测试双网模式时，内网速度正常，但外网特别慢，部分外网地址无法访问；其中一个不带域名的公网 IP 也无法访问。
- 原因分析：不带域名的公网 IP 无法访问，优先指向路由问题而不是 DNS。当前实现只通过接口 metric 期望公网默认走外网，但内网静态配置仍会写入内网默认网关，DHCP 内网也可能下发默认网关，导致 Windows 路由表中出现内网默认路由并抢公网流量。
- 方案定稿：双网模式采用成熟分流策略，外网是唯一默认出口；内网只通过显式静态路由命中，不做“失败后自动换网卡”。
- 修复内容：双网模式内网静态配置写入 IP/子网掩码时使用 `gateway=none`，不再把内网网关写成默认网关。
- 修复内容：内网配置中的网关仍保留，用作内网静态路由的下一跳。
- 修复内容：启用双网后清理内网网卡活动默认路由，避免 DHCP 内网默认网关抢走公网 IP 或公网域名流量。
- 涉及文件：`src/DualNet/Services/NetworkConfigurationService.cs`、`src/DualNet/Services/RouteService.cs`、`src/DualNet/ViewModels/MainViewModel.cs`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v37` 通过，0 警告，0 错误；启动 `.tmp_build\DualNet-v37\DualNet.exe` 冒烟测试，进程可启动并保持响应。

## 2026-05-20 Bug 修复：启用后连接检测过早误判

- Bug 现象：用户复测单网 Wi-Fi DHCP，检测目标为 `www.baidu.com`，但 DualNet 显示“单网检测异常”，并质疑是否拿内网 IP 去访问公网目标。
- 原因分析：单网模式检测绑定的是当前“网卡配置”所选网卡源 IP；截图中是 `wifi / 192.168.10.48`，不是双网模式的内网网卡。但启用后立即检测，DHCP、DNS 或默认路由刚刷新完成前的短暂不可用会被单次检测误判。
- 原因分析：上一版虽然增加了 HEAD 到 GET 的兜底，但 HEAD 和 GET 共用同一轮超时，HEAD 耗尽超时时 GET 仍可能无法真正执行。
- 修复内容：连接检测改为按所选网卡重新读取当前源 IP，并进行短暂重试；单网绑定当前“网卡配置”所选网卡，双网内网/外网分别绑定对应网卡。
- 修复内容：公网 URL/域名检测改为 GET 优先，并使用 `ResponseHeadersRead` 只读取响应头；HEAD 和 GET 使用独立方法超时。
- 修复内容：单网模式调试日志目标字段改为显示当前可见检测目标；应用内更新日志新增 0.4.3“连接检测重试修复”。
- 涉及文件：`src/DualNet/Services/ConnectionCheckService.cs`、`src/DualNet/ViewModels/MainViewModel.cs`、`src/DualNet/Services/ReleaseNoteService.cs`、`doc/requirements.md`、`doc/PROJECT_CONTEXT.md`、`doc/todo.md`、`doc/done.md`。
- 验证结果：`dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v36` 通过，0 警告，0 错误；启动 `.tmp_build\DualNet-v36\DualNet.exe` 冒烟测试，进程可启动并保持响应。

## 一、最近完成记录

### Bug 修复：公网域名检测误报异常

**日期：** 2026-05-20

**Bug 现象：**

- 用户反馈单网 Wi-Fi DHCP 下检测目标为 `www.baidu.com`，但启用后调试日志显示“连接检测 / 异常 / 单网检测异常”。
- 该目标是公网域名，应优先作为 HTTP/HTTPS 请求检测，而不是 Ping 检测。

**原因分析：**

- URL/域名检测会先尝试 HEAD，再尝试 GET。
- 旧实现中如果 HEAD 请求抛出异常，会直接让当前候选地址失败，GET 兜底不一定会执行。
- 部分公网网站可能不支持 HEAD、主动关闭连接，或对默认 .NET 请求头兼容性较差，因此会出现浏览器能访问但 DualNet 检测异常。

**修复内容：**

- `TryHttpMethodAsync` 改为单个方法独立容错，HEAD 异常后仍可继续尝试 GET。
- HTTP/HTTPS 检测请求增加 `User-Agent: DualNet/1.0` 和 `Accept: */*`。
- HTTP/HTTPS 检测超时从 3 秒放宽到 5 秒，连接超时从 2 秒放宽到 3 秒。
- 应用内更新日志新增 0.4.2“公网检测兼容性修复”。

**涉及文件：**

- src/DualNet/Services/ConnectionCheckService.cs
- src/DualNet/Services/ReleaseNoteService.cs
- doc/requirements.md
- doc/PROJECT_CONTEXT.md
- doc/todo.md
- doc/done.md

**验证结果：**

- `dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v35`：通过，0 警告，0 错误。
- 启动 `.tmp_build\DualNet-v35\DualNet.exe` 冒烟测试：进程可启动并保持响应。

---

### 体验优化：内网路由网段只在双网模式显示

**日期：** 2026-05-20

**问题反馈：**

- 用户反馈高级选项里的“内网目标范围”看起来没有意义。
- 截图场景为单网/DHCP 配置，此字段确实不会参与单网模式行为。

**原因分析：**

- 该字段实际用于双网模式生成内网分流静态路由，不是连接检测目标。
- 单网模式只写网卡配置，不写路由，因此显示该字段会造成误解。
- 新建方案默认填入 `192.168.0.0/16`，会阻止自动推导，并可能导致双网路由范围偏宽。

**完成内容：**

- 字段文案从“内网目标范围”改为“内网路由网段”。
- 单网模式下隐藏该字段。
- 新建方案和默认方案不再预填 `192.168.0.0/16`。
- 双网模式保存时，如果该字段留空，优先按当前内网网卡实际 IP 和子网掩码自动推导。
- 应用内更新日志新增 0.4.1“内网路由网段优化”记录。

**涉及文件：**

- src/DualNet/Views/ConfigWindow.xaml
- src/DualNet/Views/ConfigWindow.xaml.cs
- src/DualNet/Services/SiteProfileStore.cs
- src/DualNet/Services/ReleaseNoteService.cs
- doc/requirements.md
- doc/PROJECT_CONTEXT.md
- doc/todo.md
- doc/done.md

**验证结果：**

- `dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v34`：通过，0 警告，0 错误。
- 启动 `.tmp_build\DualNet-v34\DualNet.exe` 冒烟测试：进程可启动并保持响应。

---

### Bug 修复：DHCP 模式检测目标不可见

**日期：** 2026-05-20

**Bug 现象：**

- 用户反馈 DHCP 模式下配置的检测目标疑似不生效，调试日志里一直看到“正在检测当前方案的网络可达性”。
- 配置窗口截图中，网卡处于 DHCP，摘要显示“未获取 IP · 检测 www.baidu.com”，但检测目标输入框实际位于被隐藏的静态配置区域内。

**原因分析：**

- 检测目标被放在 `IntranetStaticGrid` / `InternetStaticGrid` 中。
- DHCP 勾选后静态 IP/DNS 区域会隐藏，导致检测目标也不可见、不可编辑。
- DHCP 摘要使用隐藏的静态 IP 输入框值，而不是当前网卡实际 IP，因此显示“未获取 IP”。

**修复内容：**

- 将内网/外网检测目标输入框移到 DHCP 复选框下方、静态 IP/DNS 网格外部。
- DHCP 和静态模式下均可编辑检测目标。
- DHCP 摘要改为使用当前网卡实际 IPv4。
- 应用内更新日志新增 0.4.0“DHCP 检测目标修复”记录。

**涉及文件：**

- src/DualNet/Views/ConfigWindow.xaml
- src/DualNet/Views/ConfigWindow.xaml.cs
- src/DualNet/Services/ReleaseNoteService.cs
- doc/requirements.md
- doc/PROJECT_CONTEXT.md
- doc/todo.md
- doc/done.md

**验证结果：**

- `dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v33`：通过，0 警告，0 错误。
- 启动 `.tmp_build\DualNet-v33\DualNet.exe` 冒烟测试：进程可启动并保持响应。

**说明：**

- 调试日志中的“阶段 / 进行中 / 正在检测当前方案的网络可达性”是阶段记录；如果后续出现“连接检测 / 异常”或“连接检测 / 成功”，表示检测流程已经结束。

---

### UI 修复：系统配置窗口显示不全

**日期：** 2026-05-20

**Bug 现象：**

- 用户反馈系统配置界面不合理，并且内容显示不全。
- 截图中“双网模式关闭行为”卡片下半部分被底部保存/取消按钮区域遮挡。

**原因分析：**

- 系统配置窗口固定为 420x360 且不可调整大小。
- 内容区使用普通 `StackPanel`，没有滚动能力。
- 两张设置卡片说明文案偏长，窗口高度不足时会挤到底部按钮区域。

**修复内容：**

- 系统配置窗口调整为 460x440，允许用户拉伸。
- 内容区改为 `ScrollViewer`，后续增加设置项也不会遮挡底部按钮。
- 单网/双网关闭行为说明压缩为短文案。
- 底部保存/取消按钮固定在窗口底部。
- 应用内更新日志新增 0.3.9“系统配置界面优化”记录。

**涉及文件：**

- src/DualNet/Views/SystemSettingsWindow.xaml
- src/DualNet/Services/ReleaseNoteService.cs
- doc/requirements.md
- doc/PROJECT_CONTEXT.md
- doc/todo.md
- doc/done.md

**验证结果：**

- `dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v32`：通过，0 警告，0 错误。
- 启动 `.tmp_build\DualNet-v32\DualNet.exe` 冒烟测试：进程可启动并保持响应。

---

### Bug 修复：诊断快照 IP 配置超时

**日期：** 2026-05-20

**Bug 现象：**

- 用户反馈调试日志的诊断快照中，`IP 配置` 一栏显示：
  - `> ipconfig /all`
  - `命令执行超时。`

**原因分析：**

- 诊断快照此前对 `netsh`、`route`、`ipconfig /all` 统一只等待 5 秒。
- 真实设备可能有 VPN、虚拟网卡、多 DNS 或较慢适配器查询，`ipconfig /all` 超过 5 秒并不罕见。
- 旧实现等进程退出后才读取输出，输出较多时也存在管道阻塞导致误判超时的风险。

**修复内容：**

- `ipconfig /all` 超时时间延长到 25 秒。
- `netsh interface ipv4 show interfaces` 和 `route print -4` 调整为 10 秒。
- stdout/stderr 改为异步读取，减少输出较多时卡住的概率。
- 超时提示增加实际等待秒数，便于判断环境慢还是命令异常。
- 应用内更新日志新增 0.3.8“诊断快照稳定性修复”记录。

**涉及文件：**

- src/DualNet/Services/NetworkDiagnosticsService.cs
- src/DualNet/Services/ReleaseNoteService.cs
- doc/PROJECT_CONTEXT.md
- doc/todo.md
- doc/done.md

**验证结果：**

- `dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v31`：通过，0 警告，0 错误。
- 本机直接执行 `ipconfig /all` 可在 1 秒内返回；真实软件内诊断窗口仍需用户复测。

---

### 功能调整：既有路由快照与恢复

**日期：** 2026-05-20

**调整原因：**

- 自测发现：目标路由已存在时，DualNet 会 `route CHANGE` 到当前内网网卡；关闭时此前只保留该路由，不会恢复原网关、接口和 metric。
- 该策略避免了误删原路由，但还不够接近“恢复现场原状”。

**完成内容：**

- `RouteRule` 增加 route 快照字段：原网关、原接口地址、原接口索引和原 metric。
- `RouteService.ApplyRoute()` 在目标路由已存在时，先读取 `route print -4` 的 active route，并保存匹配目标路由的原参数。
- 既有路由 `CHANGE` 到 DualNet 内网网卡后，本次启用会话会持久化该快照。
- `RouteService.RemoveRoute()` 遇到既有路由时，如果快照完整，则执行 `route CHANGE` 恢复原网关、接口和 metric。
- 快照不完整时仍保留既有路由，避免误删现场原规则。
- 应用内更新日志新增 0.3.7“既有路由恢复”记录。
- 需求新增 R-020：既有路由快照与恢复。

**涉及文件：**

- src/DualNet/Models/RouteRule.cs
- src/DualNet/Services/RouteService.cs
- src/DualNet/Services/ReleaseNoteService.cs
- doc/requirements.md
- doc/PROJECT_CONTEXT.md
- doc/todo.md
- doc/done.md

**验证结果：**

- `dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v30`：通过，0 警告，0 错误。
- 启动 `.tmp_build\DualNet-v30\DualNet.exe` 冒烟测试：进程可启动并保持响应。

**注意事项：**

- 该功能依赖 `route print -4` active route 输出解析；真实恢复效果仍需要在“系统已有同目标路由”的可控环境中复测。

---

### 自测修复：单网检测目标和源 IP 绑定

**日期：** 2026-05-20

**自测发现：**

- 单网模式界面只显示一块网卡配置，但连接检测服务优先使用隐藏的 `InternetCheckTarget`，可能导致用户修改可见检测目标后，实际检测仍使用旧隐藏值。
- HTTP/TCP 检测为了绑定所选网卡源 IP，需要确保底层 Socket 的地址族和源 IP 一致，否则在双栈或 IPv6 优先解析环境中可能误判失败。

**修复内容：**

- 单网模式连接检测统一使用 `IntranetCheckTarget`，与当前可见的单网配置保持一致。
- 保存单网方案时，将 `InternetCheckTarget` 同步为当前可见检测目标，兼容后续读取和旧数据。
- HTTP/TCP 检测连接前解析目标地址，并按源 IP 地址族筛选候选地址后再建立 Socket。
- 应用内更新日志新增 0.3.6“自测修正”记录。

**涉及文件：**

- src/DualNet/Services/ConnectionCheckService.cs
- src/DualNet/Views/ConfigWindow.xaml.cs
- src/DualNet/Services/ReleaseNoteService.cs
- doc/todo.md
- doc/done.md

**验证结果：**

- `dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-selftest`：通过，0 警告，0 错误。
- 启动 `.tmp_build\DualNet-selftest\DualNet.exe` 冒烟测试：进程可启动并保持响应。

**仍需改进：**

- 既有同目标路由被 `route CHANGE` 到 DualNet 内网网卡后，关闭时当前只保留该路由，不会恢复原路由的网关/接口/metric。后续应增加既有路由快照和恢复策略。

---

### 功能调整：检测目标格式校验

**日期：** 2026-05-20

**调整原因：**

- 连接检测已支持 URL、域名和端口目标后，需要在保存方案和启用前提前拦截明显错误的输入。
- 避免用户把 `ftp://`、错误端口、IPv6 或带空格的目标保存后，启用阶段才表现为检测失败。

**完成内容：**

- 新增 `ConnectionTargetHelper`，集中解析和校验检测目标格式。
- 保存方案时校验内网/外网检测目标，格式错误时自动展开对应配置卡片并高亮输入框。
- 启用前也会校验当前方案中的检测目标，覆盖旧配置直接启用的场景。
- 检测服务复用同一套 URL、端口和纯 IPv4 判断规则，减少保存校验与实际检测不一致。
- 应用内更新日志新增 0.3.5“连接检测增强”记录。

**涉及文件：**

- src/DualNet/Services/ConnectionTargetHelper.cs
- src/DualNet/Services/ConnectionCheckService.cs
- src/DualNet/Services/ProfileValidationService.cs
- src/DualNet/Views/ConfigWindow.xaml.cs
- src/DualNet/Services/ReleaseNoteService.cs
- doc/requirements.md
- doc/PROJECT_CONTEXT.md
- doc/todo.md
- doc/done.md

**验证结果：**

- `dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v28`：通过，0 警告，0 错误。

---

### 功能调整：连接检测支持端口可达性

**日期：** 2026-05-20

**调整原因：**

- 用户反馈多数内网服务器禁止 ICMP，不能要求纯 IP Ping 成功。
- 真实现场更常见的是某个内网服务只开放固定端口，最多只有网关可 Ping。

**完成内容：**

- 检测目标支持 `host:port`、`ip:port` 和 `tcp://host:port`。
- 端口目标使用 TCP 连接检测，只判断端口是否可连接，不判断业务登录状态。
- HTTP/HTTPS 请求检测改为通过 `SocketsHttpHandler` 建连，并尽量绑定所选网卡当前源 IP。
- HTTP 请求先尝试 HEAD，再尝试 GET，减少部分服务不支持 HEAD 导致的误判。
- 纯 IPv4 地址保留 `ping -S` 作为兜底，不再作为内网业务服务的推荐检测方式。
- 配置页检测目标提示更新为建议填写 URL、域名或端口目标。
- 需求更新为 R-019：连接检测优先请求和端口检测。

**涉及文件：**

- src/DualNet/Services/ConnectionCheckService.cs
- src/DualNet/Views/ConfigWindow.xaml
- doc/requirements.md
- doc/PROJECT_CONTEXT.md
- doc/todo.md
- doc/done.md

**验证结果：**

- `dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v27`：通过，0 警告，0 错误。

---

### 功能调整：连接检测优先请求检测

**日期：** 2026-05-19

**调整原因：**

- 用户反馈网络可达性检测不应只依赖 ping。
- 现场更常见的判断方式是配置一个网址或服务地址，看请求是否有返回状态。
- 很多公网或内网服务禁用 ICMP，ping 不通并不代表 HTTP/HTTPS 不可达。

**完成内容：**

- 连接检测目标支持 URL、域名和 IP。
- 目标为完整 URL 时，优先发起 HTTP/HTTPS 请求检测。
- 目标为域名但未写协议时，先尝试 `https://`，失败再尝试 `http://`。
- 目标为纯 IPv4 地址时，继续使用 `ping -S` 检测。
- HTTP 检测只判断网络/服务有响应，500 以下状态码都视为可达，不判断登录或业务状态。
- 配置页检测目标输入框增加提示：URL/域名优先请求检测，纯 IP 使用 Ping。
- 需求新增 R-019：连接检测优先请求检测。

**涉及文件：**

- src/DualNet/Services/ConnectionCheckService.cs
- src/DualNet/Views/ConfigWindow.xaml
- doc/requirements.md
- doc/PROJECT_CONTEXT.md
- doc/todo.md
- doc/done.md

**验证结果：**

- `dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v26`：通过，0 警告，0 错误。

**注意事项：**

- 当前 HTTP/HTTPS 请求按系统路由检测可达性；纯 IP ping 仍使用所选网卡源 IP。
- 如后续需要 HTTP 请求也强制绑定源 IP，需要额外实现按本地端点绑定的 HTTP 连接策略。

---

### Bug 修复：关闭回滚缺少动态提醒

**日期：** 2026-05-19

**Bug 现象：**

- 用户反馈关闭 DualNet 时没有看到动态转圈和相关提醒。
- 从托盘退出触发回滚时更明显：界面可能没有先显示处理状态，用户容易误以为没有响应。

**原因分析：**

- 原关闭逻辑 `DisableDualMode()` 是同步方法。
- 路由删除和网卡恢复会执行 `route` / `netsh`，同步阻塞 UI 线程，阶段文字和遮罩没有稳定渲染机会。
- 托盘退出路径同步调用清理逻辑，没有先唤醒主窗口并展示遮罩。

**修复内容：**

- 将关闭流程改为异步 `DisableDualModeAsync()`。
- 关闭流程拆分为“关闭 DualNet”“删除本次路由”“恢复网卡配置”“清理启用会话”等阶段。
- 每个阶段切换后让 UI 先渲染，再执行耗时命令。
- 路由删除和网卡恢复放到后台线程执行，避免阻塞转圈动画。
- 托盘退出改为异步：先显示主窗口，再展示关闭遮罩，清理完成后退出应用。

**涉及文件：**

- src/DualNet/App.xaml.cs
- src/DualNet/ViewModels/MainViewModel.cs
- doc/requirements.md
- doc/PROJECT_CONTEXT.md
- doc/todo.md
- doc/done.md

**验证结果：**

- `dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v25`：通过，0 警告，0 错误。

---

### Bug 修复：缺失网卡导致无法关闭

**日期：** 2026-05-19

**Bug 现象：**

- 用户关闭 DualNet 时，调试日志显示“以太网 4”恢复失败，错误为“找不到元素”。
- 因为原网卡恢复失败，关闭流程未清理启用会话，导致软件无法退出。
- 同时路由回滚也可能返回“找不到元素”，说明目标路由已经不存在。

**原因分析：**

- Windows 网卡实例可能因拔插、驱动刷新、名称变化等原因消失。
- 回滚阶段仍按原网卡名称执行 `netsh`，目标不存在时会失败。
- 旧逻辑把该失败视为整体关闭失败，导致会话无法清理。

**修复内容：**

- 关闭/恢复阶段，如果启用会话中记录的原网卡当前不存在，记录为“已跳过该网卡恢复”，并允许关闭流程继续。
- `route DELETE` 时如果系统提示目标路由找不到，视为路由已经清理完成。
- 关闭成功提示调整为“已清理本次会话并尽量恢复启用前配置”，避免暗示每个缺失网卡都已恢复。
- 需求新增 R-018：回滚缺失网卡容错。

**涉及文件：**

- src/DualNet/Services/NetworkConfigurationService.cs
- src/DualNet/Services/RouteService.cs
- src/DualNet/ViewModels/MainViewModel.cs
- doc/requirements.md
- doc/PROJECT_CONTEXT.md
- doc/todo.md
- doc/done.md

**验证结果：**

- `dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v24`：通过，0 警告，0 错误。

**注意事项：**

- 该容错只用于关闭/恢复流程，不放宽启用阶段的网卡存在性校验。
- 如果网卡已经不存在，DualNet 无法恢复该网卡原配置；本次修复目标是避免因此卡住会话清理和退出。

---

### 文档维护：需求和完成记录归档

**日期：** 2026-05-19

**完成内容：**

- 按 AGENTS 规则处理过长文档。
- 将归档前完整 `doc/requirements.md` 复制到 `doc/archive/requirements-2026-05-19.md`。
- 将归档前完整 `doc/done.md` 复制到 `doc/archive/done-2026-05-19.md`。
- 精简 `doc/requirements.md`，保留需求总览、当前重点 R-012 至 R-017、当前功能边界、待复测重点和归档索引。
- 精简 `doc/done.md`，保留 v20 至 v23 最近完成记录、当前待复测和归档索引。
- 更新 `doc/todo.md` 和 `doc/PROJECT_CONTEXT.md`，记录本次归档状态。

**涉及文件：**

- doc/archive/requirements-2026-05-19.md
- doc/archive/done-2026-05-19.md
- doc/requirements.md
- doc/done.md
- doc/todo.md
- doc/PROJECT_CONTEXT.md

**验证结果：**

- 文档归档完成；未改动源码。

---

### 主体功能：v23 应用内复测清单

**日期：** 2026-05-19

**完成内容：**

- 设置菜单新增“复测清单”入口。
- 新增 DualNet 风格复测清单窗口，覆盖真实设备测试中的关键步骤：
  - 启用前检查当前方案、网卡选择和诊断快照基线。
  - 启用过程中检查遮罩、转圈、阶段文字和界面锁定。
  - 双网访问时检查内网目标、公网速度、接口跃点数和路由表。
  - 关闭与退出时检查关闭回滚、托盘退出清理和强杀后的下次启动恢复。
  - 关闭后再次生成诊断快照，和启用前/启用后进行对比。
- 更新内置更新日志到 0.3.4。

**涉及文件：**

- src/DualNet/Services/ReleaseNoteService.cs
- src/DualNet/Views/InfoWindow.xaml.cs
- src/DualNet/Views/MainWindow.xaml
- src/DualNet/Views/MainWindow.xaml.cs
- doc/requirements.md
- doc/PROJECT_CONTEXT.md
- doc/todo.md
- doc/done.md

**验证结果：**

- `dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v23`：通过，0 警告，0 错误。

**注意事项：**

- 复测清单只是应用内操作提示，不会写入网卡、路由、DNS 或系统配置。

---

### 主体功能：v22 真实设备诊断快照

**日期：** 2026-05-19

**完成内容：**

- 新增只读诊断服务 `NetworkDiagnosticsService`，集中生成网络诊断快照。
- 调试日志窗口新增“诊断快照”按钮。
- 诊断快照展示：
  - `netsh interface ipv4 show interfaces`：接口列表和接口跃点数。
  - `route print -4`：IPv4 路由表。
  - `ipconfig /all`：当前 IP/DNS/网关配置。
- 诊断快照使用 DualNet 自定义信息窗口展示，支持滚动和等宽文本查看。
- 命令失败或超时时会写入快照内容，避免用户看不到原因。
- 更新内置更新日志到 0.3.3。

**涉及文件：**

- src/DualNet/Services/NetworkDiagnosticsService.cs
- src/DualNet/Services/ReleaseNoteService.cs
- src/DualNet/Views/DebugLogWindow.xaml
- src/DualNet/Views/DebugLogWindow.xaml.cs
- src/DualNet/Views/InfoWindow.xaml
- src/DualNet/Views/InfoWindow.xaml.cs
- doc/requirements.md
- doc/PROJECT_CONTEXT.md
- doc/todo.md
- doc/done.md

**验证结果：**

- `dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v22`：通过，0 警告，0 错误。

**注意事项：**

- 诊断快照只读取系统状态，不写入网卡、DNS、路由或接口跃点数。
- 建议真实复测时分别在启用前、启用后、关闭后生成快照，对比默认路由、内网目标路由和接口跃点数变化。

---

### 主体功能：v21 启停反馈、退出清理和双网公网优先级

**日期：** 2026-05-19

**完成内容：**

- 托盘右键退出属于正常退出，会在退出前尝试关闭当前启用状态并清理本次会话。
- 任务管理器强制结束无法执行代码，保留为下次启动读取 `active-session.json` 后提示回滚。
- 启用和关闭过程中新增主窗口遮罩、动态转圈、阶段标题和阶段说明，处理期间阻止操作其它主界面控件。
- 主按钮视觉改为未开启置灰、开启后点亮、处理中显示忙碌状态。
- 分析并优化双网模式公网变慢问题：高概率原因是内外网双默认网关导致 Windows 默认路由选路不佳；双网启用后主动设置外网网卡低接口跃点数、内网网卡高接口跃点数，内网目标静态路由继续保持低 metric。
- 启用前保存接口跃点数，关闭或失败恢复时随网卡配置尽量恢复。
- 修复配置页双网模式下“内网配置”等文案乱码。
- 方案配置列表中，使用中的当前方案置顶显示，并按最近使用时间辅助排序。
- 更新内置更新日志到 0.3.2。

**涉及文件：**

- src/DualNet/App.xaml.cs
- src/DualNet/Models/NetworkAdapterInfo.cs
- src/DualNet/Models/SiteProfile.cs
- src/DualNet/Services/AppThemeService.cs
- src/DualNet/Services/NetworkAdapterService.cs
- src/DualNet/Services/NetworkConfigurationService.cs
- src/DualNet/Services/ReleaseNoteService.cs
- src/DualNet/ViewModels/MainViewModel.cs
- src/DualNet/Views/ConfigWindow.xaml.cs
- src/DualNet/Views/MainWindow.xaml
- src/DualNet/Views/ProfileListWindow.xaml.cs
- src/DualNet/Themes/DarkTheme.xaml
- doc/requirements.md
- doc/PROJECT_CONTEXT.md
- doc/todo.md
- doc/done.md

**验证结果：**

- `dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v21`：通过，0 警告，0 错误。

**注意事项：**

- 本轮未点击真实启用按钮，未修改本机网卡、接口跃点数或路由。
- 双网公网速度优化需要用户在真实双网环境复测。
- 任务管理器强杀无法即时回滚，这是 Windows 进程被强制终止时的技术边界；下次启动识别残留会话仍是必要兜底。

---

### 主体功能：v20 系统配置与单网关闭策略

**日期：** 2026-05-18

**完成内容：**

- 单网关闭回滚策略不放在方案配置中，改为全局“系统配置”。
- 新增全局配置模型 `AppSettings`，保存到 `%APPDATA%\DualNet\app-settings.json`。
- 设置菜单新增“系统配置”入口，位于“方案配置”之后。
- 新增 `SystemSettingsWindow`，用于说明并配置单网模式关闭行为。
- 单网模式默认关闭不回滚，关闭 DualNet 时保留当前网卡配置。
- 系统配置中可开启“关闭 DualNet 时恢复单网模式启用前的网卡配置”。
- 双网模式仍保持关闭时默认回滚路由并尽量恢复启用前网卡配置。

**涉及文件：**

- src/DualNet/Models/AppSettings.cs
- src/DualNet/Models/ActiveNetworkSession.cs
- src/DualNet/Models/SiteProfile.cs
- src/DualNet/Services/AppSettingsStore.cs
- src/DualNet/ViewModels/MainViewModel.cs
- src/DualNet/Views/MainWindow.xaml
- src/DualNet/Views/MainWindow.xaml.cs
- src/DualNet/Views/SystemSettingsWindow.xaml
- src/DualNet/Views/SystemSettingsWindow.xaml.cs
- doc/requirements.md
- doc/PROJECT_CONTEXT.md
- doc/todo.md
- doc/done.md

**验证结果：**

- `dotnet build src\DualNet\DualNet.csproj -o .tmp_build\DualNet-v20`：通过，0 警告，0 错误。

**注意事项：**

- 本轮未点击真实启用按钮，未修改本机网卡或路由。

---

## 二、当前待复测

- v21：启用/关闭遮罩、动态转圈和阶段文字是否清楚。
- v21：托盘右键退出是否会在启用状态下先回滚。
- v21：任务管理器强制结束后，下次启动是否识别上次启用状态并可点击关闭回滚。
- v21：双网模式公网访问速度是否恢复正常。
- v21：双网模式配置页内网标题乱码是否消失。
- v21：方案配置列表当前方案是否排在最上面。
- v22：调试日志窗口诊断快照是否能展示接口跃点数、IPv4 路由表和 IP 配置。
- v22：启用前/启用后/关闭后各生成一次诊断快照，确认路由和接口跃点数变化符合预期。
- v23：设置菜单复测清单是否清楚、完整、便于按步骤操作。

---

## 三、归档索引

| 日期 | 文件 | 内容 |
|---|---|---|
| 2026-05-19 | `doc/archive/done-2026-05-19.md` | 归档前完整完成记录，包含项目初始化至 v23 的历史流水 |
