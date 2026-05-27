using DualNet.Models;

namespace DualNet.Services;

public sealed class ReleaseNoteService
{
    // 应用内更新日志面向普通用户展示，按阶段合并；详细开发流水保留在项目文档。
    public IReadOnlyList<ReleaseNote> GetReleaseNotes() =>
    [
        new ReleaseNote
        {
            Version = "0.7.0",
            Date = "2026-05-27",
            Title = "测试包与品牌整理",
            Items =
            [
                "提供 Windows x64 自包含单文件测试包，对方电脑无需安装 .NET 也可运行。",
                "为 DualNet.exe 嵌入品牌图标，并在项目中保留图标资源，便于后续替换。",
                "更新日志和使用教程改为面向普通用户的简洁说明，减少开发流水感。"
            ]
        },
        new ReleaseNote
        {
            Version = "0.6.0",
            Date = "2026-05-24",
            Title = "小窗口与主按钮体验",
            Items =
            [
                "主窗口收敛为窄版小工具，首页只保留状态、当前方案、主按钮和连通状态。",
                "启停按钮改为居中电源键，加入光晕、处理中反馈和权限提示自适应布局。",
                "统一深色/浅色主题、按钮、输入框、下拉框和配置折叠区的交互质感。"
            ]
        },
        new ReleaseNote
        {
            Version = "0.5.0",
            Date = "2026-05-23",
            Title = "方案管理与诊断工具",
            Items =
            [
                "方案列表支持搜索、复制、导入导出、备份、锁定和选中导出。",
                "新增网络检测、方案推荐、DNS 诊断和诊断快照，均为只读排查工具。",
                "托盘菜单支持查看状态、快速启停、打开诊断日志和切换最近方案。"
            ]
        },
        new ReleaseNote
        {
            Version = "0.4.0",
            Date = "2026-05-21",
            Title = "双网分流稳定性",
            Items =
            [
                "双网模式明确为外网唯一默认出口，内网只通过配置的静态路由命中。",
                "支持多条内网路由规则、流量去向解释和路由漂移守护。",
                "改进启用失败和关闭时的清理流程，尽量恢复网卡、路由和接口跃点数。"
            ]
        },
        new ReleaseNote
        {
            Version = "0.3.0",
            Date = "2026-05-18",
            Title = "启停流程与恢复机制",
            Items =
            [
                "启用和关闭加入进度窗口与阶段提示，避免网络配置期间没有反馈。",
                "保存启用前会话，关闭或失败时按策略恢复本次变更。",
                "单网模式定位为网卡配置切换器，默认关闭后保留当前网卡配置。"
            ]
        },
        new ReleaseNote
        {
            Version = "0.2.0",
            Date = "2026-05-14",
            Title = "方案配置能力",
            Items =
            [
                "支持单网和双网方案，配置 DHCP 或静态 IP/DNS、检测目标和备注。",
                "增加管理员权限检测、单实例运行、托盘常驻和本地配置保存。",
                "连接检测支持 URL、域名、IPv4、host:port 和 tcp://host:port。"
            ]
        },
        new ReleaseNote
        {
            Version = "0.1.0",
            Date = "2026-05-10",
            Title = "项目启动",
            Items =
            [
                "确定 DualNet 定位为 Windows 现场网络控制工具。",
                "完成 WPF 小窗口骨架、基础主题、窗口图标和托盘入口。",
                "建立方案、网卡识别、路由应用和连接检测的核心框架。"
            ]
        }
    ];
}
