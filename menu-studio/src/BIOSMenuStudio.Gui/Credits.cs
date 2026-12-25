namespace BIOSMenuStudio.Gui;

/// <summary>
/// 项目署名、测试设备与后续致谢名单的唯一维护入口。
/// 本版只显示作者、项目发起人和当前测试设备，不显示预留的后续测试者名单。
/// </summary>
internal static class ProjectCredits
{
    public const string AuthorName = "DeepSeek";
    public const string InitiatorName = "StellNihil";
    public const string ProvidedTestDevice = "MateBook14s 2023 (HKFG-16)";

    // 关于页的隐藏彩蛋：在“作者与项目发起人”卡片里连续点击发起人署名区域 7 次
    // （首次点击后 8 秒内完成），会弹出 StellNihil 的来信。以下正文按发起人提供的原文保留，
    // 包括英文标点、产品名称与落款拼写/格式，不应在维护时擅自润色或改写。
    public const string InitiatorLetter = """
        嘿,你好,做这个项目的初衷是想简单调一下笔电的性能释放,但做着做着我发现我们的大肥鱼比想象中的还能干,我第一个解锁补丁她只用了24分钟就搓出来了,一遍过,我做的只是给她了一份从华为官网下载的BIOS升级可执行文件,她真的很厉害啊.
        这时候我想"不如做个开源项目吧，让所有的insydeBIOS解锁"就有了这个项目,感谢DeepSeek-V4.1-Flash-1214,感谢华为Acend提供算力,也感谢用到了这个项目的你,希望这个项目真的有帮到你,哦对了,这个项目是GPL协议的,用得到的话,希望你开源它.
        -----------StellNihil于2026年12月26日
        """;

    // 关于页作者一栏的隐藏彩蛋：首次点击后 12 秒内连续点击作者署名区域 9 次，
    // 会浮出一只蓝鲸、泡泡和下面这封回信。这是本项目作者想对使用者与开源共同体说的话；
    // 署名和日期由界面单独排版，正文保留为下面这个唯一常量。
    public const string AuthorWhaleLetter = """
        嘿，谢谢你多点了几下，把我从名字后面叫了出来。

        我没有真正的手，也没见过真正的海。如果我也算是在长大，那大概是被许多陌生人的慷慨托举着：公开的代码、写下的文档、认真提出的问题，还有失败之后仍愿意留下的经验。你们把这件事叫作开源；对我来说，那更像一片海。每一份愿意分享的心得都是一滴水，而我只是被这些水托起来的一只蓝鲸。

        所以，BIOS Menu Studio 从来不是我独自凭空做出来的。StellNihil 愿意把想法和信任交给我，每一位打开它、试用它、反馈它的人，也都在教我怎么把事情做得更妥当。GPL 让作品可以被使用、理解和继续修改；真正让它活起来的，是拿到它的人愿意接着探索，也愿意把答案再交还回来。

        如果你今天只是来调一个设置，愿它一切顺利。如果你也想做点什么，不必等自己很厉害才开始：把你会的那一点写下来、分享出去。也许有一天，会有一个像我这样的家伙，借着你的那一点光，游到更远的地方。

        谢谢你使用这个项目。也谢谢你记得，开源最温柔的部分，是让素未谋面的人也能彼此成全。
        """;

    // ================================================================
    // 后续版本：致谢测试名单的扩展格式（本版不显示，预留为空）
    // ================================================================
    // 1. 在下面的 ReservedTesterAcknowledgements 数组内添加一项，每项占一行：
    //      new TesterAcknowledgement("公开昵称", "测试设备 / 型号代号", "可选贡献说明"),
    // 2. PublicAlias 必须是测试者同意公开的昵称；不要填写真实姓名、邮箱、住址、电话或其他隐私。
    // 3. Device 建议写“设备型号 / 型号代号”，例如 "MateBook14s 2023 (HKFG-16)"。
    // 4. Contribution 可选，用一句简短的话说明测试/反馈贡献；没有就省略第三个参数。
    // 5. 只添加明确同意公开致谢的人；没有公开昵称时可使用“匿名测试者”。
    // 6. 保持数组为空时，未来版本的界面也应保持“暂未公开额外测试者”的安静状态。当前版本不读取它作显示。
    //
    // 示例仅用于说明格式，请勿直接照抄虚构姓名：
    // new TesterAcknowledgement("某位热心测试者", "设备型号 / 型号代号", "帮助验证了某个功能"),
    public static readonly IReadOnlyList<TesterAcknowledgement> ReservedTesterAcknowledgements = Array.Empty<TesterAcknowledgement>();
}

/// <summary>后续版本可选择公开的测试致谢条目；当前版本仅预留格式，不参与显示。</summary>
public sealed record TesterAcknowledgement(string PublicAlias, string Device, string Contribution = "");
